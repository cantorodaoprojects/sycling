using Sycling.Core;

namespace Sycling.Tests;

public class FisicaTests
{
    private static readonly Condiciones Llano = new(78, 0, TipoCarretera.Nacional);

    /// <summary>km/h alcanzados tras 5 minutos a potencia constante.</summary>
    private static double Velocidad(double vatios, Condiciones c)
    {
        double v = 0;
        for (int i = 0; i < 3000; i++) v = Fisica.Avanzar(v, vatios, c);
        return v * 3.6;
    }

    [Fact]
    public void En_llano_con_250W_va_a_unos_37() =>
        Assert.InRange(Velocidad(250, Llano), 36, 38);

    [Fact]
    public void Al_8_por_ciento_con_250W_va_a_unos_13() =>
        Assert.InRange(Velocidad(250, Llano with { PendientePct = 8 }), 12.5, 13.8);

    [Fact]
    public void El_viento_de_cara_frena_y_el_de_cola_ayuda()
    {
        double sin = Velocidad(250, Llano);
        Assert.True(Velocidad(250, Llano with { VientoCaraMs = 5 }) < sin);
        Assert.True(Velocidad(250, Llano with { VientoCaraMs = -5 }) > sin);
    }

    [Fact]
    public void Acoplado_corre_mas_que_sentado_y_sentado_mas_que_de_pie()
    {
        double sentado = Velocidad(250, Llano);
        Assert.True(Velocidad(250, Llano with { Postura = Postura.Acoplado }) > sentado);
        Assert.True(Velocidad(250, Llano with { Postura = Postura.DePie }) < sentado);
    }

    [Fact]
    public void A_rueda_se_corre_mas() =>
        Assert.True(Velocidad(250, Llano with { Rebufo = Rebufo.Rueda }) > Velocidad(250, Llano));

    [Fact]
    public void Sin_pedalear_en_subida_no_va_hacia_atras() =>
        Assert.Equal(0.0, Velocidad(0, Llano with { PendientePct = 8 }), 3);
}
