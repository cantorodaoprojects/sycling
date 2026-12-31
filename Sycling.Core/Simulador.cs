using System.Globalization;
using System.Text;
using static Sycling.Core.Textos;

namespace Sycling.Core;

/// <summary>Orden valida a partir de un kilometro. Sin Plato y Pinon, cambia solo.</summary>
public sealed record Orden
{
    public required double DesdeKm { get; init; }
    public required int Intensidad { get; init; }
    public Postura Postura { get; init; } = Postura.Sentado;
    public Rebufo Rebufo { get; init; } = Rebufo.Ninguno;
    public int? Plato { get; init; }
    public int? Pinon { get; init; }
}

public sealed record Plan
{
    public required Orden[] Ordenes { get; init; }
}

/// <summary>Foto del ciclista una vez por segundo.</summary>
public sealed record Muestra(
    double TiempoS, double Km, double AltitudM, double PendientePct, double Kmh,
    double Cadencia, int Plato, int Pinon, int Intensidad, Postura Postura,
    double Vatios, double Pulso, double ReservaKj);

public static class Simulador
{
    public static IReadOnlyList<Muestra> Ejecutar(Etapa etapa, Ciclista ciclista, Plan plan)
    {
        var motor = new Motor(etapa, ciclista);
        var muestras = new List<Muestra>();
        Controles controles = null!;

        for (int paso = 0; !motor.Terminada; paso++)
        {
            if (paso > 864_000)
                throw new DatosInvalidosException(Txt("error.plan24h"));

            bool segundo = paso % 10 == 0;
            if (segundo)   // las ordenes y las marchas se revisan una vez por segundo
            {
                var orden = plan.Ordenes.Last(o => o.DesdeKm * 1000 <= motor.Estado.DistanciaM);
                controles = Aplicar(orden, ciclista.Bicicleta, motor.Estado.VelocidadMs);
            }
            motor.Paso(controles);

            if (!segundo && !motor.Terminada) continue;
            var e = motor.Estado;
            var t = motor.TramoActual;
            double altitud = t.AltitudInicio
                + (e.DistanciaM - t.InicioM) * Math.Sin(Math.Atan(t.PendientePct / 100));
            muestras.Add(new Muestra(e.TiempoS, e.DistanciaM / 1000, altitud, t.PendientePct,
                e.VelocidadMs * 3.6, e.CadenciaRpm, controles.Plato, controles.Pinon,
                controles.Intensidad, controles.Postura, e.PotenciaW, e.Pulsaciones, e.ReservaJ / 1000));
        }
        return muestras;
    }

    private static Controles Aplicar(Orden o, Bicicleta bici, double v)
    {
        double objetivo = o.Intensidad == 10 ? 105 : o.Postura == Postura.DePie ? 75 : 90;
        var (plato, pinon) = (
            from p in bici.Platos
            from c in bici.Pinones
            where (o.Plato is null || p == o.Plato) && (o.Pinon is null || c == o.Pinon)
            // En automatico evita cruzar la cadena.
            where o.Plato is not null || o.Pinon is not null
                || (p == bici.Platos.Max() ? c <= 21 : c >= 13)
            orderby Math.Abs(v / bici.Desarrollo(p, c) * 60 - objetivo), bici.Desarrollo(p, c)
            select (p, c)).FirstOrDefault();
        // Si el plan pide una marcha que no existe, el motor lo rechaza.
        return new Controles(o.Plato ?? plato, o.Pinon ?? pinon, o.Intensidad, o.Postura, o.Rebufo);
    }

    /// <summary>CSV con el separador y los decimales del idioma indicado.</summary>
    public static string Csv(IEnumerable<Muestra> muestras, CultureInfo cultura)
    {
        string s = cultura.TextInfo.ListSeparator;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(s, "tiempo_s", "km", "altitud_m", "pendiente_pct", "kmh", "cadencia",
            "plato", "pinon", "intensidad", "postura", "vatios", "pulso", "reserva_kj"));
        foreach (var m in muestras)
            sb.AppendLine(string.Join(s,
                new object[] { Math.Round(m.TiempoS), Math.Round(m.Km, 3), Math.Round(m.AltitudM, 1),
                    Math.Round(m.PendientePct, 1), Math.Round(m.Kmh, 1), Math.Round(m.Cadencia), m.Plato,
                    m.Pinon, m.Intensidad, m.Postura, Math.Round(m.Vatios), Math.Round(m.Pulso),
                    Math.Round(m.ReservaKj, 1) }.Select(v => Convert.ToString(v, cultura))));
        return sb.ToString();
    }
}
