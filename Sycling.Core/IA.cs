namespace Sycling.Core;

public enum Dificultad { Facil, Normal, Dificil }
public enum Papel { Lider, Sprinter, Escalador, Rodador, Gregario }

/// <summary>
/// Las decisiones de los rivales. La dificultad cambia cuando y como deciden,
/// nunca sus fuerzas: todos usan la misma fisica que el jugador.
/// </summary>
public sealed class IA(Dificultad dificultad, int semilla)
{
    private readonly Random _azar = new(semilla);
    public Dificultad Dificultad => dificultad;

    private T Segun<T>(T facil, T normal, T dificil) => dificultad switch
    {
        Dificultad.Facil => facil,
        Dificultad.Normal => normal,
        _ => dificil,
    };

    public static double Reserva(Participante p) =>
        p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista);

    /// <summary>Barra de etapa que le queda, de 0 a 1.</summary>
    public static double Energia(Participante p) => p.Motor.EnergiaRestante;

    /// <summary>Reparte los papeles de cada equipo segun los atributos.</summary>
    public static void RepartirPapeles(IEnumerable<Participante> todos)
    {
        foreach (var equipo in todos.GroupBy(p => p.Equipo))
        {
            var libres = equipo.ToList();
            void Dar(Papel papel, Func<Atributos, int> nota)
            {
                var elegido = libres.MaxBy(p => nota(p.Ciclista.Atributos));
                if (elegido is null) return;
                elegido.Papel = papel;
                libres.Remove(elegido);
            }
            Dar(Papel.Lider, a => a.Escalador + a.Rodador + a.Resistencia);
            Dar(Papel.Sprinter, a => a.Sprint);
            Dar(Papel.Escalador, a => a.Escalador);
            Dar(Papel.Rodador, a => a.Rodador);
        }
    }

    /// <summary>Segundos que tarda en salir a por un ataque.</summary>
    public double Reaccion(Participante p) =>
        Segun(12.0, 5.0, 2.0) + p.Dorsal * 31 % 13 / 12.0 * Segun(6, 4, 1);

    /// <summary>Si le merece la pena responder.</summary>
    public bool Responde(Participante p, Participante atacante, bool equipoDelante)
    {
        if (p.Equipo == atacante.Equipo) return false;
        if (dificultad == Dificultad.Facil) return Reserva(p) > 0.1;   // a todo, y se queman
        if (Reserva(p) < 0.35 || Energia(p) < 0.25) return false;
        bool subida = p.Motor.TramoActual.PendientePct > 3;
        bool lesToca = p.Papel == Papel.Lider
            || p.Papel == (subida ? Papel.Escalador : Papel.Rodador);
        // En dificil, los gregarios cazan si su equipo no tiene a nadie delante.
        return lesToca || dificultad == Dificultad.Dificil && p.Papel == Papel.Gregario && !equipoDelante;
    }

    /// <summary>Elige, si acaso, quien ataca en este grupo. Se consulta cada 10 segundos.</summary>
    public Participante? Atacante(List<Participante> grupo, Participante jugador, double faltanM)
    {
        if (grupo.Count < 5 || faltanM < 1000) return null;
        double pendiente = grupo[0].Motor.TramoActual.PendientePct;
        bool momento = Segun(true,
            pendiente > 4 || faltanM < 8000,
            pendiente > 5 || faltanM < 5000);
        if (!momento || pendiente < -2) return null;
        if (_azar.NextDouble() > Segun(0.03, 0.08, 0.12)) return null;

        double minima = Segun(0.4, 0.6, 0.7);
        var candidatos = grupo.Where(p => p != jugador && !p.Manual && p.Colocacion is null && Reserva(p) > minima && Energia(p) > 0.35
            && (dificultad == Dificultad.Facil || p.Papel is Papel.Escalador or Papel.Lider
                || pendiente <= 4 && p.Papel == Papel.Rodador)).ToList();
        return candidatos.Count == 0 ? null : candidatos[_azar.Next(candidatos.Count)];
    }

    public double DuracionAtaque() => 20 + _azar.NextDouble() * 25;

    /// <summary>A cuantos metros de meta lanzan el sprint.</summary>
    public double SprintM => Segun(700.0, 350.0, 230.0);

    /// <summary>Cuanto aprietan los grupos que persiguen.</summary>
    public double Caza => Segun(1.0, 1.08, 1.15);
}
