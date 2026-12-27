using Sycling.Core;

namespace Sycling.Tests;

public class SituacionTests
{
    [Fact]
    public void Los_grupos_salen_ordenados_con_su_hueco()
    {
        var etapa = Carga.Etapa(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "data", "etapas/1-llana.json")));
        var ciclista = Carga.Ciclista(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "data", "ciclistas/base.json")));
        var peloton = new Peloton(etapa, Enumerable.Range(1, 4).Select(d => (d, "A", ciclista)), 1);

        var grupos = GrupoEnCarrera.De(peloton);

        Assert.Equal(4, grupos.Sum(g => g.Corredores.Count));
        Assert.Equal(0.0, grupos[0].HuecoS, 3);
    }
}
