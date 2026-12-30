namespace Sycling.Core;

/// <summary>Lo que puedes pedir a un companero.</summary>
public enum OrdenEquipo { Libre, Tirar, Proteger }

public enum Viaje { Ninguno, AlCoche, Repartiendo }

/// <summary>Avituallamiento: bajar al coche, cargar y repartir a los companeros al remontar.</summary>
public sealed partial class Peloton
{
    public const double CocheM = 15;                 // el coche va tras el ultimo del grupo
    private const double EsperaS = 600;              // cada cuanto puede volver a tomar algo
    private const double SinAvituallarM = 5000;      // en el final no se avitualla

    /// <summary>En "como equipo" manejas a todos en detalle; si no, a los companeros solo les das ordenes.</summary>
    public bool ModoEquipo { get; init; } = true;

    public bool PuedeAvituallar(Participante p) =>
        p.LlegadaS is null && LongitudM - p.Estado.DistanciaM > SinAvituallarM;

    /// <summary>Le manda al coche a por agua (barra de ataques) o geles (barra de etapa).</summary>
    public void PedirAvituallamiento(Participante p, bool agua, bool geles)
    {
        if (!PuedeAvituallar(p)) return;
        p.LlevaAgua |= agua;
        p.LlevaGeles |= geles;
        if (p.Viaje == Viaje.Ninguno) (p.Viaje, p.ViajeS) = (Viaje.AlCoche, TiempoS);
    }

    private void Tomar(Participante p, bool agua, bool geles)
    {
        if (agua && TiempoS >= p.ProximaAguaS)
        {
            p.Motor.Avituallar(agua: true, geles: false);
            p.ProximaAguaS = TiempoS + EsperaS;
        }
        if (geles && TiempoS >= p.ProximoGelS)
        {
            p.Motor.Avituallar(agua: false, geles: true);
            p.ProximoGelS = TiempoS + EsperaS;
        }
    }

    /// <summary>Mueve al que va a por bidones. Devuelve false si no esta en ello.</summary>
    private bool Recado(Participante p, Participante referencia, List<Participante> grupo, double dt)
    {
        if (p.Viaje == Viaje.Ninguno) return false;
        bool caducado = TiempoS - p.ViajeS > 240;

        if (p.Viaje == Viaje.AlCoche)
        {
            double coche = grupo[^1].Estado.DistanciaM - CocheM;
            // Se deja caer hasta el coche, sin llegar a pararse.
            Seguir(p, referencia, grupo, referencia.Estado.DistanciaM - coche, Postura.Sentado, dt, 2.5);
            if (p.Estado.DistanciaM <= coche + CocheM + 4 || caducado)
            {
                Tomar(p, p.LlevaAgua, p.LlevaGeles);
                (p.Viaje, p.ViajeS) = (Viaje.Repartiendo, TiempoS);
            }
            return true;
        }

        Seguir(p, referencia, grupo, 4, Postura.Sentado, dt);
        foreach (var companero in grupo.Where(o => o != p && o.Equipo == p.Equipo
                     && Math.Abs(o.Estado.DistanciaM - p.Estado.DistanciaM) < 4))
            Tomar(companero, p.LlevaAgua, p.LlevaGeles);
        if (referencia.Estado.DistanciaM - p.Estado.DistanciaM < 8 || caducado)
        {
            (p.Viaje, p.LlevaAgua, p.LlevaGeles) = (Viaje.Ninguno, false, false);
        }
        return true;
    }

    /// <summary>Los rivales tambien se avituallan: un gregario por equipo cuando hace falta.</summary>
    private void AvituallarRivales()
    {
        double umbral = _ia.Dificultad switch { Dificultad.Facil => 0.4, Dificultad.Normal => 0.6, _ => 0.7 };
        foreach (var equipo in _todos.Where(p => p.Equipo != Jugador.Equipo && p.LlegadaS is null).GroupBy(p => p.Equipo))
        {
            if (equipo.Any(p => p.Viaje != Viaje.Ninguno)) continue;
            var falta = equipo.FirstOrDefault(p => TiempoS >= p.ProximoGelS && PuedeAvituallar(p)
                && (IA.Energia(p) < umbral || IA.Reserva(p) < 0.3));
            if (falta is null) continue;
            var recadero = equipo.Where(p => p.Grupo == falta.Grupo)
                .OrderBy(p => p.Papel is Papel.Lider or Papel.Sprinter)
                .ThenByDescending(p => p.Papel == Papel.Gregario).ThenBy(p => p.Dorsal).First();
            PedirAvituallamiento(recadero, agua: true, geles: true);
        }
    }
}
