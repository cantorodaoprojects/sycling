using Sycling.Core;

namespace Sycling.Tests;

public class MandoTests
{
    [Fact]
    public void Las_marchas_y_la_intensidad_no_se_salen_de_rango()
    {
        var mando = new Mando(new Bicicleta { PesoKg = 8, Platos = [38, 54], Pinones = [10, 11, 12] });
        for (int i = 0; i < 20; i++) { mando.MasDuro(); mando.Apretar(1); }
        Assert.Equal(10, mando.Controles.Pinon);
        Assert.Equal(10, mando.Controles.Intensidad);
        for (int i = 0; i < 20; i++) mando.MasSuave();
        Assert.Equal(12, mando.Controles.Pinon);
    }
}
