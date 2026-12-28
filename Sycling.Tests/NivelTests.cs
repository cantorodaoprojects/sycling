using Sycling.Core;

namespace Sycling.Tests;

public class NivelTests
{
    [Theory]
    [InlineData(1.03, 2)]
    [InlineData(1.01, 1)]
    [InlineData(1.0, 0)]
    [InlineData(0.99, -1)]
    [InlineData(0.96, -2)]
    public void La_motivacion_se_muestra_en_cinco_niveles(double factor, int nivel) =>
        Assert.Equal(nivel, Motivacion.Nivel(factor));
}
