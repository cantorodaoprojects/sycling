namespace Sycling.Datos;

/// <summary>
/// Quien corre. De momento 8 equipos de 6, de la categoria del tuyo; los niveles de
/// carrera y la eleccion a mano llegan en el paso siguiente.
/// </summary>
public static class Convocatoria
{
    public static IReadOnlyList<Corredor> Elegir(IReadOnlyList<Corredor> todos, int elegido, int semilla,
        int equipos = 8, int porEquipo = 6)
    {
        var yo = todos.Single(c => c.Dorsal == elegido);
        var rivales = todos.Where(c => c.Categoria == yo.Categoria && c.Equipo != yo.Equipo)
            .Select(c => c.Equipo).Distinct().ToList();
        var azar = new Random(semilla);
        var nombres = rivales.OrderBy(_ => azar.Next()).Take(equipos - 1).Prepend(yo.Equipo);

        return nombres.SelectMany(equipo => Seis(todos.Where(c => c.Equipo == equipo).ToList(),
                equipo == yo.Equipo ? yo : null, porEquipo))
            .OrderBy(c => c.Dorsal).ToList();
    }

    /// <summary>El mejor escalando, rodando y esprintando, y el resto por valor total.</summary>
    private static IEnumerable<Corredor> Seis(List<Corredor> plantilla, Corredor? fijo, int cuantos)
    {
        var elegidos = new List<Corredor>();
        void Meter(IEnumerable<Corredor> candidatos)
        {
            var c = candidatos.FirstOrDefault(x => !elegidos.Contains(x));
            if (c is not null && elegidos.Count < cuantos) elegidos.Add(c);
        }
        if (fijo is not null) elegidos.Add(fijo);
        Meter(plantilla.OrderByDescending(c => c.Ciclista.Atributos.Escalador));
        Meter(plantilla.OrderByDescending(c => c.Ciclista.Atributos.Sprint));
        Meter(plantilla.OrderByDescending(c => c.Ciclista.Atributos.Rodador));
        foreach (var c in plantilla.OrderByDescending(Total)) Meter([c]);
        return elegidos;
    }

    private static int Total(Corredor c)
    {
        var a = c.Ciclista.Atributos;
        return a.Escalador + a.Rodador + a.Sprint + a.Energia + a.Resistencia + a.Habilidad + a.Recuperacion;
    }
}
