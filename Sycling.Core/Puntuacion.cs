namespace Sycling.Core;

/// <summary>
/// Cuantos puntos se reparten. Todo se puede cambiar en el editor: cada linea es
/// "clave = primero, segundo, tercero...".
/// </summary>
public sealed class Puntuacion
{
    private readonly Dictionary<string, int[]> _tablas;

    public const string PorDefecto = """
        # En carrera: puntos de la montana (por categoria) y de la regularidad
        puerto.HC = 20, 15, 12, 10, 8, 6, 4, 2
        puerto.Primera = 10, 8, 6, 4, 2, 1
        puerto.Segunda = 5, 3, 2, 1
        puerto.Tercera = 2, 1
        puerto.Cuarta = 1
        volante = 20, 17, 15, 13, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1
        meta = 50, 30, 20, 18, 16, 14, 12, 10, 8, 7, 6, 5, 4, 3, 2
        # Puntos UCI al acabar la carrera
        protour.general = 50, 35, 25, 20, 18, 16, 15, 14, 12, 10, 8, 6, 4, 3, 2
        protour.montana = 10, 8, 6, 5, 4, 3, 2, 1
        protour.regularidad = 10, 8, 6, 5, 4, 3, 2, 1
        clasica.general = 20, 15, 12, 10, 8, 6, 5, 4, 3, 2
        semana.general = 20, 15, 12, 10, 8, 6, 5, 4, 3, 2
        semana.montana = 4, 2, 1
        semana.regularidad = 4, 2, 1
        # Porcentaje de esos puntos segun el nivel 1, 2 y 3
        factor.nivel = 100, 75, 50
        """;

    public Puntuacion(string? personalizada = null)
    {
        _tablas = Leer(PorDefecto);
        foreach (var (clave, valores) in Leer(personalizada ?? "")) _tablas[clave] = valores;
    }

    private static Dictionary<string, int[]> Leer(string texto)
    {
        var tablas = new Dictionary<string, int[]>();
        foreach (var linea in texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (linea.StartsWith('#')) continue;
            var partes = linea.Split('=', StringSplitOptions.TrimEntries);
            var cifras = partes.Length == 2 ? partes[1].Split(',', StringSplitOptions.TrimEntries) : [];
            if (cifras.Length == 0 || !cifras.All(c => int.TryParse(c, out var n) && n >= 0))
                throw new DatosInvalidosException(Textos.Txt("error.puntos", linea));
            tablas[partes[0]] = cifras.Select(int.Parse).ToArray();
        }
        return tablas;
    }

    /// <summary>Puntos para el puesto (0 = primero) en esa tabla; 0 si no llega.</summary>
    public int Puntos(string tabla, int puesto) =>
        _tablas.TryGetValue(tabla, out var t) && puesto < t.Length ? t[puesto] : 0;

    /// <summary>ProTour (nivel 1 de varios dias), clasica (un dia) o semana (niveles 2 y 3).</summary>
    public int Uci(int nivel, int etapas, string clasificacion, int puesto)
    {
        string tipo = etapas == 1 ? "clasica" : nivel == 1 ? "protour" : "semana";
        // En una clasica solo puntua la general.
        return Puntos($"{tipo}.{clasificacion}", puesto) * Puntos("factor.nivel", nivel - 1) / 100;
    }
}
