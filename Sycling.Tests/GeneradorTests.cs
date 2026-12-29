using Sycling.Datos;

namespace Sycling.Tests;

public class GeneradorTests
{
    private static Sycling.Core.Ciclista[] Todos(int semilla) =>
        Generador.Liga(semilla).Equipos.SelectMany(e => e.Corredores).ToArray();

    [Fact]
    public void La_misma_semilla_da_la_misma_base() =>
        Assert.True(Todos(7).Select(c => c.Nombre).SequenceEqual(Todos(7).Select(c => c.Nombre)));

    [Fact]
    public void No_hay_nombres_repetidos() =>
        Assert.Equal(530, Todos(1).Select(c => c.Nombre).Distinct().Count());

    [Fact]
    public void Las_grandes_naciones_tienen_mas_corredores()
    {
        var todos = Todos(1);
        int De(string pais) => todos.Count(c => c.Nacionalidad == pais);
        Assert.True(De("BEL") > 2 * De("POL"));
        Assert.True(De("ESP") > 2 * De("POR"));
    }

    [Fact]
    public void Los_jovenes_tienen_mas_potencial()
    {
        var todos = Todos(1);
        double jovenes = todos.Where(c => c.Edad <= 22).Average(c => c.Potencial);
        Assert.True(jovenes > todos.Where(c => c.Edad >= 30).Average(c => c.Potencial) + 2);
    }

    [Fact]
    public void Se_convocan_8_equipos_de_6_de_tu_categoria()
    {
        int dorsal = 1;
        var todos = Generador.Liga().Equipos.SelectMany(e => e.Corredores.Select(c =>
            new Corredor(dorsal++, e.Nombre, c, e.Color, e.Categoria))).ToList();
        var lista = Convocatoria.Elegir(todos, 400, 3);
        Assert.Equal(48, lista.Count);
        Assert.True(lista.Any(c => c.Dorsal == 400));
        Assert.True(lista.All(c => c.Categoria == todos[399].Categoria));
    }
}
