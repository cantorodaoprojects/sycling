using System.Globalization;
using System.Text;
using Sycling.Core;

/// <summary>Ejecuta un plan y deja en salida/ el CSV y las graficas.</summary>
static class Informe
{
    public static void Generar(string rutaPlan)
    {
        var etapa = Carga.Etapa(File.ReadAllText("data/etapas/prueba.json"));
        var ciclista = Carga.Ciclista(File.ReadAllText("data/ciclistas/base.json"));
        var plan = Carga.Plan(File.ReadAllText(rutaPlan));
        var m = Simulador.Ejecutar(etapa, ciclista, plan);

        Directory.CreateDirectory("salida");
        string nombre = Path.Combine("salida", Path.GetFileNameWithoutExtension(rutaPlan));
        File.WriteAllText(nombre + ".csv", Simulador.Csv(m, CultureInfo.CurrentCulture), Encoding.UTF8);
        File.WriteAllText(nombre + ".html", Html(etapa.Nombre, m), Encoding.UTF8);

        Console.WriteLine("Tramo  Pendiente    Tiempo  Media km/h  Vatios  Pulso  Reserva final kJ");
        double inicio = 0, tiempo = 0;
        int i = 1;
        foreach (var t in etapa.Tramos())
        {
            double fin = inicio + t.LongitudM / 1000;
            var parte = m.Where(x => x.Km > inicio && (x.Km <= fin || i == etapa.Puntos.Length - 1)).ToList();
            double duracion = parte[^1].TiempoS - tiempo;
            Console.WriteLine($"{i,5} {t.PendientePct,9:F1}%  {TimeSpan.FromSeconds(duracion),8:mm\\:ss} {t.LongitudM / duracion * 3.6,11:F1} {parte.Average(x => x.Vatios),7:F0} {parte.Average(x => x.Pulso),6:F0} {parte[^1].ReservaKj,17:F1}");
            (inicio, tiempo, i) = (fin, parte[^1].TiempoS, i + 1);
        }
        Console.WriteLine($"Total: {m[^1].Km:F2} km en {TimeSpan.FromSeconds(m[^1].TiempoS):hh\\:mm\\:ss}, media {m[^1].Km / m[^1].TiempoS * 3600:F1} km/h");
        Console.WriteLine($"Generados {nombre}.csv y {nombre}.html");
    }

    private static string Html(string titulo, IReadOnlyList<Muestra> m)
    {
        var sb = new StringBuilder($"<!doctype html><meta charset=\"utf-8\"><title>SYCLING</title><body style=\"font-family:sans-serif;max-width:1000px;margin:auto\"><h2>{titulo}</h2>");
        Grafica(sb, "Altitud (m)", m, x => x.AltitudM);
        Grafica(sb, "Velocidad (km/h)", m, x => x.Kmh);
        Grafica(sb, "Vatios", m, x => x.Vatios);
        Grafica(sb, "Cadencia (rpm)", m, x => x.Cadencia);
        Grafica(sb, "Pulsaciones", m, x => x.Pulso);
        Grafica(sb, "Reserva (kJ)", m, x => x.ReservaKj);
        return sb.ToString();
    }

    private static void Grafica(StringBuilder sb, string titulo, IReadOnlyList<Muestra> m, Func<Muestra, double> valor)
    {
        double min = m.Min(valor), max = m.Max(valor), km = m[^1].Km;
        double rango = max > min ? max - min : 1;
        string puntos = string.Join(" ", m.Select(x => string.Create(CultureInfo.InvariantCulture,
            $"{x.Km / km * 1000:F1},{150 - (valor(x) - min) / rango * 140:F1}")));
        sb.Append($"<h4>{titulo}: de {min:F0} a {max:F0}</h4><svg viewBox=\"0 0 1000 160\" width=\"100%\" style=\"border:1px solid #ccc\"><polyline fill=\"none\" stroke=\"#1565c0\" stroke-width=\"1.5\" points=\"{puntos}\"/></svg>");
    }
}
