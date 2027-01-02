using static Sycling.Core.Textos;

namespace Sycling.Core;

public sealed record Llegada(int Dorsal, string Equipo, string Nombre, double TiempoS, double TrabajoJ);
public sealed record Puesto(int Posicion, int Dorsal, string Equipo, string Nombre, double TiempoS);
public sealed record PuestoEquipo(int Posicion, string Equipo, double TiempoS);
public sealed record PuestoPuntos(int Posicion, int Dorsal, string Equipo, string Nombre, int Puntos);
public sealed record PremioUci(string Nombre, string Equipo, int Puntos);

/// <summary>Carrera por etapas: resultados, clasificaciones y cansancio acumulado.</summary>
public sealed class Carrera
{
    private const double MismoTiempoS = 3;   // quien llega pegado al anterior marca su mismo tiempo
    private readonly SortedDictionary<int, IReadOnlyList<Llegada>> _etapas = new();

    // Puntos de montana y de regularidad de cada etapa, por dorsal.
    private readonly Dictionary<int, Dictionary<int, (int Montana, int Regularidad)>> _puntos = new();

    public int Disputadas => _etapas.Count;

    /// <summary>
    /// Reparte los puntos de una etapa ya registrada: segun el orden de paso por cada
    /// marca y, si la meta puntua, segun la llegada.
    /// </summary>
    public void Puntuar(int etapa, IReadOnlyList<Meta> metas, IReadOnlyList<IReadOnlyList<int>> pasos,
        bool puntuaMeta, Puntuacion tabla)
    {
        var puntos = new Dictionary<int, (int Montana, int Regularidad)>();
        void Sumar(int dorsal, int montana, int regularidad)
        {
            var (m, r) = puntos.GetValueOrDefault(dorsal);
            puntos[dorsal] = (m + montana, r + regularidad);
        }
        for (int i = 0; i < metas.Count; i++)
        {
            bool volante = metas[i].Tipo == TipoMeta.Volante;
            for (int puesto = 0; puesto < pasos[i].Count; puesto++)
                Sumar(pasos[i][puesto],
                    volante ? 0 : tabla.Puntos($"puerto.{metas[i].Tipo}", puesto),
                    volante ? tabla.Puntos("volante", puesto) : 0);
        }
        if (puntuaMeta)
            foreach (var p in Etapa(etapa))
                Sumar(p.Dorsal, 0, tabla.Puntos("meta", p.Posicion - 1));
        _puntos[etapa] = puntos;
    }

    public IReadOnlyList<PuestoPuntos> Montana(int hasta) => Sumados(hasta, p => p.Montana);
    public IReadOnlyList<PuestoPuntos> Regularidad(int hasta) => Sumados(hasta, p => p.Regularidad);

    /// <summary>A igualdad de puntos, manda la general.</summary>
    private IReadOnlyList<PuestoPuntos> Sumados(int hasta, Func<(int Montana, int Regularidad), int> cual)
    {
        var total = _puntos.Where(e => e.Key <= hasta).SelectMany(e => e.Value)
            .GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.Sum(x => cual(x.Value)));
        return General(hasta).Where(p => total.GetValueOrDefault(p.Dorsal) > 0)
            .OrderByDescending(p => total[p.Dorsal]).ThenBy(p => p.Posicion)
            .Select((p, i) => new PuestoPuntos(i + 1, p.Dorsal, p.Equipo, p.Nombre, total[p.Dorsal])).ToList();
    }

    /// <summary>Puntos UCI al terminar: general, montana y regularidad.</summary>
    public IReadOnlyList<PremioUci> Uci(int nivel, int etapas, Puntuacion tabla)
    {
        int ultima = etapas - 1;
        var premios = General(ultima)
                .Select(p => (p.Nombre, p.Equipo, Puntos: tabla.Uci(nivel, etapas, "general", p.Posicion - 1)))
            .Concat(Montana(ultima).Select(p => (p.Nombre, p.Equipo, Puntos: tabla.Uci(nivel, etapas, "montana", p.Posicion - 1))))
            .Concat(Regularidad(ultima).Select(p => (p.Nombre, p.Equipo, Puntos: tabla.Uci(nivel, etapas, "regularidad", p.Posicion - 1))));
        return premios.GroupBy(x => (x.Nombre, x.Equipo))
            .Select(g => new PremioUci(g.Key.Nombre, g.Key.Equipo, g.Sum(x => x.Puntos)))
            .Where(p => p.Puntos > 0).OrderByDescending(p => p.Puntos).ToList();
    }

    /// <summary>Guarda (o sustituye, si se repite) el resultado de una etapa.</summary>
    public void Registrar(int etapa, IEnumerable<Llegada> llegadas, bool agrupar = true)
    {
        var orden = llegadas.OrderBy(l => l.TiempoS).ToList();
        double anterior = double.MinValue, oficial = 0;
        for (int i = 0; i < orden.Count; i++)
        {
            double real = orden[i].TiempoS;
            // Contra el reloj cada uno marca su tiempo.
            if (!agrupar || real - anterior > MismoTiempoS) oficial = real;
            anterior = real;
            orden[i] = orden[i] with { TiempoS = oficial };
        }
        _etapas[etapa] = orden;
    }

    public void Registrar(int etapa, Peloton peloton) => Registrar(etapa, peloton.Clasificacion()
        .Select(p => new Llegada(p.Dorsal, p.Equipo, p.Ciclista.Nombre,
            p.LlegadaS ?? double.MaxValue, p.Estado.TrabajoJ)));

    public IReadOnlyList<Puesto> Etapa(int etapa) => _etapas[etapa]
        .Select((l, i) => new Puesto(i + 1, l.Dorsal, l.Equipo, l.Nombre, l.TiempoS)).ToList();

    /// <summary>General hasta esa etapa incluida.</summary>
    public IReadOnlyList<Puesto> General(int hasta) => _etapas.Where(e => e.Key <= hasta)
        .SelectMany(e => e.Value)
        .GroupBy(l => l.Dorsal)
        .Select(g => (Primero: g.First(), Total: g.Sum(l => l.TiempoS)))
        .OrderBy(x => x.Total).ThenBy(x => x.Primero.Dorsal)
        .Select((x, i) => new Puesto(i + 1, x.Primero.Dorsal, x.Primero.Equipo, x.Primero.Nombre, x.Total))
        .ToList();

    /// <summary>Por equipos: en cada etapa cuentan los tres mejores.</summary>
    public IReadOnlyList<PuestoEquipo> Equipos(int hasta) => _etapas.Where(e => e.Key <= hasta)
        .SelectMany(e => e.Value.GroupBy(l => l.Equipo)
            .Select(g => (Equipo: g.Key, Tiempo: g.OrderBy(l => l.TiempoS).Take(3).Sum(l => l.TiempoS))))
        .GroupBy(x => x.Equipo)
        .Select(g => (Equipo: g.Key, Total: g.Sum(x => x.Tiempo)))
        .OrderBy(x => x.Total)
        .Select((x, i) => new PuestoEquipo(i + 1, x.Equipo, x.Total)).ToList();

    /// <summary>Cansancio con el que se sale en una etapa, segun lo gastado antes y la recuperacion.</summary>
    public double Cansancio(int etapa, int dorsal, int recuperacion)
    {
        double cansancio = 0;
        foreach (var (_, llegadas) in _etapas.Where(e => e.Key < etapa))
        {
            double carga = llegadas.FirstOrDefault(l => l.Dorsal == dorsal)?.TrabajoJ / 1_000_000 ?? 0;
            cansancio = (cansancio + carga) * (1 - (0.3 + 0.5 * recuperacion / 100.0));
        }
        return cansancio;
    }

    /// <summary>Puntos de montana y de regularidad ganados en una etapa por ese corredor.</summary>
    public (int Montana, int Regularidad) PuntosDeEtapa(int etapa, int dorsal) =>
        _puntos.GetValueOrDefault(etapa)?.GetValueOrDefault(dorsal) ?? default;

    /// <summary>
    /// Para la hoja de calculo: una pestana por etapa, las generales acumuladas y, si
    /// la carrera ha terminado (uci), los puntos UCI.
    /// </summary>
    public IReadOnlyList<Hoja> Hojas(IReadOnlyList<string> nombresEtapas, IReadOnlyList<PremioUci>? uci)
    {
        if (_etapas.Count == 0) return [];
        int ultima = _etapas.Keys.Max();
        static TimeSpan T(double s) => TimeSpan.FromSeconds(Math.Round(s));
        object[] Cabecera(params string[] claves) => claves.Select(c => (object)Txt(c)).ToArray();

        var hojas = new List<Hoja>();
        foreach (var numero in _etapas.Keys)
        {
            var filas = Etapa(numero).Select(p =>
            {
                var (montana, regularidad) = PuntosDeEtapa(numero, p.Dorsal);
                return new object[] { p.Posicion, p.Nombre, p.Equipo, T(p.TiempoS), montana, regularidad };
            });
            // El numero delante evita que dos etapas acaben con el mismo nombre.
            hojas.Add(new Hoja(Excel.NombreDePestana($"{numero + 1}. {nombresEtapas[numero]}"),
                filas.Prepend(Cabecera("res.puesto", "res.corredor", "res.equipo", "res.tiempo", "res.montana", "res.regularidad")).ToList()));
        }

        Hoja Tiempos(string clave, IEnumerable<object[]> filas, params string[] cabecera) =>
            new(Excel.NombreDePestana(Txt(clave)), filas.Prepend(Cabecera(cabecera)).ToList());

        var general = General(ultima);
        hojas.Add(Tiempos("res.general", general.Select(p =>
                new object[] { p.Posicion, p.Nombre, p.Equipo, T(p.TiempoS), T(p.TiempoS - general[0].TiempoS) }),
            "res.puesto", "res.corredor", "res.equipo", "res.tiempo", "res.diferencia"));
        foreach (var (clave, lista) in new[] { ("res.montana", Montana(ultima)), ("res.regularidad", Regularidad(ultima)) })
            hojas.Add(Tiempos(clave, lista.Select(p => new object[] { p.Posicion, p.Nombre, p.Equipo, p.Puntos }),
                "res.puesto", "res.corredor", "res.equipo", "res.puntos"));
        hojas.Add(Tiempos("res.equipos", Equipos(ultima).Select(p => new object[] { p.Posicion, p.Equipo, T(p.TiempoS) }),
            "res.puesto", "res.equipo", "res.tiempo"));
        if (uci is not null)
            hojas.Add(Tiempos("res.uci", uci.Select((p, i) => new object[] { i + 1, p.Nombre, p.Equipo, p.Puntos }),
                "res.puesto", "res.corredor", "res.equipo", "res.puntos"));
        return hojas;
    }

    public static string Reloj(double segundos)
    {
        var t = (long)Math.Round(segundos);
        return $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}";
    }
}
