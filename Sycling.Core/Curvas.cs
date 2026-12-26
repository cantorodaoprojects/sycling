namespace Sycling.Core;

public sealed record Curva(double PosicionM, double Giro, TipoCarretera Carretera);

/// <summary>Velocidad maxima segun curvas, pendiente y habilidad. Valores de partida.</summary>
public static class Curvas
{
    private const double GiroMinimo = 20;   // menos que esto se toma sin frenar
    private const double MargenM = 10;      // la curva ocupa unos metros antes y despues

    public static IEnumerable<Curva> De(IReadOnlyList<Tramo> tramos) =>
        tramos.Where(t => Math.Abs(t.Giro) >= GiroMinimo)
              .Select(t => new Curva(t.InicioM, t.Giro, t.Carretera));

    /// <summary>Velocidad (m/s) a la que se puede trazar.</summary>
    public static double Velocidad(Curva c, int habilidad)
    {
        // Radio de una curva de 90 grados: mas amplio cuanto mejor es la carretera.
        double radio90 = c.Carretera switch
        {
            TipoCarretera.Pequena => 15,
            TipoCarretera.Mediana => 30,
            _ => 70,
        };
        double radio = radio90 * 90 / Math.Abs(c.Giro);
        double agarre = 0.25 + 0.25 * habilidad / 100.0;
        return Math.Sqrt(agarre * Fisica.Gravedad * radio);
    }

    /// <summary>Maxima velocidad ahora para poder frenar a tiempo (frenado automatico).</summary>
    public static double Limite(IEnumerable<Curva> curvas, double distanciaM, double pendientePct, int habilidad)
    {
        double frenada = 2.0 + 2.0 * habilidad / 100.0;   // m/s2
        // En bajada, el que tiene menos habilidad no se deja llevar tanto.
        double limite = pendientePct < -2 ? (60 + 40 * habilidad / 100.0) / 3.6 : double.MaxValue;
        foreach (var c in curvas)
        {
            double falta = c.PosicionM - MargenM - distanciaM;
            if (distanciaM > c.PosicionM + MargenM) continue;
            double v = Velocidad(c, habilidad);
            limite = Math.Min(limite, Math.Sqrt(v * v + 2 * frenada * Math.Max(0, falta)));
        }
        return limite;
    }
}
