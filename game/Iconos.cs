using Godot;

/// <summary>Iconos pequenos para los botones, dibujados en SVG.</summary>
public static class Iconos
{
    private static readonly Dictionary<string, Texture2D> Hechos = new();

    private const string Ciclista =
        "<circle cx='3.5' cy='12' r='2.8'/><circle cx='12.5' cy='12' r='2.8'/>";

    private static string Trazos(string nombre) => nombre switch
    {
        "libre" => "<path d='M2 8h11M9 4l4 4-4 4'/>",
        "tirar" => "<path d='M3 3l5 5-5 5M9 3l5 5-5 5'/>",
        "proteger" => "<path d='M8 1.5l5.5 2v4c0 4-3 6-5.5 7-2.500-1-5.5-3-5.5-7v-4z'/>",
        "agua" => "<path d='M6 1.5h4v2.500l1.5 2v8.500h-7v-8.500l1.5-2zM4.500 9h7'/>",
        "geles" => "<path d='M5 2h6l-1 2.500 1.5 10h-7l1.5-10zM6 8.500h4'/>",
        "modo" => "<circle cx='8' cy='8' r='6'/><circle cx='8' cy='8' r='1.500'/><path d='M8 9.500v4.500M2.500 7l4 .8M13.500 7l-4 .8'/>",
        "sitio" => "<circle cx='13' cy='8' r='2'/><circle cx='8' cy='8' r='1.500'/><circle cx='3' cy='8' r='1'/>",
        "depie" => Ciclista + "<circle cx='10' cy='2.500' r='1.500'/><path d='M9.500 4.500L7 7l2 2-1 3M9.500 4.500L12 7.500'/>",
        "sentado" => Ciclista + "<circle cx='11' cy='3.500' r='1.500'/><path d='M10 5L6 8l3 1.500-1 2.500M10 5.500l2 3'/>",
        _ => Ciclista + "<circle cx='12.500' cy='6' r='1.500'/><path d='M11 6.500L5.500 8l3.500 1.500-1 2.500M10.500 7l2 2.500'/>",
    };

    public static Texture2D De(string nombre)
    {
        if (Hechos.TryGetValue(nombre, out var hecho)) return hecho;
        string svg = "<svg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 16 16' " +
            "fill='none' stroke='#e8e8ee' stroke-width='1.3' stroke-linecap='round' stroke-linejoin='round'>" +
            Trazos(nombre) + "</svg>";
        var imagen = new Image();
        imagen.LoadSvgFromString(svg);
        return Hechos[nombre] = ImageTexture.CreateFromImage(imagen);
    }
}
