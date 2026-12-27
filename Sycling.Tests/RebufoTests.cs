using Sycling.Core;

namespace Sycling.Tests;

public class RebufoTests
{
    [Fact]
    public void El_abrigo_se_pierde_con_la_distancia_y_con_el_viento_lateral()
    {
        double pegado = Peloton.Abrigo(1, 10, 0);
        Assert.True(Peloton.Abrigo(5, 10, 0) > pegado);
        Assert.Equal(1.0, Peloton.Abrigo(9, 10, 0), 6);
        Assert.True(Peloton.Abrigo(1, 10, 8) > pegado);
        Assert.Equal(1.0, Peloton.Abrigo(1, 0, 0), 6);
    }

    [Fact]
    public void Bajando_rapido_se_va_casi_en_fila()
    {
        Assert.Equal(7, Peloton.Ancho(TipoCarretera.Nacional, 10));
        Assert.Equal(2, Peloton.Ancho(TipoCarretera.Nacional, 18));
        Assert.Equal(3, Peloton.Ancho(TipoCarretera.Pequena, 5));
    }
}
