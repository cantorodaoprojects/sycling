namespace Sycling.Core;

/// <summary>Capacidades del ciclista. Todos los numeros son de partida, para ajustar.</summary>
public static class Fisiologia
{
    private static readonly double[] PorcentajeFtp = [0.45, 0.55, 0.65, 0.75, 0.85, 0.95, 1.05, 1.30, 1.90];

    public const double CadenciaLimite = 130;   // por encima no se puede pedalear

    /// <summary>Potencia sostenible: manda el rodador en llano y el escalador al 6 % o mas.</summary>
    public static double Ftp(Ciclista c, double pendientePct, double trabajoJ)
    {
        var a = c.Atributos;
        double mezcla = Math.Clamp(pendientePct / 6, 0, 1);
        double atributo = a.Rodador + (a.Escalador - a.Rodador) * mezcla;
        double fresca = (2.0 + 3.5 * atributo / 100) * c.PesoKg;
        double caida = 0.30 - 0.20 * a.Resistencia / 100.0;   // por cada 3000 kJ
        return fresca * Math.Max(0.6, 1 - caida * trabajoJ / 3_000_000);
    }

    public static double PotenciaMaxima(Ciclista c) => (8 + 12 * c.Atributos.Sprint / 100.0) * c.PesoKg;

    /// <summary>Reserva anaerobica (W') en julios.</summary>
    public static double ReservaMaxima(Ciclista c) => 10_000 + 200 * c.Atributos.Energia;

    /// <summary>Potencia que pide el jugador, sin contar la cadencia.</summary>
    public static double PotenciaPedida(Ciclista c, Controles k, double ftp, double reserva)
    {
        double postura = k.Postura switch { Postura.DePie => 1.0, Postura.Sentado => 0.85, _ => 0.75 };
        // El pico se apaga segun se vacia la reserva.
        double lleno = reserva / ReservaMaxima(c);
        double maxima = ftp + (PotenciaMaxima(c) * postura - ftp) * (0.3 + 0.7 * lleno);
        double sostenida = k.Postura == Postura.Acoplado ? ftp * 0.95 : ftp;
        return k.Intensidad == 10 ? maxima : Math.Min(PorcentajeFtp[k.Intensidad - 1] * sostenida, maxima);
    }

    /// <summary>1 con cadencia comoda; menos cuanto mas lejos del rango.</summary>
    public static double FactorCadencia(double rpm, Controles k)
    {
        var (min, max) = k.Intensidad == 10 ? (90.0, 120.0)
            : k.Postura == Postura.DePie ? (60.0, 90.0) : (80.0, 100.0);
        if (rpm < min) return Math.Max(0.5, 1 - 0.01 * (min - rpm));
        if (rpm > max) return Math.Max(0.3, 1 - 0.02 * (rpm - max));
        return 1;
    }

    public static double PulsoObjetivo(double coste, double ftp, double trabajoJ)
    {
        double esfuerzo = Math.Clamp((coste / ftp - 0.4) / 0.8, 0, 1);
        double deriva = 8 * Math.Min(1, trabajoJ / 3_000_000);
        return Math.Min(190, 120 + 70 * esfuerzo + deriva);
    }
}
