using System.Text;
using Godot;
using Sycling.Core;

/// <summary>Columna lateral, arriba: los grupos en carretera.</summary>
public partial class PanelCarrera : RichTextLabel
{
    public void Mostrar(Peloton peloton, Func<int, Color> color)
    {
        var yo = peloton.Jugador;
        var grupos = GrupoEnCarrera.De(peloton);
        var t = new StringBuilder("[font_size=16][b]Carrera[/b][/font_size]\n");

        // Si hay muchos grupos, los primeros y siempre el tuyo.
        foreach (var g in grupos.Where(g => g.Numero <= 4 || g.Corredores.Contains(yo)))
        {
            string marca = g.Corredores.Contains(yo) ? "[color=#ff40ff]► [/color]" : "   ";
            string hueco = g.Numero == 1 ? "cabeza" : "+" + Tiempo(g.HuecoS);
            t.Append($"{marca}Grupo {g.Numero}: {g.Corredores.Count}  {hueco}\n");
            if (g.Corredores.Count <= 3)
                t.Append($"[font_size=12]      {string.Join(", ", g.Corredores.Select(p => p.Ciclista.Nombre))}[/font_size]\n");
        }

        var tiran = peloton.Participantes.Where(p => p.Tirando && p.Grupo == yo.Grupo && p.LlegadaS is null)
            .Select(p => p.Equipo).Distinct().ToList();
        if (tiran.Count > 0)
            t.Append($"\n[font_size=12]Tiran en tu grupo: {string.Join(", ", tiran.Take(4))}{(tiran.Count > 4 ? "…" : "")}[/font_size]\n");
        Text = t.ToString();
    }

    private static string Tiempo(double s) => $"{(int)s / 60}:{(int)s % 60:00}";
}
