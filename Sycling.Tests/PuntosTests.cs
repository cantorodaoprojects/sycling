using Sycling.Core;
using Sycling.Datos;

namespace Sycling.Tests;

public class PuntosTests
{
    private static Etapa Leer(string etapa) => Carga.Etapa(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", $"etapas/{etapa}.json")));

    [Fact]
    public void Las_cimas_y_la_volante_salen_del_perfil()
    {
        var metas = Metas.De(Leer("3-montana"));
        Assert.Single(metas, m => m.Tipo == TipoMeta.Volante);
        Assert.True(metas.Count(m => m.Tipo != TipoMeta.Volante) >= 2);
        Assert.Empty(Metas.De(Leer("6-crono-individual")));
    }

    [Fact]
    public void Las_metas_se_pueden_escribir()
    {
        var metas = Metas.DeTexto("5; V\n12,5; hc")!;
        Assert.Equal((int)TipoMeta.HC, (int)metas[1].Tipo);
        Assert.Equal("5; V\n12.5; HC", Metas.ATexto(metas));
        Assert.Null(Metas.DeTexto("  "));
        Assert.Throws<DatosInvalidosException>(() => Metas.DeTexto("5; X"));
    }

    [Fact]
    public void Se_reparten_puntos_y_puntos_UCI()
    {
        var carrera = new Carrera();
        carrera.Registrar(0, [new(1, "A", "Uno", 100, 0), new(2, "B", "Dos", 200, 0)]);
        Meta[] metas = [new() { Km = 5, Tipo = TipoMeta.Primera }, new() { Km = 8, Tipo = TipoMeta.Volante }];
        carrera.Puntuar(0, metas, [[2, 1], [2, 1]], true, new Puntuacion());

        Assert.Equal(2, carrera.Montana(0)[0].Dorsal);
        Assert.Equal(10, carrera.Montana(0)[0].Puntos);
        Assert.Equal(67, carrera.Regularidad(0)[0].Puntos);   // 17 en la volante y 50 en meta
        Assert.Equal(20, carrera.Uci(1, 1, new Puntuacion())[0].Puntos);
        Assert.Equal(10, carrera.Uci(3, 1, new Puntuacion())[0].Puntos);
    }

    [Fact]
    public void La_tabla_se_puede_cambiar() =>
        Assert.Equal(99, new Puntuacion("clasica.general = 99").Uci(1, 1, "general", 0));

    [Fact]
    public void El_ranking_suma_carreras_y_repetir_una_no_duplica()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"sycling-{Guid.NewGuid():N}.db");
        using (var bd = new BaseDatos(ruta))
        {
            bd.GuardarUci("X", [new("Uno", "A", 20)]);
            bd.GuardarUci("X", [new("Uno", "A", 15)]);
            bd.GuardarUci("Y", [new("Uno", "A", 5)]);
            Assert.Equal(20, bd.RankingUci()[0].Puntos);
            Assert.Throws<DatosInvalidosException>(() => bd.GuardarTablaPuntos("mal escrito"));
        }
        File.Delete(ruta);
    }
}
