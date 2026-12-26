namespace Sycling.Core;

public static class Perfil
{
    /// <summary>Altitud en un punto del recorrido; fuera de la etapa, la del extremo.</summary>
    public static double Altitud(IReadOnlyList<Tramo> tramos, double distanciaM)
    {
        var ultimo = tramos[^1];
        double d = Math.Clamp(distanciaM, 0, ultimo.InicioM + ultimo.LongitudM);
        var t = tramos.Last(x => x.InicioM <= d);
        return t.AltitudInicio + (d - t.InicioM) * Math.Sin(Math.Atan(t.PendientePct / 100));
    }
}
