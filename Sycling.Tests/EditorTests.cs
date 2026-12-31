using Sycling.Core;
using Sycling.Datos;

namespace Sycling.Tests;

public class EditorTests
{
    private static string Carpeta => Path.Combine(AppContext.BaseDirectory, "data");

    private static void ConBase(Action<BaseDatos> prueba)
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"sycling-{Guid.NewGuid():N}.db");
        var bd = new BaseDatos(ruta);
        try
        {
            bd.ImportarSiVacia(Carpeta);
            prueba(bd);
        }
        finally
        {
            bd.Dispose();
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Los_cambios_no_se_pisan_al_volver_a_arrancar() => ConBase(bd =>
    {
        bd.GuardarEquipo("Atlántico", bd.Equipos().Single(e => e.Nombre == "Atlántico") with { Nombre = "Océano" });
        bd.ImportarSiVacia(Carpeta);
        Assert.Contains(bd.Corredores(), c => c.Equipo == "Océano");
        Assert.DoesNotContain(bd.Corredores(), c => c.Equipo == "Atlántico");
    });

    [Fact]
    public void Las_plantillas_no_tienen_limite() => ConBase(bd =>
    {
        var uno = bd.Corredores()[0];
        Assert.Equal(531, bd.GuardarCiclista(null, uno.Equipo, uno.Ciclista with { Nombre = "Uno Mas" }));
    });

    [Fact]
    public void No_se_borra_una_etapa_que_esta_en_una_carrera() => ConBase(bd =>
        Assert.Throws<DatosInvalidosException>(() => bd.BorrarEtapa("1-llana")));

    [Fact]
    public void Una_etapa_se_puede_editar_como_segmentos() => ConBase(bd =>
    {
        var original = bd.EtapasConClave()[0].Etapa;
        var nueva = original with { Puntos = Segmentos.APuntos(Segmentos.DeEtapa(original), original.Puntos[0].Altitud) };
        bd.GuardarEtapa("copia", nueva);
        double Largo(Etapa e) => e.Tramos().Sum(t => t.LongitudM);
        Assert.InRange(Largo(nueva) - Largo(original), -20, 20);
        Assert.Equal(8, bd.EtapasConClave().Count);
    });

    [Fact]
    public void Un_segmento_mal_escrito_se_rechaza() =>
        Assert.Throws<DatosInvalidosException>(() => Segmentos.APuntos("10; hola; 90; 3", 100));
}
