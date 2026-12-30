namespace Sycling.Core;

/// <summary>
/// Contrarreloj individual o por equipos. Se corre en directo lo tuyo (Directo);
/// los rivales ruedan solos, asi que se calculan de golpe al empezar.
/// </summary>
public sealed class Crono
{
    private const int CuentaEquipo = 4;   // el tiempo del equipo lo marca el cuarto en llegar

    private readonly bool _porEquipos;
    private readonly List<Llegada> _rivales = [];
    private readonly Dictionary<int, double[]> _parciales = new();   // por dorsal

    public Peloton Directo { get; }
    public double[] Marcas { get; }   // metros de cada punto de control; el ultimo es la meta

    public Crono(Etapa etapa, IReadOnlyList<(int Dorsal, string Equipo, Ciclista Ciclista)> corredores,
        int dorsalJugador, Dificultad dificultad, bool modoEquipo = true)
    {
        _porEquipos = etapa.Tipo == TipoEtapa.CronoEquipos;
        var yo = corredores.Single(c => c.Dorsal == dorsalJugador);
        var mios = corredores.Where(c => _porEquipos ? c.Equipo == yo.Equipo : c.Dorsal == dorsalJugador).ToList();
        Directo = new Peloton(etapa, mios, dorsalJugador, dificultad) { Contrarreloj = true, ModoEquipo = modoEquipo };
        Marcas = [Directo.LongitudM / 3, Directo.LongitudM * 2 / 3, Directo.LongitudM];

        var tandas = corredores.Except(mios)
            .GroupBy(c => _porEquipos ? c.Equipo : c.Dorsal.ToString());
        foreach (var tanda in tandas)
        {
            var lista = tanda.ToList();
            var peloton = new Peloton(etapa, lista, lista[0].Dorsal, dificultad) { Contrarreloj = true };
            // Paso mas largo que en directo: no hay nadie mirando y va mucho mas rapido.
            double dt = _porEquipos ? 0.25 : 0.5;
            var controles = new Controles(54, 17, 5);
            for (int i = 0; i < 200_000 && peloton.Participantes.Any(p => p.LlegadaS is null); i++)
            {
                peloton.Paso(controles, dt);
                Apuntar(peloton);
            }
            _rivales.AddRange(peloton.Participantes.Select(Llegada));
        }
    }

    private static Llegada Llegada(Participante p) =>
        new(p.Dorsal, p.Equipo, p.Ciclista.Nombre, p.LlegadaS ?? double.MaxValue, p.Estado.TrabajoJ);

    /// <summary>Anota los parciales de quien haya pasado por un punto de control.</summary>
    public void Apuntar() => Apuntar(Directo);

    private void Apuntar(Peloton peloton)
    {
        foreach (var p in peloton.Participantes)
        {
            if (!_parciales.TryGetValue(p.Dorsal, out var tiempos))
                _parciales[p.Dorsal] = tiempos = [0, 0, 0];
            for (int i = 0; i < Marcas.Length; i++)
                if (tiempos[i] == 0 && p.Estado.DistanciaM >= Marcas[i])
                    tiempos[i] = p.Estado.TiempoS;
        }
    }

    /// <summary>
    /// Tu puesto en un punto de control, y la diferencia con el mejor (negativa si
    /// mandas tu). Null si aun no has pasado. Por equipos se compara el cuarto de cada uno.
    /// </summary>
    public (int Puesto, double Diferencia)? Parcial(int marca)
    {
        double Cuarto(IEnumerable<double> tiempos)
        {
            var hechos = tiempos.ToList();
            var orden = hechos.Where(t => t > 0).Order().ToList();
            int hacen = Math.Min(CuentaEquipo, hechos.Count);
            return orden.Count >= hacen && hacen > 0 ? orden[hacen - 1] : 0;
        }
        var equipoDe = _rivales.ToDictionary(r => r.Dorsal, r => r.Equipo);
        var rivales = (_porEquipos
                ? _rivales.GroupBy(r => r.Equipo).Select(g => Cuarto(g.Select(r => _parciales[r.Dorsal][marca])))
                : _rivales.Select(r => _parciales[r.Dorsal][marca]))
            .Where(t => t > 0).ToList();
        double mio = Cuarto(Directo.Participantes.Select(p => _parciales.GetValueOrDefault(p.Dorsal)?[marca] ?? 0));
        if (mio == 0) return null;
        double mejor = rivales.Count > 0 ? rivales.Min() : mio;
        return (rivales.Count(t => t < mio) + 1, mio - mejor);
    }

    /// <summary>Tiempos finales de todos, cuando lo tuyo haya llegado.</summary>
    public IReadOnlyList<Llegada> Resultados()
    {
        var todos = _rivales.Concat(Directo.Participantes.Select(Llegada)).ToList();
        if (!_porEquipos) return todos;

        // Quien llega con el equipo marca el tiempo del cuarto; quien se descuelga, el suyo.
        return todos.GroupBy(l => l.Equipo).SelectMany(g =>
        {
            var orden = g.Select(l => l.TiempoS).Order().ToList();
            double equipo = orden[Math.Min(CuentaEquipo, orden.Count) - 1];
            return g.Select(l => l with { TiempoS = Math.Max(l.TiempoS, equipo) });
        }).ToList();
    }
}
