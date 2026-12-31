using Godot;
using Sycling.Core;
using static Sycling.Core.Textos;

/// <summary>Corazon que late, rayos segun los vatios y un plato que gira con la cadencia.</summary>
public partial class Indicadores : Control
{
    private double _pulso = 120, _vatios, _wKg, _cadencia, _fase;
    private float _angulo;
    private int _zona = -1;

    public void Mostrar(Estado e, double pesoKg) =>
        (_pulso, _vatios, _wKg, _zona, _cadencia) = (e.Pulsaciones, e.PotenciaW, e.PotenciaW / pesoKg, e.Zona, e.CadenciaRpm);

    public override void _Process(double delta)
    {
        _fase = (_fase + delta * _pulso / 60) % 1;
        _angulo = (_angulo + (float)(delta * _cadencia / 60 * Math.Tau)) % Mathf.Tau;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var fuente = ThemeDB.FallbackFont;
        float medio = Size.Y / 2;

        // Latido: un golpe corto al principio de cada ciclo.
        float latido = 1 + 0.28f * (float)Math.Max(0, 1 - _fase * 4);
        var color = _zona switch
        {
            1 => new Color(0.95f, 0.1f, 0.1f),          // gasta energia
            0 => new Color(1f, 0.8f, 0.15f),            // ni gasta ni recupera
            _ => new Color(0.95f, 0.2f, 0.2f, 0.35f),   // recupera
        };
        var corazon = new Vector2[24];
        for (int i = 0; i < corazon.Length; i++)
        {
            float t = i * Mathf.Tau / corazon.Length;
            float x = 16 * MathF.Pow(MathF.Sin(t), 3);
            float y = -(13 * MathF.Cos(t) - 5 * MathF.Cos(2 * t) - 2 * MathF.Cos(3 * t) - MathF.Cos(4 * t));
            corazon[i] = new Vector2(11, medio) + new Vector2(x, y) * 0.48f * latido;
        }
        DrawColoredPolygon(corazon, color);
        DrawPolyline([.. corazon, corazon[0]], new Color(1, 0.3f, 0.3f), 1.2f, true);
        DrawString(fuente, new Vector2(23, medio + 5), Txt("unidad.pulso", _pulso), fontSize: 13);

        // Cinco rayos: uno mas por cada 1,3 W/kg.
        for (int i = 0; i < 5; i++)
        {
            bool encendido = _wKg > i * 1.3 + 0.3;
            var tono = encendido ? new Color(1f, 0.95f - i * 0.12f, 0.2f) : new Color(0.3f, 0.3f, 0.33f);
            var o = new Vector2(92 + i * 10, medio);
            DrawColoredPolygon([o + new Vector2(4, -9), o + new Vector2(-3, 1), o + new Vector2(1, 1)], tono);
            DrawColoredPolygon([o + new Vector2(-3, 9), o + new Vector2(4, -1), o + new Vector2(0, -1)], tono);
        }
        // La cifra de vatios se ilumina al subir.
        float brillo = (float)Math.Clamp(_wKg / 7, 0, 1);
        var luz = new Color(0.55f, 0.55f, 0.58f).Lerp(new Color(1f, 0.95f, 0.45f), brillo);
        if (brillo > 0.55f)
            DrawStringOutline(fuente, new Vector2(142, medio + 5), $"{_vatios:F0} W", fontSize: 13, size: 5,
                modulate: new Color(1f, 0.6f, 0.1f, brillo - 0.4f));
        DrawString(fuente, new Vector2(142, medio + 5), $"{_vatios:F0} W", fontSize: 13, modulate: luz);

        // Plato con sus dientes, girando con las piernas.
        var centro = new Vector2(205, medio);
        var metal = _cadencia < 1 ? new Color(0.35f, 0.35f, 0.38f)
            : _cadencia > 105 ? new Color(1f, 0.55f, 0.2f)
            : new Color(0.55f, 0.55f, 0.6f).Lerp(Colors.White, (float)Math.Clamp(_cadencia / 95, 0, 1));
        const int dientes = 14;
        var rueda = new Vector2[dientes * 4];
        for (int i = 0; i < rueda.Length; i++)
        {
            float radio = i % 4 < 2 ? 12 : 9.5f;
            rueda[i] = centro + Vector2.Right.Rotated(_angulo + i * Mathf.Tau / rueda.Length) * radio;
        }
        DrawPolyline([.. rueda, rueda[0]], metal, 1.6f, true);
        for (int brazo = 0; brazo < 5; brazo++)
            DrawLine(centro, centro + Vector2.Right.Rotated(_angulo + brazo * Mathf.Tau / 5) * 8, metal, 2, true);
        DrawCircle(centro, 2.5f, metal);
        DrawString(fuente, new Vector2(221, medio + 5), $"{_cadencia:F0} rpm", fontSize: 13);
    }
}
