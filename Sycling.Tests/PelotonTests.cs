using Sycling.Core;
using Sycling.Datos;

namespace Sycling.Tests;

public class PelotonTests
{
    private static readonly Controles Suave = new(54, 17, 5);

    private static Peloton Nuevo(int etapa = 0)
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"sycling-{Guid.NewGuid():N}.db");
        using var bd = new BaseDatos(ruta);
        bd.ImportarCarpeta(Path.Combine(AppContext.BaseDirectory, "data"));
        return new Peloton(bd.Etapas()[etapa],
            Convocatoria.Carrera(bd.Corredores(), [1, 2, 3, 4, 5, 6], 3, 1).Select(c => (c.Dorsal, c.Equipo, c.Ciclista)), 1);
    }

    private static void Rodar(Peloton p, int segundos)
    {
        for (int i = 0; i < segundos * 10; i++) p.Paso(Suave);
    }

    [Fact]
    public void En_llano_el_peloton_rueda_junto()
    {
        var p = Nuevo();
        Rodar(p, 600);
        Assert.True(p.Jugador.EnGrupo >= 40);
    }

    [Fact]
    public void A_cabeza_se_va_por_delante_que_a_cola()
    {
        var p = Nuevo();
        p.Colocacion = Colocacion.Cabeza;
        Rodar(p, 120);
        int Puesto() => p.Clasificacion().ToList().IndexOf(p.Jugador);
        int delante = Puesto();
        p.Colocacion = Colocacion.Cola;
        Rodar(p, 120);
        Assert.True(Puesto() > delante + 10);
    }

    [Fact]
    public void Un_ataque_fuerte_abre_hueco()
    {
        var p = Nuevo();
        p.Colocacion = Colocacion.Cabeza;
        Rodar(p, 120);
        p.DaRelevos = true;
        for (int i = 0; i < 300; i++) p.Paso(new Controles(54, 12, 10, Postura.DePie));
        double perseguidor = p.Participantes.Where(x => x != p.Jugador).Max(x => x.Estado.DistanciaM);
        Assert.True(p.Jugador.Estado.DistanciaM - perseguidor > 10);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Todos_llegan_a_meta(int etapa)
    {
        var p = Nuevo(etapa);
        for (int i = 0; i < 100_000 && p.Participantes.Any(x => x.LlegadaS is null); i++) p.Paso(Suave);
        Assert.True(p.Participantes.All(x => x.LlegadaS is not null));
    }
}
