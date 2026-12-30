using Sycling.Core;

namespace Sycling.Tests;

public class AvituallamientoTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static Peloton Nuevo(bool modoEquipo = true)
    {
        var ciclista = Carga.Ciclista(Leer("ciclistas/base.json"));
        return new Peloton(Carga.Etapa(Leer("etapas/1-llana.json")),
            Enumerable.Range(1, 24).Select(d => (d, d <= 6 ? "A" : "B", ciclista)), 1) { ModoEquipo = modoEquipo };
    }

    private static void Rodar(Peloton p, int segundos, int nivel = 5)
    {
        for (int i = 0; i < segundos * 10; i++) p.Paso(new Controles(54, 17, nivel));
    }

    [Fact]
    public void El_recadero_baja_al_coche_y_reparte()
    {
        var p = Nuevo();
        Rodar(p, 600);
        double antes = p.Jugador.Motor.EnergiaRestante;
        var recadero = p.Equipo[3];
        p.PedirAvituallamiento(recadero, agua: true, geles: true);
        Assert.True(recadero.Viaje == Viaje.AlCoche);
        Rodar(p, 260);
        Assert.True(recadero.Viaje == Viaje.Ninguno);
        Assert.True(recadero.Motor.EnergiaRestante > antes);
    }

    [Fact]
    public void Un_protector_se_queda_cerca_de_tu_corredor()
    {
        var p = Nuevo();
        var protector = p.Equipo[1];
        protector.Orden = OrdenEquipo.Proteger;
        Rodar(p, 200);
        Assert.True(Math.Abs(protector.Estado.DistanciaM - p.Jugador.Estado.DistanciaM) < 8);
    }

    [Fact]
    public void Como_ciclista_no_se_maneja_al_companero()
    {
        var p = Nuevo(modoEquipo: false);
        p.CambiarModo(p.Equipo[1]);
        Assert.False(p.Equipo[1].Manual);
    }

    [Fact]
    public void El_corazon_distingue_si_se_gastan_los_ataques()
    {
        var motor = new Motor(Carga.Etapa(Leer("etapas/1-llana.json")), Carga.Ciclista(Leer("ciclistas/base.json")));
        for (int i = 0; i < 300; i++) motor.Paso(new Controles(54, 17, 3));
        Assert.Equal(-1, motor.Estado.Zona);
        for (int i = 0; i < 100; i++) motor.Paso(new Controles(54, 14, 10));
        Assert.Equal(1, motor.Estado.Zona);
    }
}
