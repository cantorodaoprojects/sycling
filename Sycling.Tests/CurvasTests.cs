using Sycling.Core;

namespace Sycling.Tests;

public class CurvasTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    [Fact]
    public void Las_curvas_cerradas_son_mas_lentas_y_la_habilidad_ayuda()
    {
        var suave = new Curva(100, 45, TipoCarretera.Pequena);
        var cerrada = new Curva(100, 90, TipoCarretera.Pequena);
        Assert.True(Curvas.Velocidad(cerrada, 60) < Curvas.Velocidad(suave, 60));
        Assert.True(Curvas.Velocidad(cerrada, 90) > Curvas.Velocidad(cerrada, 30));
    }

    [Fact]
    public void Bajando_frena_antes_de_las_curvas()
    {
        var motor = new Motor(Carga.Etapa(Leer("etapas/zigzag.json")),
            Carga.Ciclista(Leer("ciclistas/base.json")));
        bool freno = false;
        while (!motor.Terminada && motor.Estado.TiempoS < 7200)
        {
            motor.Paso(new Controles(38, motor.TramoActual.PendientePct > 2 ? 24 : 12, 6));
            freno |= motor.Estado.Frenando;
        }
        Assert.True(motor.Terminada);
        Assert.True(freno);
    }
}
