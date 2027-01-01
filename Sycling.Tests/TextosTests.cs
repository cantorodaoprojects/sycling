using System.Text.RegularExpressions;
using Sycling.Core;

namespace Sycling.Tests;

public class TextosTests
{
    private static string Huecos(string texto) =>
        string.Join(" ", Regex.Matches(texto, @"\{[^}]*\}").Select(m => m.Value).Order());

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Cada_idioma_tiene_las_mismas_claves_y_huecos(string idioma)
    {
        var es = Textos.De("es");
        var otro = Textos.De(idioma);
        Assert.Equal(string.Join(",", es.Keys.Order()), string.Join(",", otro.Keys.Order()));
        foreach (var clave in es.Keys)
        {
            Assert.Equal(Huecos(es[clave]), Huecos(otro[clave]));
            Assert.True(otro[clave].Length > 0);
        }
    }

    [Fact]
    public void Las_listas_cerradas_tienen_nombre()
    {
        Enum[] valores =
        [
            .. Enum.GetValues<Papel>().Cast<Enum>(), .. Enum.GetValues<Colocacion>().Cast<Enum>(),
            .. Enum.GetValues<VelloFacial>().Cast<Enum>(), .. Enum.GetValues<TipoMeta>().Cast<Enum>(),
            .. Enum.GetValues<Sycling.Datos.Maillot>().Cast<Enum>(),
            .. Enum.GetValues<Sycling.Datos.CategoriaEquipo>().Cast<Enum>(),
        ];
        foreach (var valor in valores)
            Assert.True(Textos.De("es").ContainsKey($"{valor.GetType().Name}.{valor}".ToLowerInvariant()));
    }
}
