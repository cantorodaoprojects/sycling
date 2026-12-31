using System.Globalization;
using System.Text.Json;

namespace Sycling.Core;

/// <summary>
/// Los textos que ve el jugador, en cada idioma (carpeta Idiomas). Para anadir un
/// idioma: copiar es.json, traducirlo y sumarlo a Disponibles.
/// </summary>
public static class Textos
{
    public static readonly (string Codigo, string Nombre, string Cultura)[] Disponibles =
        [("es", "Español", "es-ES"), ("en", "English", "en-GB"), ("fr", "Français", "fr-FR")];

    private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Cargados = new();
    private static string _idioma = "es";

    public static string Idioma
    {
        get => _idioma;
        set => _idioma = Disponibles.Any(i => i.Codigo == value) ? value : "es";
    }

    public static IReadOnlyDictionary<string, string> De(string idioma)
    {
        lock (Cargados)
        {
            if (!Cargados.TryGetValue(idioma, out var textos))
            {
                using var flujo = typeof(Textos).Assembly.GetManifestResourceStream($"idioma.{idioma}.json")!;
                Cargados[idioma] = textos = JsonSerializer.Deserialize<Dictionary<string, string>>(flujo)!;
            }
            return textos;
        }
    }

    /// <summary>El texto de esa clave, con los valores puestos en sus huecos {0}, {1}...</summary>
    public static string Txt(string clave, params object[] valores)
    {
        if (!De(Idioma).TryGetValue(clave, out var texto) && !De("es").TryGetValue(clave, out texto))
            return clave;
        return valores.Length == 0 ? texto
            : string.Format(CultureInfo.GetCultureInfo(Disponibles.First(i => i.Codigo == Idioma).Cultura), texto, valores);
    }

    /// <summary>El nombre de un valor de una lista cerrada: papel, maillot, categoria...</summary>
    public static string Nombre(Enum valor) =>
        Txt($"{valor.GetType().Name}.{valor}".ToLowerInvariant());
}
