using Sycling.Core;

namespace Sycling.Tests;

public class AjustesTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    [Fact]
    public void El_gasto_crece_de_forma_gradual_del_8_al_10()
    {
        double Gasto(int nivel)
        {
            var etapa = Carga.Etapa(Leer("etapas/1-llana.json"));
            var motor = new Motor(etapa, Carga.Ciclista(Leer("ciclistas/base.json")));
            for (int i = 0; i < 200; i++) motor.Paso(new Controles(54, 17, 5));
            double antes = motor.Estado.ReservaJ;
            for (int i = 0; i < 200; i++) motor.Paso(new Controles(54, 15, nivel));
            return antes - motor.Estado.ReservaJ;
        }

        Assert.True(Gasto(8) > 0);
        Assert.True(Gasto(9) > 2 * Gasto(8));
        Assert.True(Gasto(10) > Gasto(9));
        Assert.True(Gasto(10) < 4 * Gasto(9));
    }

    [Fact]
    public void La_motivacion_ayuda_o_lastra_pero_poco()
    {
        var etapa = Carga.Etapa(Leer("etapas/1-llana.json"));
        var ciclista = Carga.Ciclista(Leer("ciclistas/base.json"));
        var bien = ciclista with { Forma = 100, TemperaturaIdeal = etapa.Temperatura };
        var mal = ciclista with { Forma = 0, TemperaturaIdeal = etapa.Temperatura + 25 };
        Assert.InRange(Motivacion.Factor(bien, etapa), 1.02, 1.05);
        Assert.InRange(Motivacion.Factor(mal, etapa), 0.94, 0.98);
    }
}
