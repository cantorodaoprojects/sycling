namespace Sycling.Core;

/// <summary>Todo lo que se opone o ayuda al avance en un momento dado.</summary>
public sealed record Condiciones(
    double MasaKg, double PendientePct, TipoCarretera Carretera,
    Postura Postura = Postura.Sentado, Rebufo Rebufo = Rebufo.Ninguno,
    double VientoCaraMs = 0, double AltitudM = 0, double? FactorAire = null);

public static class Fisica
{
    public const double Gravedad = 9.81;
    public const double Rendimiento = 0.975;   // perdidas en la transmision
    public const double PasoS = 0.1;

    public static double CdA(Postura p) => p switch
    {
        Postura.Acoplado => 0.26,
        Postura.DePie => 0.40,
        _ => 0.32,
    };

    public static double Crr(TipoCarretera c) => c switch
    {
        TipoCarretera.Pequena => 0.0050,
        TipoCarretera.Mediana => 0.0045,
        _ => 0.0040,
    };

    private static double FactorRebufo(Rebufo r) => r switch
    {
        Rebufo.Rueda => 0.70,
        Rebufo.Grupo => 0.55,
        _ => 1.0,
    };

    public static double DensidadAire(double altitudM) => 1.225 * Math.Exp(-altitudM / 8500);

    /// <summary>Fuerza en contra, en newtons. Negativa si la bajada o el viento empujan.</summary>
    public static double Resistencia(double v, Condiciones c)
    {
        double angulo = Math.Atan(c.PendientePct / 100);
        double peso = c.MasaKg * Gravedad;
        double aire = v + c.VientoCaraMs;
        double aero = 0.5 * DensidadAire(c.AltitudM) * CdA(c.Postura) * aire * Math.Abs(aire) * (c.FactorAire ?? FactorRebufo(c.Rebufo));
        double rodadura = Crr(c.Carretera) * peso * Math.Cos(angulo);
        return rodadura + peso * Math.Sin(angulo) + aero;
    }

    /// <summary>Velocidad (m/s) tras un paso de tiempo pedaleando con esa potencia.</summary>
    public static double Avanzar(double v, double potenciaW, Condiciones c, double dt = PasoS)
    {
        // A velocidad casi nula la fuerza seria infinita: se limita.
        double empuje = Math.Min(potenciaW * Rendimiento / Math.Max(v, 0.5), c.MasaKg * 3.5);
        double aceleracion = (empuje - Resistencia(v, c)) / c.MasaKg;
        return Math.Max(0, v + aceleracion * dt);
    }
}
