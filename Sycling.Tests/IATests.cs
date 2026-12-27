using Sycling.Core;

namespace Sycling.Tests;

public class IATests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static Peloton Nuevo(Dificultad dificultad)
    {
        var ciclista = Carga.Ciclista(Leer("ciclistas/base.json"));
        return new Peloton(Carga.Etapa(Leer("etapas/3-montana.json")),
            Enumerable.Range(1, 12).Select(d => (d, d % 2 == 0 ? "A" : "B", ciclista)), 1, dificultad);
    }

    [Fact]
    public void Cada_equipo_tiene_un_lider_y_un_sprinter()
    {
        var p = Nuevo(Dificultad.Normal);
        foreach (var equipo in p.Participantes.GroupBy(x => x.Equipo))
        {
            Assert.Single(equipo.Where(x => x.Papel == Papel.Lider));
            Assert.Single(equipo.Where(x => x.Papel == Papel.Sprinter));
        }
    }

    [Theory]
    [InlineData((int)Dificultad.Facil)]
    [InlineData((int)Dificultad.Dificil)]
    public void Los_rivales_atacan_y_la_etapa_termina(int nivel)
    {
        var p = Nuevo((Dificultad)nivel);
        for (int i = 0; i < 100_000 && p.Participantes.Any(x => x.LlegadaS is null); i++)
            p.Paso(new Controles(38, 21, 6));
        Assert.True(p.Ataques > 0);
        Assert.True(p.Participantes.All(x => x.LlegadaS is not null));
    }
}
