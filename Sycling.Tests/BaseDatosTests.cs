using Sycling.Datos;

namespace Sycling.Tests;

public class BaseDatosTests
{
    private static void ConBase(Action<BaseDatos> prueba)
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"sycling-{Guid.NewGuid():N}.db");
        var bd = new BaseDatos(ruta);
        try
        {
            bd.ImportarCarpeta(Path.Combine(AppContext.BaseDirectory, "data"));
            prueba(bd);
        }
        finally
        {
            bd.Dispose();
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Importa_18_equipos_ProTour_y_22_continentales() => ConBase(bd =>
    {
        var equipos = bd.Equipos();
        Assert.Equal(18, equipos.Count(e => e.Categoria == CategoriaEquipo.ProTour));
        Assert.Equal(22, equipos.Count(e => e.Categoria == CategoriaEquipo.Continental));
        Assert.Equal(530, bd.Corredores().Count);
    });

    [Fact]
    public void Importar_dos_veces_no_duplica() => ConBase(bd =>
    {
        bd.ImportarCarpeta(Path.Combine(AppContext.BaseDirectory, "data"));
        Assert.Equal(530, bd.Corredores().Count);
        Assert.Equal(7, bd.Etapas().Count);
        Assert.Equal(4, bd.Carreras().Count);
    });

    [Fact]
    public void La_carrera_de_prueba_tiene_las_tres_etapas_en_orden() => ConBase(bd =>
    {
        var etapas = bd.EtapasDe("Vuelta de prueba");
        Assert.Equal(3, etapas.Count);
        Assert.StartsWith("Etapa 1", etapas[0].Nombre);
        Assert.StartsWith("Etapa 3", etapas[2].Nombre);
    });

    [Fact]
    public void El_calendario_ordena_por_fecha() => ConBase(bd =>
    {
        bd.GuardarCarrera("Primera", 2, 1, ["1-llana", "1-llana"]);
        var calendario = bd.Calendario();
        Assert.Equal(5, calendario.Count);
        Assert.Equal("Primera", calendario[0].Nombre);
        Assert.Equal(2, calendario[0].Etapas.Count);
        bd.BorrarCarrera("Primera");
        Assert.Equal(4, bd.Calendario().Count);
    });

    [Fact]
    public void No_guarda_una_carrera_con_fecha_imposible() => ConBase(bd =>
        Assert.Throws<Sycling.Core.DatosInvalidosException>(() =>
            bd.GuardarCarrera("Mala", 2, 30, ["1-llana"])));
}
