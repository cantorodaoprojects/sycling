using Godot;
using Sycling.Core;

/// <summary>
/// La carretera vista desde arriba. La camara sigue al corredor seleccionado, que
/// avanza hacia la derecha; las curvas giran la carretera.
/// </summary>
public partial class Carretera : Control
{
    private static readonly float[] Vistas = [50, 100, 400];   // metros de lado a lado
    private readonly Dictionary<int, float> _posiciones = new();
    private readonly Dictionary<int, float> _alturas = new();
    private Peloton? _peloton;
    private Participante? _sel;
    private IReadOnlyList<Tramo> _tramos = [];
    private Viento? _viento;
    private Func<int, Color> _color = _ => Colors.White;
    private double _rumbo;      // hacia donde mira la camara
    private int _vista = 1;

    public override void _Ready() => ClipContents = true;

    public void CambiarZoom()
    {
        _vista = (_vista + 1) % Vistas.Length;
        QueueRedraw();
    }

    public void Mostrar(Peloton peloton, Participante seleccionado, Etapa etapa,
        IReadOnlyList<Tramo> tramos, Func<int, Color> color)
    {
        double rumbo = Trazado.Rumbo(tramos, seleccionado.Estado.DistanciaM);
        // Carrera o corredor nuevos: se olvidan las posiciones y la camara salta.
        if (peloton != _peloton || seleccionado != _sel)
        {
            _posiciones.Clear();
            _alturas.Clear();
            _rumbo = rumbo;
        }
        _rumbo += ((rumbo - _rumbo + 540) % 360 - 180) * 0.15;   // gira con suavidad
        (_peloton, _sel, _tramos, _viento, _color) = (peloton, seleccionado, tramos, etapa.Viento, color);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_peloton is null || _sel is null) return;
        float metros = Vistas[_vista];
        float escala = Size.X / metros;
        double yo = _sel.Estado.DistanciaM;
        double total = _tramos[^1].InicioM + _tramos[^1].LongitudM;
        var fuente = ThemeDB.FallbackFont;
        var tramo = _sel.Motor.TramoActual;

        // Campo: verde en el llano, mas pardo cuanto mas se empina.
        float monte = (float)Math.Clamp((Math.Abs(tramo.PendientePct) - 3) / 5, 0, 1);
        DrawRect(new Rect2(Vector2.Zero, Size),
            new Color(0.20f, 0.33f, 0.20f).Lerp(new Color(0.33f, 0.29f, 0.22f), monte));

        // Un punto de la carretera en pantalla, y la direccion que lleva ahi.
        Vector2 Punto(double d)
        {
            var (x, y) = Trazado.Posicion(_tramos, yo, d, _rumbo);
            return Size / 2 + new Vector2((float)x, (float)y) * escala;
        }
        Vector2 Avance(double d) => Vector2.Right.Rotated(Mathf.DegToRad((float)(Trazado.Rumbo(_tramos, d) - _rumbo)));
        Vector2 Lado(double d) => Avance(d).Orthogonal() * -1;

        double paso = metros > 200 ? 4 : 2;
        var distancias = new List<double>();
        for (double d = Math.Max(0, yo - metros * 0.8); d <= Math.Min(total, yo + metros * 0.8); d += paso)
            distancias.Add(d);
        if (distancias.Count < 2) return;
        var eje = distancias.Select(Punto).ToArray();

        var (ancho, asfalto) = tramo.Carretera switch
        {
            TipoCarretera.Pequena => (120f, new Color(0.36f, 0.34f, 0.32f)),
            TipoCarretera.Mediana => (160f, new Color(0.27f, 0.27f, 0.29f)),
            _ => (200f, new Color(0.20f, 0.20f, 0.23f)),
        };

        Vector2[] Paralela(float desplazado) =>
            distancias.Select((d, i) => eje[i] + Lado(d) * desplazado).ToArray();

        DrawPolyline(eje, asfalto, ancho);
        var borde = tramo.Carretera == TipoCarretera.Pequena ? new Color(0.55f, 0.48f, 0.36f) : Colors.White;
        DrawPolyline(Paralela(ancho / 2), borde, 3);
        DrawPolyline(Paralela(-ancho / 2), borde, 3);
        if (tramo.Carretera == TipoCarretera.Nacional)
        {
            var arcen = new Color(1, 1, 1, 0.5f);
            DrawPolyline(Paralela(ancho / 2 - 18), arcen, 2);
            DrawPolyline(Paralela(-ancho / 2 + 18), arcen, 2);
        }
        // Linea central discontinua, anclada al suelo para que se vea avanzar.
        if (tramo.Carretera != TipoCarretera.Pequena)
            for (double d = Math.Ceiling(distancias[0] / 12) * 12; d + 4 < distancias[^1]; d += 12)
                DrawLine(Punto(d), Punto(d + 4), new Color(1, 1, 1, 0.45f), 2);

        // Senal con la velocidad de paso en cada curva.
        foreach (var c in Curvas.De(_tramos).Where(c => c.PosicionM > distancias[0] && c.PosicionM < distancias[^1]))
        {
            var fuera = Lado(c.PosicionM) * (c.Giro > 0 ? -1 : 1);
            var senal = Punto(c.PosicionM) + fuera * (ancho / 2 + 22);
            DrawCircle(senal, 17, new Color(0.85f, 0.1f, 0.1f));
            DrawCircle(senal, 13, Colors.White);
            double kmh = Curvas.Velocidad(c, _sel.Ciclista.Atributos.Habilidad) * 3.6;
            DrawString(fuente, senal + new Vector2(-8, 5), $"{kmh:F0}", fontSize: 13, modulate: Colors.Black);
        }

        DibujarCorredores(metros, ancho, Punto, Avance, Lado, fuente);
        DibujarViento(fuente);
        DrawString(fuente, new Vector2(8, Size.Y - 8), $"{metros:F0} m (Z)", fontSize: 12);
    }

    private void DibujarCorredores(float metros, float ancho, Func<double, Vector2> punto,
        Func<double, Vector2> avance, Func<double, Vector2> lado, Font fuente)
    {
        var yo = _peloton!.Jugador;
        var nombres = new List<(Vector2 Punto, string Texto)>();
        foreach (var p in _peloton.Participantes.OrderBy(p => p == _sel))
        {
            if (p.LlegadaS is not null) continue;
            // Posicion suavizada respecto al seleccionado, para que no tiemblen.
            float real = (float)(p.Estado.DistanciaM - _sel!.Estado.DistanciaM);
            float antes = _posiciones.GetValueOrDefault(p.Dorsal, real);
            float relativa = _posiciones[p.Dorsal] = Math.Abs(real - antes) > 30 ? real : Mathf.Lerp(antes, real, 0.2f);
            if (Math.Abs(relativa) > metros * 0.7f) continue;

            int carril = p.Dorsal * 7919 % 97 % 9;
            float apertura = p.Ancho <= 2 ? 0.3f : 1;
            float objetivo = (carril - 4) * ancho / 10 * apertura;
            float desvio = _alturas[p.Dorsal] = Mathf.Lerp(_alturas.GetValueOrDefault(p.Dorsal, objetivo), objetivo, 0.1f);

            double d = _sel.Estado.DistanciaM + relativa;
            var centro = punto(d) + lado(d) * desvio;
            DrawLine(centro - avance(d) * 9, centro + avance(d) * 9, Colors.Black, 3);   // la bici
            if (p == _sel) DrawCircle(centro, 10, Colors.Magenta);
            else if (p.Equipo == yo.Equipo) DrawCircle(centro, 8, Colors.White);
            DrawCircle(centro, 6, _color(p.Dorsal));
            if (p.Equipo == yo.Equipo)
                nombres.Add((centro + new Vector2(11, 5), p.Ciclista.Nombre.Split(' ')[^1]));
        }
        // Los nombres al final, para que ningun punto los tape.
        foreach (var (donde, texto) in nombres)
        {
            DrawStringOutline(fuente, donde, texto, fontSize: 13, size: 5, modulate: Colors.Black);
            DrawString(fuente, donde, texto, fontSize: 13);
        }
    }

    /// <summary>Rosa de los vientos: la flecha apunta hacia donde sopla, visto desde la camara.</summary>
    private void DibujarViento(Font fuente)
    {
        var centro = new Vector2(Size.X - 62, 62);
        DrawRect(new Rect2(Size.X - 124, 4, 120, 152), new Color(0, 0, 0, 0.6f));
        DrawArc(centro, 40, 0, Mathf.Tau, 48, new Color(1, 1, 1, 0.5f), 2);
        var norte = Vector2.Right.Rotated(Mathf.DegToRad((float)-_rumbo));
        DrawString(fuente, centro + norte * 50 + new Vector2(-5, 5), "N", fontSize: 13);

        var hacia = Vector2.Right.Rotated(Mathf.DegToRad((float)(_viento!.Direccion + 180 - _rumbo)));
        var punta = centro + hacia * 32;
        var color = new Color(0.4f, 0.8f, 1f);
        DrawLine(centro - hacia * 32, punta, color, 4);
        DrawColoredPolygon([punta + hacia * 6, punta + hacia.Orthogonal() * 8 - hacia * 6, punta - hacia.Orthogonal() * 8 - hacia * 6], color);

        double cara = _viento.DeCara(_rumbo), lateral = _viento.Lateral(_rumbo);
        string tipo = lateral > Math.Abs(cara) ? "de costado" : cara > 0 ? "en contra" : "a favor";
        double ahorro = (1 - Peloton.Abrigo(1, 15, lateral)) * 100;
        DrawString(fuente, new Vector2(Size.X - 118, 124), $"{_viento.Velocidad:F0} km/h {tipo}", fontSize: 12);
        DrawString(fuente, new Vector2(Size.X - 118, 144), $"Rebufo: ahorra {ahorro:F0} %", fontSize: 12);
    }
}
