using System.Globalization;
using Sycling.Core;

namespace Sycling.Tests;

public class CarreraTests
{
    private static Carrera Dos()
    {
        var c = new Carrera();
        c.Registrar(0, [new(1, "A", "Uno", 100, 1_500_000), new(2, "B", "Dos", 102, 1_500_000), new(3, "B", "Tres", 130, 1_500_000)]);
        c.Registrar(1, [new(1, "A", "Uno", 260, 1_500_000), new(2, "B", "Dos", 200, 1_500_000), new(3, "B", "Tres", 210, 1_500_000)]);
        return c;
    }

    [Fact]
    public void Quien_llega_pegado_marca_el_mismo_tiempo() =>
        Assert.Equal(100.0, Dos().Etapa(0)[1].TiempoS, 3);

    [Fact]
    public void La_general_suma_las_etapas_disputadas()
    {
        var c = Dos();
        Assert.Equal(2, c.General(1)[0].Dorsal);
        Assert.Equal(300.0, c.General(1)[0].TiempoS, 3);
        Assert.Equal(2, c.Equipos(1).Count);
    }

    [Fact]
    public void El_cansancio_se_acumula_y_recuperar_bien_ayuda()
    {
        var c = Dos();
        Assert.Equal(0.0, c.Cansancio(0, 1, 60), 3);
        Assert.True(c.Cansancio(2, 1, 60) > c.Cansancio(1, 1, 60));
        Assert.True(c.Cansancio(1, 1, 90) < c.Cansancio(1, 1, 30));
    }

    [Fact]
    public void El_csv_tiene_una_fila_por_corredor_y_etapa() =>
        Assert.Equal(7, Dos().Csv(CultureInfo.InvariantCulture, ["E1", "E2"]).Trim().Split('\n').Length);
}
