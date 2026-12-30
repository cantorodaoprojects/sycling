using Sycling.Core;

namespace Sycling.Tests;

public class EnergiaTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static Ciclista Base() => Carga.Ciclista(Leer("ciclistas/base.json"));

    private static Motor Tras(int segundos, int nivel, Ayuda? ayuda = null)
    {
        var motor = new Motor(Carga.Etapa(Leer("etapas/1-llana.json")), Base());
        for (int i = 0; i < segundos * 10; i++) motor.Paso(new Controles(54, 14, nivel), ayuda: ayuda);
        return motor;
    }

    [Fact]
    public void Apretar_gasta_mas_energia_de_etapa() =>
        Assert.True(Tras(600, 8).EnergiaRestante < Tras(600, 4).EnergiaRestante);

    [Fact]
    public void Ir_a_rueda_ahorra_energia_de_etapa()
    {
        var solo = Tras(600, 5, new Ayuda(1.0, 250));
        var aRueda = Tras(600, 5, new Ayuda(0.6, 170));
        Assert.True(aRueda.EnergiaRestante > solo.EnergiaRestante);
    }

    [Fact]
    public void Con_poca_energia_hay_menos_potencia_y_menos_ataque()
    {
        var c = Base();
        Assert.Equal(Fisiologia.Ftp(c, 0, 1), Fisiologia.Ftp(c, 0, 0.5), 3);
        Assert.True(Fisiologia.Ftp(c, 0, 0.1) < Fisiologia.Ftp(c, 0, 1) * 0.85);
        Assert.True(Fisiologia.TopeAtaques(c, 0.1) < Fisiologia.ReservaMaxima(c));
    }
}
