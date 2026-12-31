using Godot;
using Sycling.Core;
using static Sycling.Core.Textos;

/// <summary>Platos, cadena, pinones e intensidad del corredor seleccionado.</summary>
public partial class Transmision : Control
{
    private Bicicleta? _bici;
    private Controles? _controles;

    public void Mostrar(Bicicleta bici, Controles controles, bool activa)
    {
        (_bici, _controles) = (bici, controles);
        Modulate = new Color(1, 1, 1, activa ? 1 : 0.45f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_bici is null || _controles is null) return;
        var fuente = ThemeDB.FallbackFont;
        var encendido = new Color(1f, 0.75f, 0.2f);
        var apagado = new Color(0.55f, 0.55f, 0.58f);
        const float medio = 42;
        var centro = new Vector2(44, medio);

        // Platos: dos coronas concentricas; la que se usa, coloreada.
        float Radio(int dientes) => dientes * 0.62f;
        foreach (var plato in _bici.Platos)
            DrawArc(centro, Radio(plato), 0, Mathf.Tau, 48, plato == _controles.Plato ? encendido : apagado, 4);
        DrawCircle(centro, 5, apagado);

        // Pinones vistos de canto, del mayor al menor; la altura es el tamano.
        var pinones = _bici.Pinones.OrderDescending().ToArray();
        float x = 122, elegido = x, alto = 0;
        foreach (var pinon in pinones)
        {
            float h = pinon * 1.0f + 6;
            bool usado = pinon == _controles.Pinon;
            DrawLine(new Vector2(x, medio - h), new Vector2(x, medio + h), usado ? encendido : apagado, usado ? 5 : 3);
            if (usado) (elegido, alto) = (x, h);
            x += 8;
        }

        // La cadena, del plato activo al pinon activo.
        float r = Radio(_controles.Plato);
        DrawLine(centro + new Vector2(0, -r), new Vector2(elegido, medio - alto), Colors.White, 2);
        DrawLine(centro + new Vector2(0, r), new Vector2(elegido, medio + alto), Colors.White, 2);
        DrawString(fuente, new Vector2(Size.X - 58, medio + 5), $"{_controles.Plato} x {_controles.Pinon}", fontSize: 15);

        // Intensidad: diez casillas.
        DrawString(fuente, new Vector2(0, 96), Txt("transmision.intensidad"), fontSize: 12);
        for (int i = 0; i < 10; i++)
            DrawRect(new Rect2(72 + i * 19, 86, 16, 12), i < _controles.Intensidad ? encendido : new Color(0.2f, 0.2f, 0.23f));
    }
}
