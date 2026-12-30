using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sycling.Core;

public sealed class DatosInvalidosException(string mensaje) : Exception(mensaje);

public static class Carga
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter<Postura>(), new JsonStringEnumConverter<Rebufo>(), new JsonStringEnumConverter<TipoEtapa>() },
    };

    public static Etapa Etapa(string json)
    {
        var e = Leer<Etapa>(json);
        Exigir(Enum.IsDefined(e.Tipo), "Tipo de etapa no valido.");
        Exigir(e.Temperatura is >= -10 and <= 50, "Temperatura: de -10 a 50 grados.");
        Exigir(e.Mes is >= 1 and <= 12, "El mes va de 1 a 12.");
        Exigir(e.Puntos.Length >= 2, "La etapa necesita al menos dos puntos.");
        Exigir(e.Viento.Velocidad is >= 0 and <= 150, "Velocidad del viento: de 0 a 150 km/h.");
        Exigir(e.Viento.Direccion is >= 0 and < 360, "Direccion del viento: de 0 a 359 grados.");
        for (int i = 0; i < e.Puntos.Length; i++)
        {
            var p = e.Puntos[i];
            Exigir(p is not null, $"Punto {i + 1}: esta vacio.");
            Exigir(Enum.IsDefined(p!.Carretera), $"Punto {i + 1}: carretera debe ser 1, 2 o 3.");
            Exigir(p.Altitud is >= -500 and <= 6000, $"Punto {i + 1}: altitud fuera de rango.");
            if (i == 0) continue;
            var a = e.Puntos[i - 1];
            Exigir(a.X != p.X || a.Y != p.Y, $"Punto {i + 1}: repite la posicion del anterior.");
        }
        foreach (var (t, i) in e.Tramos().Select((t, i) => (t, i)))
            Exigir(Math.Abs(t.PendientePct) <= 25, $"Tramo {i + 1}: pendiente de {t.PendientePct:F1} %, maximo 25 %.");
        return e;
    }

    public static Plan Plan(string json)
    {
        var plan = Leer<Plan>(json);
        Exigir(plan.Ordenes.Length > 0 && plan.Ordenes.All(o => o is not null), "El plan no tiene ordenes.");
        Exigir(plan.Ordenes[0].DesdeKm == 0, "La primera orden debe empezar en el km 0.");
        for (int i = 0; i < plan.Ordenes.Length; i++)
        {
            var o = plan.Ordenes[i];
            Exigir(o.Intensidad is >= 1 and <= 10, $"Orden {i + 1}: la intensidad va de 1 a 10.");
            Exigir(Enum.IsDefined(o.Postura) && Enum.IsDefined(o.Rebufo), $"Orden {i + 1}: postura o rebufo no validos.");
            Exigir(i == 0 || o.DesdeKm > plan.Ordenes[i - 1].DesdeKm, $"Orden {i + 1}: los km deben ir en aumento.");
        }
        return plan;
    }

    public static Ciclista Ciclista(string json)
    {
        var c = Leer<Ciclista>(json);
        var a = c.Atributos;
        int[] valores = [a.Escalador, a.Rodador, a.Sprint, a.Energia, a.Resistencia, a.Habilidad, a.Recuperacion];
        Exigir(valores.All(v => v is >= 0 and <= 100), "Los atributos van de 0 a 100.");
        Exigir(c.Edad is >= 17 and <= 45, "La edad va de 17 a 45 años.");
        Exigir(c.Potencial is >= 1 and <= 10, "El potencial va de 1 a 10.");
        Exigir(c.AlturaCm is >= 150 and <= 210, "La altura va de 150 a 210 cm.");
        Exigir(c.Piel is >= 1 and <= 4 && c.Pelo is >= 1 and <= 3 && Enum.IsDefined(c.Vello), "Aspecto no valido.");
        Exigir(c.Forma is >= 0 and <= 100, "La forma va de 0 a 100.");
        Exigir(c.TemperaturaIdeal is >= -10 and <= 50, "Temperatura ideal: de -10 a 50 grados.");
        Exigir(c.PesoKg is >= 40 and <= 120, "Peso del ciclista: de 40 a 120 kg.");
        Exigir(c.Bicicleta.PesoKg is >= 5 and <= 20, "Peso de la bici: de 5 a 20 kg.");
        Exigir(c.Bicicleta.Platos.Length > 0 && c.Bicicleta.Platos.All(d => d > 0), "Platos no validos.");
        Exigir(c.Bicicleta.Pinones.Length > 0 && c.Bicicleta.Pinones.All(d => d > 0), "Pinones no validos.");
        Exigir(c.Bicicleta.CircunferenciaRuedaM > 0, "Rueda no valida.");
        return c;
    }

    private static T Leer<T>(string json) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Opciones)
                ?? throw new DatosInvalidosException("El fichero esta vacio.");
        }
        catch (JsonException ex) { throw new DatosInvalidosException($"JSON no valido: {ex.Message}"); }
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new DatosInvalidosException(mensaje);
    }
}
