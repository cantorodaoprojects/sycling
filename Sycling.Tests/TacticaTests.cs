using Sycling.Core;
using Sycling.Datos;

namespace Sycling.Tests;

public class TacticaTests
{
    private static Peloton TrasCincoMinutos()
    {
        var etapa = Carga.Etapa(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "data", "etapas/1-llana.json")));
        var corredores = Generador.Liga().Equipos.Take(12)
            .SelectMany((e, i) => e.Corredores.Take(6).Select((c, j) => (i * 6 + j + 1, e.Nombre, c)));
        var peloton = new Peloton(etapa, corredores, 1);
        for (int i = 0; i < 3000; i++) peloton.Paso(new Controles(54, 17, 5));
        return peloton;
    }

    private static List<Participante> Cabeza(Peloton p) =>
        p.Participantes.Where(x => x.Grupo == 1).OrderByDescending(x => x.Estado.DistanciaM).ToList();

    [Fact]
    public void En_un_gran_grupo_tiran_unos_pocos()
    {
        var grupo = Cabeza(TrasCincoMinutos());
        var tiran = grupo.Where(x => x.Tirando).ToList();
        Assert.InRange(tiran.Count, 1, 6);
        Assert.InRange(tiran.Select(x => x.Equipo).Distinct().Count(), 1, 3);
    }

    [Fact]
    public void Los_companeros_ruedan_juntos()
    {
        var grupo = Cabeza(TrasCincoMinutos()).Where(x => !x.Tirando).ToList();
        int pegados = grupo.Zip(grupo.Skip(1)).Count(par => par.First.Equipo == par.Second.Equipo);
        // Al azar coincidirian menos de 1 de cada 10.
        Assert.True(pegados > grupo.Count / 5);
    }
}
