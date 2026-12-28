using Sycling.Core;

namespace Sycling.Tests;

public class TrazadoTests
{
    // Al este y despues al sur: un giro a la derecha a los 100 m.
    private static readonly IReadOnlyList<Tramo> Esquina = new Etapa
    {
        Nombre = "Esquina",
        Viento = new Viento { Velocidad = 0, Direccion = 0 },
        Puntos =
        [
            new Punto { X = 0, Y = 0, Altitud = 0, Carretera = TipoCarretera.Nacional },
            new Punto { X = 100, Y = 0, Altitud = 0, Carretera = TipoCarretera.Nacional },
            new Punto { X = 100, Y = -100, Altitud = 0, Carretera = TipoCarretera.Nacional },
        ],
    }.Tramos();

    [Fact]
    public void La_curva_se_toma_poco_a_poco()
    {
        Assert.Equal(90.0, Trazado.Rumbo(Esquina, 50), 3);
        Assert.InRange(Trazado.Rumbo(Esquina, 100), 100, 170);
        Assert.Equal(180.0, Trazado.Rumbo(Esquina, 150), 3);
    }

    [Fact]
    public void Un_giro_a_la_derecha_se_va_hacia_la_derecha()
    {
        var (x, y) = Trazado.Posicion(Esquina, 50, 160, 90);
        Assert.InRange(x, 40, 62);
        Assert.InRange(y, 48, 72);
    }
}
