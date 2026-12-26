using Sycling.Core;

namespace Sycling.Tests;

public class CierreTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static Motor Nuevo(string etapa) => new(
        Carga.Etapa(Leer($"etapas/{etapa}.json")), Carga.Ciclista(Leer("ciclistas/base.json")));

    [Theory]
    [InlineData("1-llana")]
    [InlineData("2-media-montana")]
    [InlineData("3-montana")]
    public void Las_tres_etapas_se_pueden_terminar(string etapa)
    {
        var m = Nuevo(etapa);
        var r = new Resumen();
        while (!m.Terminada && m.Estado.TiempoS < 20_000)
        {
            double p = m.TramoActual.PendientePct;
            m.Paso(new Controles(p > 2 ? 38 : 54, p > 6 ? 24 : p > 2 ? 21 : 15, 5));
            r.Anotar(m.Estado);
        }
        Assert.True(m.Terminada);
        Assert.InRange(r.MediaKmh, 10, 55);
    }

    [Fact]
    public void Cambiar_de_plato_no_cambia_la_cadencia_de_golpe()
    {
        var m = Nuevo("1-llana");
        for (int i = 0; i < 600; i++) m.Paso(new Controles(38, 15, 3));
        double antes = m.Estado.CadenciaRpm;
        m.Paso(new Controles(54, 15, 3));
        Assert.InRange(m.Estado.CadenciaRpm - antes, -8, 8);
    }
}
