using System.Globalization;

namespace Sycling.Core;

public enum TipoMeta { Volante, HC, Primera, Segunda, Tercera, Cuarta }

/// <summary>Una marca de la etapa: meta volante o cima de un puerto.</summary>
public sealed record Meta
{
    public required double Km { get; init; }
    public required TipoMeta Tipo { get; init; }
}

/// <summary>Las marcas de una etapa: las escritas en ella o, si no hay, las del perfil.</summary>
public static class Metas
{
    public static IReadOnlyList<Meta> De(Etapa etapa) =>
        etapa.Tipo != TipoEtapa.EnLinea ? []
        : (etapa.Metas ?? Detectar(etapa).ToArray()).OrderBy(m => m.Km).ToList();

    /// <summary>
    /// Un puerto son tramos seguidos al 3 % o mas; la categoria, segun los metros que
    /// sube. La meta volante va en el primer llano pasada la mitad.
    /// </summary>
    public static IEnumerable<Meta> Detectar(Etapa etapa)
    {
        var tramos = etapa.Tramos();
        double total = tramos[^1].InicioM + tramos[^1].LongitudM;

        double largo = 0, sube = 0;
        for (int i = 0; i < tramos.Count; i++)
        {
            var t = tramos[i];
            if (t.PendientePct >= 3)
            {
                largo += t.LongitudM;
                sube += t.LongitudM * Math.Sin(Math.Atan(t.PendientePct / 100));
                if (i < tramos.Count - 1 && tramos[i + 1].PendientePct >= 3) continue;
                if (largo >= 800 && sube >= 60)
                    yield return new Meta { Km = (t.InicioM + t.LongitudM) / 1000, Tipo = Categoria(sube) };
            }
            (largo, sube) = (0, 0);
        }

        var llano = tramos.FirstOrDefault(t => t.InicioM >= total * 0.45 && Math.Abs(t.PendientePct) < 3
            && t.InicioM + t.LongitudM < total * 0.85);
        yield return new Meta
        {
            Km = (llano is null ? total * 0.55 : llano.InicioM + llano.LongitudM / 2) / 1000,
            Tipo = TipoMeta.Volante,
        };
    }

    private static TipoMeta Categoria(double metros) => metros switch
    {
        >= 700 => TipoMeta.HC,
        >= 450 => TipoMeta.Primera,
        >= 300 => TipoMeta.Segunda,
        >= 150 => TipoMeta.Tercera,
        _ => TipoMeta.Cuarta,
    };

    private static readonly string[] Codigos = ["V", "HC", "1", "2", "3", "4"];

    /// <summary>Para el editor: una marca por linea, "km; V|HC|1|2|3|4".</summary>
    public static string ATexto(IEnumerable<Meta> metas) => string.Join("\n",
        metas.Select(m => string.Create(CultureInfo.InvariantCulture, $"{m.Km:0.##}; {Codigos[(int)m.Tipo]}")));

    /// <summary>Null si no hay nada escrito: entonces se sacan del perfil.</summary>
    public static Meta[]? DeTexto(string texto)
    {
        var lineas = texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lineas.Length == 0) return null;
        return lineas.Select((linea, i) =>
        {
            var campos = linea.Split(';', StringSplitOptions.TrimEntries);
            int tipo = campos.Length == 2 ? Array.IndexOf(Codigos, campos[1].ToUpperInvariant()) : -1;
            if (tipo < 0 || !double.TryParse(campos[0].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var km))
                throw new DatosInvalidosException(Textos.Txt("error.meta", i + 1));
            return new Meta { Km = km, Tipo = (TipoMeta)tipo };
        }).ToArray();
    }
}
