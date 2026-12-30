using Sycling.Core;

namespace Sycling.Tests;

public class CronoTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static Crono Correr(string etapa)
    {
        var ciclista = Carga.Ciclista(Leer("ciclistas/base.json"));
        var corredores = Enumerable.Range(1, 18)
            .Select(d => (d, $"E{(d - 1) / 6}", ciclista with { Nombre = $"C{d}" })).ToList();
        var crono = new Crono(Carga.Etapa(Leer($"etapas/{etapa}.json")), corredores, 1, Dificultad.Normal);
        for (int i = 0; i < 100_000 && crono.Directo.Participantes.Any(p => p.LlegadaS is null); i++)
        {
            crono.Directo.Paso(new Controles(54, 15, 6));
            crono.Apuntar();
        }
        return crono;
    }

    [Fact]
    public void En_la_individual_corres_solo_y_salen_todos_los_tiempos()
    {
        var crono = Correr("6-crono-individual");
        Assert.Equal(1, crono.Directo.Participantes.Count);
        Assert.Equal(18, crono.Resultados().Count);
        Assert.True(crono.Resultados().All(l => l.TiempoS is > 1000 and < 3000));
        Assert.True(crono.Parcial(2) is not null);
    }

    [Fact]
    public void Por_equipos_los_que_llegan_juntos_marcan_el_mismo_tiempo()
    {
        var crono = Correr("7-crono-equipos");
        Assert.Equal(6, crono.Directo.Participantes.Count);
        foreach (var equipo in crono.Resultados().GroupBy(l => l.Equipo))
            Assert.True(equipo.Select(l => l.TiempoS).Order().Take(4).Distinct().Count() == 1);
    }
}
