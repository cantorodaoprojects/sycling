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

    [Theory]
    [InlineData(1, 180, 20)]
    [InlineData(2, 112, 16)]
    [InlineData(3, 72, 12)]
    public void Cada_nivel_tiene_su_peloton(int nivel, int corredores, int equipos)
    {
        int dorsal = 1;
        var todos = Generador.Liga().Equipos.SelectMany(e => e.Corredores.Select(c =>
            new Corredor(dorsal++, e.Nombre, c, e.Color, e.Categoria))).ToList();
        var mios = Convocatoria.Sugerida(todos.Where(c => c.Equipo == todos[0].Equipo).ToList(),
            Convocatoria.Reglas(nivel).PorEquipo).Select(c => c.Dorsal).ToList();

        var salida = Convocatoria.Carrera(todos, mios, nivel, 3);

        Assert.Equal(corredores, salida.Count);
        Assert.Equal(equipos, salida.Select(c => c.Equipo).Distinct().Count());
        Assert.True(mios.All(d => salida.Any(c => c.Dorsal == d)));
    }
}
