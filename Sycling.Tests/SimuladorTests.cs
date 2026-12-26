using System.Globalization;
using Sycling.Core;

namespace Sycling.Tests;

public class SimuladorTests
{
    private static string Leer(string ruta) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", ruta));

    private static IReadOnlyList<Muestra> Simular() => Simulador.Ejecutar(
        Carga.Etapa(Leer("etapas/prueba.json")),
        Carga.Ciclista(Leer("ciclistas/base.json")),
        Carga.Plan(Leer("planes/base.json")));

    [Fact]
    public void El_plan_base_termina_la_etapa() =>
        Assert.InRange(Simular()[^1].Km, 22.8, 23.0);

    [Fact]
    public void El_csv_tiene_cabecera_y_una_fila_por_muestra()
    {
        var m = Simular();
        var lineas = Simulador.Csv(m, CultureInfo.InvariantCulture).Trim().Split('\n');
        Assert.Equal(m.Count + 1, lineas.Length);
    }

    [Fact]
    public void Rechaza_un_plan_que_no_empieza_en_el_km_0() =>
        Assert.Throws<DatosInvalidosException>(() =>
            Carga.Plan("{ \"ordenes\": [ { \"desdeKm\": 1, \"intensidad\": 5 } ] }"));
}
