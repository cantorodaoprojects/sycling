namespace Sycling.Core;

/// <summary>Un grupo en carretera, para mostrarlo en pantalla.</summary>
public sealed record GrupoEnCarrera(
    int Numero, IReadOnlyList<Participante> Corredores, double FrenteM, double HuecoS)
{
    public static IReadOnlyList<GrupoEnCarrera> De(Peloton peloton)
    {
        var grupos = peloton.Participantes.Where(p => p.LlegadaS is null)
            .GroupBy(p => p.Grupo).OrderBy(g => g.Key)
            .Select(g => g.OrderByDescending(p => p.Estado.DistanciaM).ToList()).ToList();
        if (grupos.Count == 0) return [];
        double cabeza = grupos[0][0].Estado.DistanciaM;
        // El hueco en segundos es aproximado: metros entre la velocidad del que persigue.
        return grupos.Select((g, i) => new GrupoEnCarrera(i + 1, g, g[0].Estado.DistanciaM,
            (cabeza - g[0].Estado.DistanciaM) / Math.Max(3, g[0].Estado.VelocidadMs))).ToList();
    }
}
