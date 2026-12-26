using Sycling.Core;

namespace Sycling.Tests;

public class CargaTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    [Fact]
    public void CargaLaEtapaDePrueba() =>
        Assert.Equal(6, Carga.Etapa(Leer("etapas/prueba.json")).Tramos().Count);

    [Fact]
    public void CargaElCiclistaBase()
    {
        var c = Carga.Ciclista(Leer("ciclistas/base.json"));
        Assert.Equal(11.367, c.Bicicleta.Desarrollo(54, 10), 3);
    }

    [Fact]
    public void ElVientoDelOesteEmpujaHaciaElEste()
    {
        var viento = new Viento { Velocidad = 36, Direccion = 270 };
        Assert.Equal(-10, viento.DeCara(90), 6);
        Assert.Equal(10, viento.DeCara(270), 6);
    }

    [Theory]
    [InlineData("\"carretera\": 3", "\"carretera\": 7")]
    [InlineData("\"altitud\": 805", "\"altitud\": 3000")]
    [InlineData("\"velocidad\": 18", "\"velocidad\": -1")]
    [InlineData("\"altitud\": 805,", "")]
    public void RechazaDatosErroneos(string original, string erroneo)
    {
        var json = Leer("etapas/prueba.json").Replace(original, erroneo);
        Assert.Throws<DatosInvalidosException>(() => Carga.Etapa(json));
    }
}
