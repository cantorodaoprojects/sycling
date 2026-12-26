namespace Sycling.Core;

/// <summary>Pequeno plus o lastre segun forma y temperatura. Nunca decisivo.</summary>
public static class Motivacion
{
    /// <summary>Multiplicador de la potencia: entre 0,95 y 1,04.</summary>
    public static double Factor(Ciclista c, Etapa e)
    {
        double forma = 0.03 * (c.Forma - 50) / 50.0;
        double diferencia = Math.Abs(e.Temperatura - c.TemperaturaIdeal);
        // Hasta 5 grados de diferencia suma un 1 %; a partir de 15 resta un 2 %.
        double clima = 0.01 - 0.03 * Math.Clamp((diferencia - 5) / 10, 0, 1);
        return 1 + forma + clima;
    }
}
