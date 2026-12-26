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
    public void Importa_8_equipos_de_6_corredores() => ConBase(bd =>
    {
        var corredores = bd.Corredores();
        Assert.Equal(48, corredores.Count);
        Assert.Equal(8, corredores.GroupBy(c => c.Equipo).Count());
        Assert.True(corredores.GroupBy(c => c.Equipo).All(e => e.Count() == 6));
    });

    [Fact]
    public void Importar_dos_veces_no_duplica() => ConBase(bd =>
    {
        bd.ImportarCarpeta(Path.Combine(AppContext.BaseDirectory, "data"));
        Assert.Equal(48, bd.Corredores().Count);
        Assert.Equal(3, bd.Etapas().Count);
        Assert.Equal(1, bd.Carreras().Count);
    });

    [Fact]
    public void La_carrera_de_prueba_tiene_las_tres_etapas_en_orden() => ConBase(bd =>
    {
        var etapas = bd.EtapasDe("Vuelta de prueba");
        Assert.Equal(3, etapas.Count);
        Assert.True(etapas[0].Nombre.StartsWith("Etapa 1"));
        Assert.True(etapas[2].Nombre.StartsWith("Etapa 3"));
    });
}
