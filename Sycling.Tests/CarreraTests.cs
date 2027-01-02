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
    public void El_libro_tiene_una_pestana_por_etapa_y_por_clasificacion()
    {
        var hojas = Dos().Hojas(["E1", "E2"], null);
        Assert.Equal(6, hojas.Count);   // dos etapas, general, montana, puntos y equipos
        Assert.Equal(4, hojas[0].Filas.Count);
        Assert.Equal(7, Dos().Hojas(["E1", "E2"], [new("Uno", "A", 20)]).Count);
    }

    [Fact]
    public void El_xlsx_es_un_zip_con_todas_sus_hojas()
    {
        using var memoria = new MemoryStream();
        Excel.Escribir(memoria, [new("Una & otra", [["a", "b"], [1, TimeSpan.FromSeconds(3725)]]), new("Dos", [["c"]])]);
        memoria.Position = 0;
        using var zip = new System.IO.Compression.ZipArchive(memoria);
        Assert.NotNull(zip.GetEntry("xl/workbook.xml"));
        foreach (var entrada in zip.Entries)
        {
            using var flujo = entrada.Open();
            System.Xml.Linq.XDocument.Load(flujo);   // falla si el XML esta mal formado
        }
        Assert.NotNull(zip.GetEntry("xl/worksheets/sheet2.xml"));
    }

    [Fact]
    public void Los_nombres_de_pestana_se_limpian() =>
        Assert.Equal("Etapa 1 llana", Excel.NombreDePestana("Etapa 1: llana"));
}
