using Godot;

/// <summary>Barra de energia con su nombre, pequeno y en cursiva, arriba a la derecha.</summary>
public partial class BarraEtiquetada : Control
{
    public required string Nombre { get; init; }
    public required Color Color { get; init; }
    private double _valor = 1;
    private FontVariation _cursiva = null!;

    public override void _Ready() => _cursiva = new FontVariation
    {
        BaseFont = ThemeDB.FallbackFont,
        VariationTransform = new Transform2D(new Vector2(1, 0.22f), new Vector2(0, 1), Vector2.Zero),
    };

    public void Mostrar(double valor)
    {
        _valor = Math.Clamp(valor, 0, 1);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.16f, 0.16f, 0.19f));
        DrawRect(new Rect2(0, 0, Size.X * (float)_valor, Size.Y), Color);
        var fuente = ThemeDB.FallbackFont;
        string cifra = $"{_valor * 100:F0} %";
        DrawStringOutline(fuente, new Vector2(8, Size.Y - 8), cifra, fontSize: 14, size: 3, modulate: Colors.Black);
        DrawString(fuente, new Vector2(8, Size.Y - 8), cifra, fontSize: 14);
        float ancho = _cursiva.GetStringSize(Nombre, fontSize: 11).X;
        var sitio = new Vector2(Size.X - ancho - 6, 12);
        DrawStringOutline(_cursiva, sitio, Nombre, fontSize: 11, size: 3, modulate: new Color(0, 0, 0, 0.7f));
        DrawString(_cursiva, sitio, Nombre, fontSize: 11, modulate: new Color(1, 1, 1, 0.85f));
    }
}
