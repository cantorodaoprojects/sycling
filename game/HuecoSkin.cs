using Godot;

/// <summary>Sitio reservado para el dibujo del ciclista, con los colores de su equipo.</summary>
public partial class HuecoSkin : Control
{
    private Color _color = Colors.Gray;

    public void Mostrar(Color color)
    {
        _color = color;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(1, 1, 1, 0.06f));
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(1, 1, 1, 0.25f), false, 1);
        float x = Size.X / 2;
        DrawCircle(new Vector2(x, Size.Y * 0.3f), 9, new Color(0.7f, 0.7f, 0.72f));
        DrawColoredPolygon([new(x - 16, Size.Y - 6), new(x - 11, Size.Y * 0.52f), new(x + 11, Size.Y * 0.52f), new(x + 16, Size.Y - 6)], _color);
    }
}
