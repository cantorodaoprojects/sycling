using Sycling.Core;

namespace Sycling.Tests;

public class MotorTests
{
    private static Motor Nuevo() => new(
        Carga.Etapa(Leer("etapas/prueba.json")), Carga.Ciclista(Leer("ciclistas/base.json")));

    // Llano y sin viento, para que las marchas se comporten siempre igual.
    private static Motor EnLlano() => new(
        new Etapa
        {
            Nombre = "Llano",
            Viento = new Viento { Velocidad = 0, Direccion = 0 },
            Puntos =
            [
                new Punto { X = 0, Y = 0, Altitud = 0, Carretera = TipoCarretera.Nacional },
                new Punto { X = 20000, Y = 0, Altitud = 0, Carretera = TipoCarretera.Nacional },
            ],
        },
        Carga.Ciclista(Leer("ciclistas/base.json")));

    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static void Rodar(Motor m, Controles k, int segundos)
    {
        for (int i = 0; i < segundos * 10; i++) m.Paso(k);
    }

    [Fact]
    public void El_sprint_gasta_la_reserva_y_luego_se_recupera()
    {
        var m = EnLlano();
        Rodar(m, new Controles(54, 17, 5), 60);
        double antes = m.Estado.ReservaJ;
        Rodar(m, new Controles(54, 13, 10, Postura.DePie), 30);
        double despues = m.Estado.ReservaJ;
        Rodar(m, new Controles(54, 17, 3), 180);
        Assert.True(despues < antes / 2);
        Assert.True(m.Estado.ReservaJ > despues);
    }

    [Fact]
    public void El_pulso_sube_con_retraso_y_no_pasa_de_190()
    {
        var m = EnLlano();
        Rodar(m, new Controles(54, 17, 8), 5);
        Assert.InRange(m.Estado.Pulsaciones, 120, 140);
        Rodar(m, new Controles(54, 17, 8), 120);
        Assert.InRange(m.Estado.Pulsaciones, 170, 190);
    }

    [Fact]
    public void Un_desarrollo_demasiado_duro_resta_potencia()
    {
        var bien = EnLlano();
        var mal = EnLlano();
        Rodar(bien, new Controles(54, 17, 5), 60);
        Rodar(mal, new Controles(54, 10, 5), 60);
        Assert.True(mal.Estado.PotenciaW < bien.Estado.PotenciaW);
    }

    [Fact]
    public void Se_puede_terminar_la_etapa()
    {
        var m = Nuevo();
        for (int i = 0; i < 100_000 && !m.Terminada; i++)
            m.Paso(new Controles(38, m.TramoActual.PendientePct > 3 ? 24 : 14, 6));
        Assert.True(m.Terminada);
    }

    [Fact]
    public void Rechaza_un_pinon_que_no_existe() =>
        Assert.Throws<DatosInvalidosException>(() => Nuevo().Paso(new Controles(54, 16, 5)));
}
