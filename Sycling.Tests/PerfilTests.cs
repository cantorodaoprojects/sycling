using Sycling.Core;

namespace Sycling.Tests;

public class PerfilTests
{
    [Fact]
    public void La_altitud_sigue_los_puntos_de_la_etapa()
    {
        var etapa = Carga.Etapa(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "data", "etapas/prueba.json")));
        var tramos = etapa.Tramos();
        for (int i = 0; i < tramos.Count; i++)
            Assert.Equal(etapa.Puntos[i].Altitud, Perfil.Altitud(tramos, tramos[i].InicioM), 3);
        Assert.Equal(etapa.Puntos[^1].Altitud, Perfil.Altitud(tramos, 1e9), 3);
    }
}
