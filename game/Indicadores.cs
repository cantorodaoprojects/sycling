using Godot;
using Sycling.Core;

/// <summary>Un corazon que late y unos rayos que se encienden con los vatios.</summary>
public partial class Indicadores : Control
{
    private double _pulso = 120, _vatios, _wKg, _fase;
    private int _zona = -1;

    public void Mostrar(Estado e, double pesoKg)
    {
        (_pulso, _vatios, _wKg, _zona) = (e.Pulsaciones, e.PotenciaW, e.PotenciaW / pesoKg, e.Zona);
    }

    public override void _Process(double delta)
    {
        _fase = (_fase + delta * _pulso / 60) % 1;
        QueueRedraw();
    }

    public override void _Draw()
    {
        // Latido: un golpe corto al principio de cada ciclo.
        float latido = 1 + 0.28f * (float)Math.Max(0, 1 - _fase * 4);
        var color = _zona switch
        {
            1 => new Color(0.95f, 0.1f, 0.1f),          // gasta la barra de ataques
            0 => new Color(1f, 0.8f, 0.15f),            // ni gasta ni recupera
            _ => new Color(0.95f, 0.2f, 0.2f, 0.35f),   // recupera
        };
        var centro = new Vector2(15, Size.Y / 2);
        var puntos = new Vector2[24];
        for (int i = 0; i < puntos.Length; i++)
        {
            float t = i * Mathf.Tau / puntos.Length;
            float x = 16 * MathF.Pow(MathF.Sin(t), 3);
            float y = -(13 * MathF.Cos(t) - 5 * MathF.Cos(2 * t) - 2 * MathF.Cos(3 * t) - MathF.Cos(4 * t));
            puntos[i] = centro + new Vector2(x, y) * 0.65f * latido;
        }
        DrawColoredPolygon(puntos, color);
        DrawPolyline([.. puntos, puntos[0]], new Color(1, 0.3f, 0.3f), 1.5f, true);
        var fuente = ThemeDB.FallbackFont;
        DrawString(fuente, new Vector2(33, Size.Y / 2 + 6), $"{_pulso:F0}", fontSize: 16);

        // Cinco rayos: uno mas por cada 1,3 W/kg, cada vez mas intensos.
        for (int i = 0; i < 5; i++)
        {
            bool encendido = _wKg > i * 1.3 + 0.3;
            var tono = encendido ? new Color(1f, 0.95f - i * 0.12f, 0.2f) : new Color(0.3f, 0.3f, 0.33f);
            var o = new Vector2(78 + i * 17, Size.Y / 2);
            DrawColoredPolygon([o + new Vector2(6, -12), o + new Vector2(-4, 2), o + new Vector2(2, 2)], tono);
            DrawColoredPolygon([o + new Vector2(-4, 12), o + new Vector2(6, -2), o + new Vector2(0, -2)], tono);
        }
        DrawString(fuente, new Vector2(170, Size.Y / 2 + 6), $"{_vatios:F0} W", fontSize: 16);
    }
}
