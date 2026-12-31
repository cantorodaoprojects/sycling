using static Sycling.Core.Textos;
namespace Sycling.Core;

public sealed record ResultadoTramo(Tramo Tramo, double TiempoS)
{
    public double VelocidadKmh => Tramo.LongitudM / TiempoS * 3.6;
}

/// <summary>Recorre una etapa entera con potencia constante.</summary>
public static class Recorrido
{
    public static IReadOnlyList<ResultadoTramo> Simular(
        Etapa etapa, double masaKg, double potenciaW,
        Postura postura = Postura.Sentado, Rebufo rebufo = Rebufo.Ninguno)
    {
        var resultados = new List<ResultadoTramo>();
        double v = 0, distancia = 0, tiempo = 0;

        foreach (var t in etapa.Tramos())
        {
            double entrada = tiempo;
            double fin = t.InicioM + t.LongitudM;
            double subida = Math.Sin(Math.Atan(t.PendientePct / 100));
            var condiciones = new Condiciones(masaKg, t.PendientePct, t.Carretera,
                postura, rebufo, etapa.Viento.DeCara(t.Rumbo));

            while (distancia < fin)
            {
                double altitud = t.AltitudInicio + (distancia - t.InicioM) * subida;
                v = Fisica.Avanzar(v, potenciaW, condiciones with { AltitudM = altitud });
                distancia += v * Fisica.PasoS;
                tiempo += Fisica.PasoS;
                if (tiempo > 86400)
                    throw new DatosInvalidosException(Txt("error.potencia"));
            }
            resultados.Add(new ResultadoTramo(t, tiempo - entrada));
        }
        return resultados;
    }
}
