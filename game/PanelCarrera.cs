using System.Text;
using Godot;
using Sycling.Core;

/// <summary>Columna lateral: grupos en carretera y tu equipo.</summary>
public partial class PanelCarrera : RichTextLabel
{
    public void Mostrar(Peloton peloton, Func<int, Color> color)
    {
        var yo = peloton.Jugador;
        var grupos = GrupoEnCarrera.De(peloton);
        var t = new StringBuilder("[font_size=19][b]Carrera[/b][/font_size]\n");

        // Si hay muchos grupos, los primeros y siempre el tuyo.
        foreach (var g in grupos.Where(g => g.Numero <= 6 || g.Corredores.Contains(yo)))
        {
            string marca = g.Corredores.Contains(yo) ? "[color=#ff40ff]► [/color]" : "   ";
            string hueco = g.Numero == 1 ? "cabeza" : "+" + Tiempo(g.HuecoS);
            t.Append($"{marca}Grupo {g.Numero}: {g.Corredores.Count}  {hueco}\n");
            if (g.Corredores.Count <= 3)
                t.Append($"[font_size=13]      {string.Join(", ", g.Corredores.Select(p => p.Ciclista.Nombre))}[/font_size]\n");
        }

        t.Append($"\n[font_size=19][b]{yo.Equipo}[/b][/font_size]\n");
        foreach (var p in peloton.Participantes.Where(p => p.Equipo == yo.Equipo)
                     .OrderByDescending(p => p.Estado.DistanciaM))
        {
            double reserva = p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista) * 100;
            string donde = p.LlegadaS is not null ? "meta" : $"grupo {p.Grupo}";
            t.Append($"[color=#{color(p.Dorsal).ToHtml(false)}]●[/color] {(p == yo ? "[b]" : "")}{p.Ciclista.Nombre}{(p == yo ? "[/b]" : "")}\n");
            t.Append($"[font_size=13]      {donde}  ·  reserva {reserva:F0} %[/font_size]\n");
        }
        Text = t.ToString();
    }

    private static string Tiempo(double s) => $"{(int)s / 60}:{(int)s % 60:00}";
}
