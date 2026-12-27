using Sycling.Core;

namespace Sycling.Tests;

public class OrdenesTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static Peloton Nuevo()
    {
        var ciclista = Carga.Ciclista(Leer("ciclistas/base.json"));
        return new Peloton(Carga.Etapa(Leer("etapas/1-llana.json")),
            Enumerable.Range(1, 24).Select(d => (d, d <= 6 ? "A" : "B", ciclista)), 1);
    }

    private static void Rodar(Peloton p, int segundos)
    {
        for (int i = 0; i < segundos * 10; i++) p.Paso(new Controles(54, 17, 5));
    }

    [Fact]
    public void Solo_se_dan_ordenes_a_tu_equipo()
    {
        var p = Nuevo();
        Assert.Equal(6, p.Equipo.Count);
        var rival = p.Participantes.First(x => x.Equipo == "B");
        p.CambiarModo(rival);
        Assert.False(rival.Manual);
    }

    [Fact]
    public void Un_companero_en_manual_obedece_su_intensidad()
    {
        var p = Nuevo();
        Rodar(p, 60);
        var companero = p.Equipo[1];
        p.CambiarModo(companero);
        companero.Mando!.Apretar(10);
        Rodar(p, 10);
        Assert.True(companero.Estado.PotenciaW > p.Jugador.Estado.PotenciaW * 1.3);
    }

    [Fact]
    public void Un_companero_va_donde_se_le_manda()
    {
        var p = Nuevo();
        var companero = p.Equipo[1];
        p.CambiarColocacion(companero);   // cabeza
        Rodar(p, 120);
        int Puesto() => p.Clasificacion().ToList().IndexOf(companero);
        int delante = Puesto();
        p.CambiarColocacion(companero);   // medio
        p.CambiarColocacion(companero);   // cola
        Rodar(p, 120);
        Assert.True(Puesto() > delante + 8);
    }
}
