using Godot;

/// <summary>Dos barras finas: energia de etapa (amarilla) y de ataques (roja).</summary>
public partial class BarrasEnergia : Control
{
    private double _etapa = 1, _ataques = 1;

    public void Mostrar(double etapa, double ataques)
    {
        (_etapa, _ataques) = (Math.Clamp(etapa, 0, 1), Math.Clamp(ataques, 0, 1));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var fondo = new Color(0.15f, 0.15f, 0.17f);
        DrawRect(new Rect2(0, 0, Size.X, 3), fondo);
        DrawRect(new Rect2(0, 0, Size.X * (float)_etapa, 3), new Color(0.95f, 0.75f, 0.15f));
        DrawRect(new Rect2(0, 4, Size.X, 3), fondo);
        DrawRect(new Rect2(0, 4, Size.X * (float)_ataques, 3), new Color(0.9f, 0.25f, 0.2f));
    }
}
