using System.Text.Json;
using System.Text.Json.Serialization;
using static Sycling.Core.Textos;

namespace Sycling.Core;

public sealed class DatosInvalidosException(string mensaje) : Exception(mensaje);

public static class Carga
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter<Postura>(), new JsonStringEnumConverter<Rebufo>(), new JsonStringEnumConverter<TipoEtapa>(), new JsonStringEnumConverter<TipoMeta>() },
    };

    public static Etapa Etapa(string json)
    {
        var e = Leer<Etapa>(json);
        Exigir(Enum.IsDefined(e.Tipo), Txt("error.tipoEtapa"));
        Exigir(e.Temperatura is >= -10 and <= 50, Txt("error.temperatura"));
        Exigir(e.Mes is >= 1 and <= 12, Txt("error.mes"));
        Exigir(e.Puntos.Length >= 2, Txt("error.dosPuntos"));
        Exigir(e.Viento.Velocidad is >= 0 and <= 150, Txt("error.viento"));
        Exigir(e.Viento.Direccion is >= 0 and < 360, Txt("error.dirViento"));
        double total = e.Tramos().Sum(t => t.LongitudM) / 1000;
        foreach (var m in e.Metas ?? [])
            Exigir(m is not null && Enum.IsDefined(m.Tipo) && m.Km > 0 && m.Km <= total + 0.05, Txt("error.metaKm"));
        for (int i = 0; i < e.Puntos.Length; i++)
        {
            var p = e.Puntos[i];
            Exigir(p is not null, Txt("error.puntoVacio", i + 1));
            Exigir(Enum.IsDefined(p!.Carretera), Txt("error.carretera", i + 1));
            Exigir(p.Altitud is >= -500 and <= 6000, Txt("error.altitud", i + 1));
            if (i == 0) continue;
            var a = e.Puntos[i - 1];
            Exigir(a.X != p.X || a.Y != p.Y, Txt("error.repetido", i + 1));
        }
        foreach (var (t, i) in e.Tramos().Select((t, i) => (t, i)))
            Exigir(Math.Abs(t.PendientePct) <= 25, Txt("error.pendiente", i + 1, t.PendientePct));
        return e;
    }

    public static Plan Plan(string json)
    {
        var plan = Leer<Plan>(json);
        Exigir(plan.Ordenes.Length > 0 && plan.Ordenes.All(o => o is not null), Txt("error.planVacio"));
        Exigir(plan.Ordenes[0].DesdeKm == 0, Txt("error.planInicio"));
        for (int i = 0; i < plan.Ordenes.Length; i++)
        {
            var o = plan.Ordenes[i];
            Exigir(o.Intensidad is >= 1 and <= 10, Txt("error.ordenIntensidad", i + 1));
            Exigir(Enum.IsDefined(o.Postura) && Enum.IsDefined(o.Rebufo), Txt("error.ordenPostura", i + 1));
            Exigir(i == 0 || o.DesdeKm > plan.Ordenes[i - 1].DesdeKm, Txt("error.ordenKm", i + 1));
        }
        return plan;
    }

    public static Ciclista Ciclista(string json)
    {
        var c = Leer<Ciclista>(json);
        var a = c.Atributos;
        int[] valores = [a.Escalador, a.Rodador, a.Sprint, a.Energia, a.Resistencia, a.Habilidad, a.Recuperacion];
        Exigir(valores.All(v => v is >= 0 and <= 100), Txt("error.atributos"));
        Exigir(c.Edad is >= 17 and <= 45, Txt("error.edad"));
        Exigir(c.Potencial is >= 1 and <= 10, Txt("error.potencial"));
        Exigir(c.AlturaCm is >= 150 and <= 210, Txt("error.altura"));
        Exigir(c.Piel is >= 1 and <= 4 && c.Pelo is >= 1 and <= 3 && Enum.IsDefined(c.Vello), Txt("error.aspecto"));
        Exigir(c.Forma is >= 0 and <= 100, Txt("error.forma"));
        Exigir(c.TemperaturaIdeal is >= -10 and <= 50, Txt("error.tempIdeal"));
        Exigir(c.PesoKg is >= 40 and <= 120, Txt("error.peso"));
        Exigir(c.Bicicleta.PesoKg is >= 5 and <= 20, Txt("error.pesoBici"));
        Exigir(c.Bicicleta.Platos.Length > 0 && c.Bicicleta.Platos.All(d => d > 0), Txt("error.platos"));
        Exigir(c.Bicicleta.Pinones.Length > 0 && c.Bicicleta.Pinones.All(d => d > 0), Txt("error.pinones"));
        Exigir(c.Bicicleta.CircunferenciaRuedaM > 0, Txt("error.rueda"));
        return c;
    }

    private static T Leer<T>(string json) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Opciones)
                ?? throw new DatosInvalidosException(Txt("error.ficheroVacio"));
        }
        catch (JsonException ex) { throw new DatosInvalidosException(Textos.Txt("error.json", ex.Message)); }
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new DatosInvalidosException(mensaje);
    }
}
