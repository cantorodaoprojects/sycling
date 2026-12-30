using System.Globalization;
using System.Text;

namespace Sycling.Core;

public sealed record Llegada(int Dorsal, string Equipo, string Nombre, double TiempoS, double TrabajoJ);
public sealed record Puesto(int Posicion, int Dorsal, string Equipo, string Nombre, double TiempoS);
public sealed record PuestoEquipo(int Posicion, string Equipo, double TiempoS);

/// <summary>Carrera por etapas: resultados, clasificaciones y cansancio acumulado.</summary>
public sealed class Carrera
{
    private const double MismoTiempoS = 3;   // quien llega pegado al anterior marca su mismo tiempo
    private readonly SortedDictionary<int, IReadOnlyList<Llegada>> _etapas = new();

    public int Disputadas => _etapas.Count;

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

    /// <summary>Todas las etapas disputadas, con su general, para abrir en una hoja de calculo.</summary>
    public string Csv(CultureInfo cultura, IReadOnlyList<string> nombresEtapas)
    {
        string s = cultura.TextInfo.ListSeparator;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(s, "etapa", "puesto_etapa", "dorsal", "nombre", "equipo",
            "tiempo_etapa", "puesto_general", "tiempo_general"));
        foreach (var numero in _etapas.Keys)
        {
            var general = General(numero).ToDictionary(p => p.Dorsal);
            foreach (var p in Etapa(numero))
                sb.AppendLine(string.Join(s, nombresEtapas[numero], p.Posicion, p.Dorsal, p.Nombre, p.Equipo,
                    Reloj(p.TiempoS), general[p.Dorsal].Posicion, Reloj(general[p.Dorsal].TiempoS)));
        }
        return sb.ToString();
    }

    public static string Reloj(double segundos)
    {
        var t = (long)Math.Round(segundos);
        return $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}";
    }
}
