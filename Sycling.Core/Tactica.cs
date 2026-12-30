namespace Sycling.Core;

/// <summary>Como se organiza un grupo: quien tira y en que orden van los demas.</summary>
public static class Tactica
{
    private const double RelevoS = 30;       // cuanto aguanta cada uno en cabeza
    private const double LanzarM = 5000;     // desde aqui los trenes de los sprinters suben

    private static bool Protegido(Participante p) => p.Papel is Papel.Lider or Papel.Sprinter;

    /// <summary>
    /// La fila de cabeza, con el primero delante. Solo colaboran unos pocos corredores
    /// de los equipos a los que les interesa; en grupos pequenos, casi todos.
    /// </summary>
    public static List<Participante> Relevos(List<Participante> grupo, List<Participante> libres,
        HashSet<string> equiposDelante, double faltanM, Dificultad dificultad, double tiempoS)
    {
        if (libres.Count == 0) return [];
        bool subida = grupo[0].Motor.TramoActual.PendientePct > 3;
        int Valor(Participante p) => subida ? p.Ciclista.Atributos.Escalador : p.Ciclista.Atributos.Rodador;

        // Nadie persigue a un companero que va por delante.
        var disponibles = libres.Where(p => !equiposDelante.Contains(p.Equipo)).ToList();
        if (disponibles.Count == 0) disponibles = libres;

        var interesados = Interesados(disponibles, subida, faltanM, dificultad == Dificultad.Dificil ? 3 : 2);
        int plazas = grupo.Count >= 40 ? 5 : grupo.Count >= 10 ? 4 : disponibles.Count;

        var fila = disponibles
            .OrderByDescending(p => !Protegido(p) && IA.Reserva(p) > 0.4 && IA.Energia(p) > 0.35)
            .ThenByDescending(p => interesados.Contains(p.Equipo))
            .ThenByDescending(Valor)
            .ThenBy(p => p.Dorsal)
            .Take(plazas).ToList();
        // En un grupo pequeno los protegidos y los vacios van a rueda.
        if (grupo.Count < 10)
        {
            var dispuestos = fila.Where(p => !Protegido(p) && IA.Reserva(p) > 0.25).ToList();
            if (dispuestos.Count > 0) fila = dispuestos;
        }

        int primero = (int)(tiempoS / RelevoS) % fila.Count;
        return fila.Skip(primero).Concat(fila.Take(primero)).ToList();
    }

    /// <summary>Los equipos con mas opciones: su sprinter en llano, su lider en subida.</summary>
    public static HashSet<string> Interesados(List<Participante> grupo, bool subida, double faltanM, int cuantos) =>
        grupo.Where(p => p.Papel == (subida || faltanM > 40_000 ? Papel.Lider : Papel.Sprinter))
            .OrderByDescending(p => subida ? p.Ciclista.Atributos.Escalador
                : faltanM > 40_000 ? p.Ciclista.Atributos.Rodador : p.Ciclista.Atributos.Sprint)
            .ThenBy(p => p.Dorsal)
            .Take(cuantos).Select(p => p.Equipo).ToHashSet();

    /// <summary>
    /// El orden del resto: cada equipo junto, formando su tren con los protegidos
    /// delante. Cerca de meta suben los trenes que se juegan el sprint.
    /// </summary>
    public static IEnumerable<Participante> Trenes(IEnumerable<Participante> resto,
        HashSet<string> interesados, double faltanM) =>
        resto.OrderByDescending(p => interesados.Contains(p.Equipo) && (faltanM < LanzarM || Protegido(p)))
            .ThenBy(p => Mezcla(p.Equipo))
            .ThenBy(p => p.Equipo)
            .ThenByDescending(Protegido)
            .ThenBy(p => p.Dorsal);

    // Un numero fijo por equipo (GetHashCode cambia en cada ejecucion).
    private static int Mezcla(string equipo) => equipo.Aggregate(0, (n, c) => (n * 31 + c) % 1009);
}
