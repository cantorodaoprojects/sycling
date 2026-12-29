using System.Globalization;

namespace Sycling.Core;

/// <summary>
/// Una etapa escrita como lista de segmentos: "km; pendiente %; rumbo; carretera".
/// Es mas comodo de editar que las coordenadas de cada punto.
/// </summary>
public static class Segmentos
{
    private static readonly CultureInfo Punto = CultureInfo.InvariantCulture;

    public static string DeEtapa(Etapa etapa) => string.Join("\n", etapa.Tramos().Select((t, i) =>
    {
        var (a, b) = (etapa.Puntos[i], etapa.Puntos[i + 1]);
        double km = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)) / 1000;
        return string.Create(Punto, $"{km:0.###}; {t.PendientePct:0.##}; {t.Rumbo % 360:0}; {(int)t.Carretera}");
    }));

    /// <summary>Convierte el texto en puntos. Admite decimales con punto o con coma.</summary>
    public static Punto[] APuntos(string texto, double altitudSalida)
    {
        var puntos = new List<Punto>();
        double x = 0, y = 0, z = altitudSalida;
        var carretera = TipoCarretera.Nacional;
        var lineas = texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        for (int i = 0; i < lineas.Length; i++)
        {
            var campos = lineas[i].Split(';', StringSplitOptions.TrimEntries);
            double Numero(int n) =>
                double.TryParse(campos[n].Replace(',', '.'), NumberStyles.Float, Punto, out var v) && double.IsFinite(v)
                    ? v : throw new DatosInvalidosException($"Linea {i + 1}: \"{campos[n]}\" no es un numero.");

            if (campos.Length != 4)
                throw new DatosInvalidosException($"Linea {i + 1}: se esperan km; pendiente; rumbo; carretera.");
            double km = Numero(0), pendiente = Numero(1), rumbo = Numero(2) * Math.PI / 180;
            if (km is <= 0 or > 300) throw new DatosInvalidosException($"Linea {i + 1}: km de 0 a 300.");
            carretera = (TipoCarretera)(int)Numero(3);

            puntos.Add(new Punto { X = Math.Round(x, 1), Y = Math.Round(y, 1), Altitud = Math.Round(z, 1), Carretera = carretera });
            x += km * 1000 * Math.Sin(rumbo);
            y += km * 1000 * Math.Cos(rumbo);
            z += km * 10 * pendiente;
        }
        if (puntos.Count == 0) throw new DatosInvalidosException("Escribe al menos un segmento.");
        puntos.Add(new Punto { X = Math.Round(x, 1), Y = Math.Round(y, 1), Altitud = Math.Round(z, 1), Carretera = carretera });
        return puntos.ToArray();
    }
}
