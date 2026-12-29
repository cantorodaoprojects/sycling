namespace Sycling.Datos;

/// <summary>Quien corre una carrera, segun su nivel.</summary>
public static class Convocatoria
{
    /// <summary>Equipos de cada categoria y corredores por equipo.</summary>
    public static (int ProTour, int Continental, int PorEquipo) Reglas(int nivel) => nivel switch
    {
        1 => (18, 2, 9),
        2 => (8, 8, 7),
        _ => (0, 12, 6),
    };

    /// <summary>
    /// Toda la salida: tu equipo con los que hayas elegido y, de los demas,
    /// equipos al azar con sus corredores mas adecuados.
    /// </summary>
    public static IReadOnlyList<Corredor> Carrera(IReadOnlyList<Corredor> todos,
        IReadOnlyCollection<int> misDorsales, int nivel, int semilla)
    {
        var mios = todos.Where(c => misDorsales.Contains(c.Dorsal)).ToList();
        var mio = mios[0];
        var (proTour, continental, porEquipo) = Reglas(nivel);
        var azar = new Random(semilla);

        var equipos = todos.Where(c => c.Equipo != mio.Equipo)
            .Select(c => (c.Equipo, c.Categoria)).Distinct()
            .OrderBy(_ => azar.Next()).ToList();
        // Tu equipo ocupa una plaza de su categoria (o de la que haya, si va invitado).
        if (mio.Categoria == CategoriaEquipo.ProTour && proTour > 0) proTour--;
        else continental--;

        var rivales = equipos.Where(e => e.Categoria == CategoriaEquipo.ProTour).Take(proTour)
            .Concat(equipos.Where(e => e.Categoria == CategoriaEquipo.Continental).Take(continental));

        return rivales.SelectMany(e => Sugerida(todos.Where(c => c.Equipo == e.Equipo).ToList(), porEquipo))
            .Concat(mios).OrderBy(c => c.Dorsal).ToList();
    }

    /// <summary>El mejor escalando, rodando y esprintando, y el resto por valor total.</summary>
    public static IReadOnlyList<Corredor> Sugerida(IReadOnlyList<Corredor> plantilla, int cuantos)
    {
        var elegidos = new List<Corredor>();
        void Meter(IEnumerable<Corredor> candidatos)
        {
            var c = candidatos.FirstOrDefault(x => !elegidos.Contains(x));
            if (c is not null && elegidos.Count < cuantos) elegidos.Add(c);
        }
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
