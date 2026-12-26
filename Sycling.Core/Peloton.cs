namespace Sycling.Core;

public enum Colocacion { Cabeza, Medio, Cola }

/// <summary>Un ciclista dentro de la carrera.</summary>
public sealed class Participante(int dorsal, string equipo, Ciclista ciclista, Motor motor)
{
    public int Dorsal { get; } = dorsal;
    public string Equipo { get; } = equipo;
    public Ciclista Ciclista { get; } = ciclista;
    public Motor Motor { get; } = motor;
    public Estado Estado => Motor.Estado;
    public double? LlegadaS { get; internal set; }
    public Controles Controles { get; internal set; } = null!;
    public int Grupo { get; internal set; }        // 1 = cabeza de carrera
    public int EnGrupo { get; internal set; }      // cuantos van en su grupo
}

/// <summary>
/// Todos los corredores en carretera. Los rivales llevan un ritmo sencillo
/// (la IA de verdad llegara despues).
/// </summary>
public sealed class Peloton
{
    private const double CorteM = 25;     // hueco a partir del cual es otro grupo
    private const double RelevoS = 45;    // cada cuanto cambia quien tira

    private readonly List<Participante> _todos = [];
    public IReadOnlyList<Participante> Participantes => _todos;
    public Participante Jugador { get; }
    public double TiempoS { get; private set; }
    public double LongitudM => Jugador.Motor.LongitudM;

    public Colocacion Colocacion { get; set; } = Colocacion.Medio;
    public bool DaRelevos { get; set; }

    public Peloton(Etapa etapa, IEnumerable<(int Dorsal, string Equipo, Ciclista Ciclista)> corredores, int dorsalJugador)
    {
        foreach (var (dorsal, equipo, c) in corredores)
        {
            // Salida agrupada: cada uno unos metros mas adelante o atras.
            var motor = new Motor(etapa, c, (dorsal * 17 % 48) * 0.8);
            _todos.Add(new Participante(dorsal, equipo, c, motor));
        }
        Jugador = _todos.Single(p => p.Dorsal == dorsalJugador);
        Agrupar();
    }

    /// <summary>Orden en carrera: primero los llegados, por tiempo; luego por distancia.</summary>
    public IEnumerable<Participante> Clasificacion() =>
        _todos.OrderBy(p => p.LlegadaS ?? double.MaxValue).ThenByDescending(p => p.Estado.DistanciaM);

    public void Paso(Controles jugador, double dt = Fisica.PasoS)
    {
        var grupos = Agrupar();
        foreach (var grupo in grupos)
        {
            var tirador = Tirador(grupo);
            // La referencia es quien tira, o el jugador si va por delante dando relevos.
            var referencia = DaRelevos && grupo.Contains(Jugador)
                && Jugador.Estado.DistanciaM > tirador.Estado.DistanciaM ? Jugador : tirador;

            foreach (var p in grupo)
            {
                bool solo = grupo.Count == 1;
                if (p == Jugador && (DaRelevos || solo))
                    Mover(p, jugador, new Ayuda(FactorAire(p, grupo)), dt);
                else if (p == referencia)
                    Marcar(p, referencia, grupo, dt);
                else
                    Seguir(p, referencia, grupo, jugador.Postura, dt);
            }
        }
        TiempoS += dt;
        foreach (var p in _todos.Where(p => p.LlegadaS is null && p.Motor.Terminada))
            p.LlegadaS = TiempoS;
    }

    private List<List<Participante>> Agrupar()
    {
        var grupos = new List<List<Participante>>();
        Participante? anterior = null;
        foreach (var p in _todos.Where(p => !p.Motor.Terminada).OrderByDescending(p => p.Estado.DistanciaM))
        {
            if (anterior is null || anterior.Estado.DistanciaM - p.Estado.DistanciaM > CorteM)
                grupos.Add([]);
            grupos[^1].Add(p);
            anterior = p;
        }
        for (int i = 0; i < grupos.Count; i++)
            foreach (var p in grupos[i]) (p.Grupo, p.EnGrupo) = (i + 1, grupos[i].Count);
        return grupos;
    }

    /// <summary>Rival que marca el ritmo: se turnan los que van mas frescos.</summary>
    private Participante Tirador(List<Participante> grupo)
    {
        // Subiendo marcan el ritmo los mejores escaladores; en llano, los rodadores.
        bool subida = grupo[0].Motor.TramoActual.PendientePct > 3;
        var candidatos = grupo.Where(p => p != Jugador)
            .OrderByDescending(p => p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista) > 0.5)
            .ThenByDescending(p => subida ? p.Ciclista.Atributos.Escalador : p.Ciclista.Atributos.Rodador)
            .ThenBy(p => p.Dorsal)   // desempate fijo: si no, el relevo salta a cada paso
            .ToList();
        if (candidatos.Count == 0) return Jugador;
        int frescos = Math.Max(1, candidatos.Count / 4);
        return candidatos[(int)(TiempoS / RelevoS) * 7 % frescos];
    }

    private static double FactorAire(Participante p, List<Participante> grupo)
    {
        double d = p.Estado.DistanciaM;
        int delante = grupo.Count(o => o != p && o.Estado.DistanciaM - d is > 0.3 and < 30);
        return delante switch { 0 => 1.0, 1 => 0.70, < 5 => 0.62, < 15 => 0.55, _ => 0.50 };
    }

    private void Marcar(Participante p, Participante referencia, List<Participante> grupo, double dt)
    {
        var t = p.Motor.TramoActual;
        double ftp = Fisiologia.Ftp(p.Ciclista, t.PendientePct, p.Estado.TrabajoJ);
        double parte = t.PendientePct > 3 ? 0.97 : 0.72;
        // Si aun no va delante, aprieta un poco para pasar al frente.
        if (grupo.Max(o => o.Estado.DistanciaM) - p.Estado.DistanciaM > 3) parte *= 1.2;
        var k = Automaticos(p, Postura.Sentado);
        Mover(p, k, new Ayuda(FactorAire(p, grupo), ftp * parte), dt);
    }

    private void Seguir(Participante p, Participante referencia, List<Participante> grupo, Postura posturaJugador, double dt)
    {
        // Sitio que quiere ocupar, en metros por detras de quien tira.
        double hueco = p != Jugador ? 2 + p.Dorsal * 29 % 40
            : Colocacion switch { Colocacion.Cabeza => 3, Colocacion.Medio => 20, _ => 40 };
        double error = referencia.Estado.DistanciaM - hueco - p.Estado.DistanciaM;
        double v = p.Estado.VelocidadMs;
        double deseada = Math.Max(1, referencia.Estado.VelocidadMs + Math.Clamp(error * 0.2, -0.7, 2.0));

        var k = Automaticos(p, p == Jugador ? posturaJugador : Postura.Sentado);
        var t = p.Motor.TramoActual;
        double aire = FactorAire(p, grupo);
        double masa = p.Ciclista.PesoKg + p.Ciclista.Bicicleta.PesoKg;
        var condiciones = new Condiciones(masa, t.PendientePct, t.Carretera, k.Postura,
            VientoCaraMs: p.Motor.VientoCaraMs, AltitudM: t.AltitudInicio, FactorAire: aire);
        double fuerza = Fisica.Resistencia(deseada, condiciones) + masa * (deseada - v);
        double potencia = Math.Max(0, fuerza * Math.Max(v, 2) / Fisica.Rendimiento);
        Mover(p, k, new Ayuda(aire, potencia, deseada + 1), dt);
    }

    /// <summary>Marcha automatica para una cadencia comoda.</summary>
    private static Controles Automaticos(Participante p, Postura postura)
    {
        var bici = p.Ciclista.Bicicleta;
        var (plato, pinon) = bici.MarchaPara(p.Estado.VelocidadMs, 90);
        return new Controles(plato, pinon, 5, postura);
    }

    private static void Mover(Participante p, Controles k, Ayuda ayuda, double dt)
    {
        p.Controles = k;
        p.Motor.Paso(k, dt, ayuda);
    }
}
