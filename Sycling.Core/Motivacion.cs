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

    /// <summary>De -2 (muy baja) a 2 (muy alta), para mostrarlo sin porcentajes.</summary>
    public static int Nivel(double factor) => ((factor - 1) * 100) switch
    {
        >= 2 => 2,
        >= 0.7 => 1,
        > -0.7 => 0,
        > -2 => -1,
        _ => -2,
    };
}
