using System.Text;
using Godot;
using Sycling.Core;
using static Sycling.Core.Textos;

/// <summary>Columna lateral, arriba: los grupos en carretera.</summary>
public partial class PanelCarrera : RichTextLabel
{
    /// <summary>En las cronos, en vez de grupos se ven los puntos de control.</summary>
    public void MostrarCrono(Crono crono, TipoEtapa tipo)
    {
        var t = new StringBuilder("[font_size=13][b]");
        t.Append(tipo == TipoEtapa.CronoEquipos ? Txt("panel.cronoEq") : Txt("panel.cronoInd")).Append("[/b][/font_size]\n");
        for (int i = 0; i < crono.Marcas.Length; i++)
        {
            string nombre = i == crono.Marcas.Length - 1 ? Txt("carrera.meta") : Txt("panel.control", i + 1);
            var p = crono.Parcial(i);
            string dato = p is not { } x ? "-"
                : x.Diferencia <= 0 ? $"[color=#60e070]{Txt("panel.mejor")}[/color]"
                : $"{x.Puesto}º  [color=#ff7060]+{Tiempo(x.Diferencia)}[/color]";
            t.Append($"{nombre} (km {crono.Marcas[i] / 1000:F1}): {dato}\n");
        }
        Text = t.ToString();
    }

    public void Mostrar(Peloton peloton, Func<int, Color> color)
    {
        var yo = peloton.Jugador;
        var grupos = GrupoEnCarrera.De(peloton);
        var t = new StringBuilder($"[font_size=13][b]{Txt("panel.carrera")}[/b][/font_size]\n");

        var tiran = peloton.Participantes.Where(p => p.Tirando && p.Grupo == yo.Grupo && p.LlegadaS is null)
            .Select(p => p.Equipo).Distinct().ToList();
        if (tiran.Count > 0)
            t.Append($"[font_size=10]{Txt("panel.tiran", string.Join(", ", tiran.Take(4)) + (tiran.Count > 4 ? "…" : ""))}[/font_size]\n");
        // Si hay muchos grupos, los primeros y siempre el tuyo.
        foreach (var g in grupos.Where(g => g.Numero <= 3 || g.Corredores.Contains(yo)))
        {
            string marca = g.Corredores.Contains(yo) ? "[color=#ff40ff]► [/color]" : "   ";
            string hueco = g.Numero == 1 ? Txt("panel.cabeza") : "+" + Tiempo(g.HuecoS);
            t.Append(marca + Txt("panel.grupo", g.Numero, g.Corredores.Count, hueco) + "\n");
            if (g.Corredores.Count <= 2)
                t.Append($"[font_size=10]      {string.Join(", ", g.Corredores.Select(p => p.Ciclista.Nombre))}[/font_size]\n");
        }

        Text = t.ToString();
    }

    private static string Tiempo(double s) => $"{(int)s / 60}:{(int)s % 60:00}";
}
