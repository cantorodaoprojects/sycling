namespace Sycling.Core;

public enum TipoEtapa { EnLinea, CronoIndividual, CronoEquipos }

public sealed record Etapa
{
    public required string Nombre { get; init; }
    public required Viento Viento { get; init; }
    public required Punto[] Puntos { get; init; }
    public double Temperatura { get; init; } = 20;   // grados
    public string Region { get; init; } = "";
    public int Mes { get; init; } = 6;
    public TipoEtapa Tipo { get; init; }
    /// <summary>Metas volantes y puertos; sin ellas se sacan del perfil.</summary>
    public Meta[]? Metas { get; init; }

    public IReadOnlyList<Tramo> Tramos()
    {
        var tramos = new List<Tramo>();
        double inicio = 0;
        for (int i = 1; i < Puntos.Length; i++)
        {
            var (a, b) = (Puntos[i - 1], Puntos[i]);
            double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Altitud - a.Altitud;
            double plano = Math.Sqrt(dx * dx + dy * dy);
            double longitud = Math.Sqrt(plano * plano + dz * dz);
            double rumbo = (Math.Atan2(dx, dy) * 180 / Math.PI + 360) % 360;
            double giro = tramos.Count == 0 ? 0 : (rumbo - tramos[^1].Rumbo + 540) % 360 - 180;
            tramos.Add(new Tramo(inicio, longitud, dz / plano * 100, rumbo, giro, a.Carretera, a.Altitud));
            inicio += longitud;
        }
        return tramos;
    }
}
