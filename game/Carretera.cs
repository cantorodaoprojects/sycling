using Godot;
using Sycling.Core;

/// <summary>La carretera vista desde arriba, centrada en tu corredor. Se avanza hacia la derecha.</summary>
public partial class Carretera : Control
{
    private static readonly float[] Vistas = [50, 100, 400];   // metros de lado a lado
    private readonly Dictionary<int, float> _posiciones = new();
    private readonly Dictionary<int, float> _alturas = new();
    private Peloton? _peloton;
    private Func<int, Color> _color = _ => Colors.White;
    private int _vista = 1;

    public void CambiarZoom()
    {
        _vista = (_vista + 1) % Vistas.Length;
        QueueRedraw();
    }

    private Participante? _sel;

    public void Mostrar(Peloton peloton, Participante seleccionado, Func<int, Color> color)
    {
        // Carrera nueva: se olvidan las posiciones anteriores.
        if (peloton != _peloton)
        {
            _posiciones.Clear();
            _alturas.Clear();
        }
        if (seleccionado != _sel) _posiciones.Clear();
        (_peloton, _color, _sel) = (peloton, color, seleccionado);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_peloton is null) return;
        float metros = Vistas[_vista];
        var fuente = ThemeDB.FallbackFont;
        var yo = _sel!;   // la vista sigue al corredor seleccionado
        // La calzada va en el centro; lo que sobra son las cunetas.
        float ancho = Math.Min(Size.Y - 32, 170);
        float arriba = (Size.Y - ancho) / 2 - 14, abajo = (Size.Y + ancho) / 2 + 14;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.20f, 0.33f, 0.20f));
        DrawRect(new Rect2(0, arriba, Size.X, abajo - arriba), new Color(0.22f, 0.22f, 0.24f));
        DrawLine(new Vector2(0, arriba), new Vector2(Size.X, arriba), Colors.White, 2);
        DrawLine(new Vector2(0, abajo), new Vector2(Size.X, abajo), Colors.White, 2);

        // Marcas en el asfalto, para que se note que avanzamos.
        double paso = metros > 200 ? 100 : 20;
        double izquierda = yo.Estado.DistanciaM - metros / 2;
        for (double d = Math.Ceiling(izquierda / paso) * paso; d < izquierda + metros; d += paso)
        {
            float x = (float)((d - izquierda) / metros) * Size.X;
            DrawLine(new Vector2(x, Size.Y / 2), new Vector2(x + 14, Size.Y / 2), new Color(1, 1, 1, 0.35f), 2);
        }

        var nombres = new List<(Vector2 Punto, string Texto)>();
        foreach (var p in _peloton.Participantes.OrderBy(p => p == yo))
        {
            if (p.LlegadaS is not null) continue;
            // Posicion suavizada respecto a ti, para que los puntos no tiemblen.
            float real = (float)(p.Estado.DistanciaM - yo.Estado.DistanciaM);
            float antes = _posiciones.GetValueOrDefault(p.Dorsal, real);
            float relativa = _posiciones[p.Dorsal] = Math.Abs(real - antes) > 30 ? real : Mathf.Lerp(antes, real, 0.2f);
            float cx = (relativa / metros + 0.5f) * Size.X;
            if (cx < 0 || cx > Size.X) continue;
            // Repartidos sin orden a lo ancho; en fila cuando el grupo se estira.
            int carril = p.Dorsal * 7919 % 97 % 9;
            float apertura = p.Ancho <= 2 ? 0.3f : 1;
            float objetivo = Size.Y / 2 + (carril - 4) * Math.Min(Size.Y - 32, 170) / 8 * apertura;
            float cy = _alturas[p.Dorsal] = Mathf.Lerp(_alturas.GetValueOrDefault(p.Dorsal, objetivo), objetivo, 0.1f);
            var punto = new Vector2(cx, cy);

            DrawLine(punto - new Vector2(9, 0), punto + new Vector2(9, 0), Colors.Black, 3);   // la bici
            if (p == yo) DrawCircle(punto, 10, Colors.Magenta);
            else if (p.Equipo == yo.Equipo) DrawCircle(punto, 8, Colors.White);
            DrawCircle(punto, 6, _color(p.Dorsal));
            // Nombres solo de tu equipo: con todos no se leeria nada.
            if (p.Equipo == yo.Equipo)
                nombres.Add((punto + new Vector2(11, 5), p.Ciclista.Nombre.Split(' ')[^1]));
        }
        // Los nombres al final, para que ningun punto los tape.
        foreach (var (punto, texto) in nombres)
        {
            DrawStringOutline(fuente, punto, texto, fontSize: 13, size: 5, modulate: Colors.Black);
            DrawString(fuente, punto, texto, fontSize: 13);
        }
        DrawString(fuente, new Vector2(8, Size.Y - 8), $"{metros:F0} m (Z)", fontSize: 12);
    }
}
