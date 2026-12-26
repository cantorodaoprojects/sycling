using Godot;
using Sycling.Core;

/// <summary>La carretera vista desde arriba, centrada en tu corredor. Se avanza hacia la derecha.</summary>
public partial class Carretera : Control
{
    private const double Metros = 140;   // de lado a lado
    private Peloton? _peloton;
    private Func<int, Color> _color = _ => Colors.White;

    public void Mostrar(Peloton peloton, Func<int, Color> color)
    {
        (_peloton, _color) = (peloton, color);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_peloton is null) return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.22f, 0.22f, 0.24f));
        DrawLine(new Vector2(0, 2), new Vector2(Size.X, 2), Colors.White, 2);
        DrawLine(new Vector2(0, Size.Y - 2), new Vector2(Size.X, Size.Y - 2), Colors.White, 2);
        double yo = _peloton.Jugador.Estado.DistanciaM;
        // El jugador se pinta el ultimo para que quede encima.
        foreach (var p in _peloton.Participantes.OrderBy(p => p == _peloton.Jugador))
        {
            if (p.LlegadaS is not null) continue;
            float x = (float)((p.Estado.DistanciaM - yo) / Metros + 0.5) * Size.X;
            if (x < 0 || x > Size.X) continue;
            float y = 10 + (p.Dorsal * 7919 % 97 % 9) * (Size.Y - 20) / 8;
            var punto = new Vector2(x, y);
            if (p == _peloton.Jugador) DrawCircle(punto, 9, Colors.Magenta);
            DrawCircle(punto, 5, _color(p.Dorsal));
        }
    }
}
