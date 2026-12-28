namespace Sycling.Core;

/// <summary>Forma de la carretera vista desde arriba, con las esquinas redondeadas.</summary>
public static class Trazado
{
    private const double PasoM = 2;

    /// <summary>Rumbo en grados en un punto; en las curvas cambia poco a poco.</summary>
    public static double Rumbo(IReadOnlyList<Tramo> tramos, double d)
    {
        int i = 0;
        while (i < tramos.Count - 1 && d >= tramos[i + 1].InicioM) i++;
        double rumbo = tramos[i].Rumbo;

        // Cerca de la union con el tramo anterior o el siguiente se mezcla el giro.
        foreach (int union in new[] { i, i + 1 })
        {
            if (union <= 0 || union >= tramos.Count) continue;
            var t = tramos[union];
            double largo = Math.Max(10, Math.Abs(t.Giro) * 0.4);
            double parte = (d - (t.InicioM - largo / 2)) / largo;
            if (parte is > 0 and < 1)
                return tramos[union - 1].Rumbo + t.Giro * parte;
        }
        return rumbo;
    }

    /// <summary>
    /// Metros desde "desde" hasta "hasta", en ejes de quien mira: x hacia donde avanza
    /// (segun rumbo0) e y hacia su derecha.
    /// </summary>
    public static (double X, double Y) Posicion(IReadOnlyList<Tramo> tramos, double desde, double hasta, double rumbo0)
    {
        double x = 0, y = 0, d = desde, sentido = Math.Sign(hasta - desde);
        while (Math.Abs(hasta - d) > 1e-6)
        {
            double paso = Math.Min(PasoM, Math.Abs(hasta - d)) * sentido;
            double angulo = (Rumbo(tramos, d + paso / 2) - rumbo0) * Math.PI / 180;
            x += Math.Cos(angulo) * paso;
            y += Math.Sin(angulo) * paso;
            d += paso;
        }
        return (x, y);
    }
}
