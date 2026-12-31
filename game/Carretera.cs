using Godot;
using Sycling.Core;
using static Sycling.Core.Textos;

/// <summary>
/// La carretera vista desde arriba. La camara sigue al corredor seleccionado, que
/// avanza hacia la derecha; las curvas giran la carretera.
/// </summary>
public partial class Carretera : Control
{
    private static readonly float[] Vistas = [50, 100, 400];   // metros de lado a lado
    private readonly Dictionary<int, float> _posiciones = new();
    private readonly Dictionary<int, float> _alturas = new();
    private readonly List<(Vector2 Punto, Participante Corredor)> _pintados = [];

    /// <summary>Se ha pulsado sobre un corredor.</summary>
    public required Action<Participante> Elegido { get; init; }
    private Peloton? _peloton;
    private Participante? _sel;
    private IReadOnlyList<Tramo> _tramos = [];
    private Viento? _viento;
    private Func<int, Color> _color = _ => Colors.White;
    private double _rumbo;      // hacia donde mira la camara
    private int _vista = 1;

    /// <summary>Muestra los numeros que normalmente no se ensenan.</summary>
    public bool Depurar { get; set; }

    public override void _Ready() => ClipContents = true;

    public override void _GuiInput(InputEvent evento)
    {
        if (evento is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } clic) return;
        var cercano = _pintados.OrderBy(x => x.Punto.DistanceSquaredTo(clic.Position)).FirstOrDefault();
        if (cercano.Corredor is not null && cercano.Punto.DistanceTo(clic.Position) < 14)
            Elegido(cercano.Corredor);
    }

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

        // El ancho depende del tipo de via y del zoom (exagerado para que quepan los puntos).
        var (baseAncho, asfalto) = tramo.Carretera switch
        {
            TipoCarretera.Pequena => (120f, new Color(0.36f, 0.34f, 0.32f)),
            TipoCarretera.Mediana => (160f, new Color(0.27f, 0.27f, 0.29f)),
            _ => (200f, new Color(0.20f, 0.20f, 0.23f)),
        };
        float ancho = baseAncho * _vista switch { 0 => 1.35f, 1 => 0.85f, _ => 0.42f };

        Vector2[] Paralela(float desplazado) =>
            distancias.Select((d, i) => eje[i] + Lado(d) * desplazado).ToArray();

        DrawPolyline(eje, asfalto, ancho);
        var borde = tramo.Carretera == TipoCarretera.Pequena ? new Color(0.55f, 0.48f, 0.36f) : Colors.White;
        DrawPolyline(Paralela(ancho / 2), borde, 3);
        DrawPolyline(Paralela(-ancho / 2), borde, 3);
        if (tramo.Carretera == TipoCarretera.Nacional)
        {
            var arcen = new Color(1, 1, 1, 0.5f);
            DrawPolyline(Paralela(ancho * 0.41f), arcen, 2);
            DrawPolyline(Paralela(-ancho * 0.41f), arcen, 2);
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

        // El coche de equipo va detras de cada grupo.
        foreach (var grupo in _peloton.Participantes.Where(p => p.LlegadaS is null).GroupBy(p => p.Grupo))
        {
            double d = grupo.Min(p => p.Estado.DistanciaM) - Peloton.CocheM;
            if (d < distancias[0] || d > distancias[^1]) continue;
            float largo = Math.Max(14, 4.5f * escala), alto = Math.Max(8, largo * 0.45f);
            DrawSetTransform(Punto(d), Avance(d).Angle());
            DrawRect(new Rect2(-largo / 2, -alto / 2, largo, alto), _color(_peloton.Jugador.Dorsal));
            DrawRect(new Rect2(largo * 0.05f, -alto / 2 + 2, largo * 0.2f, alto - 4), new Color(0.7f, 0.85f, 0.95f));
            DrawRect(new Rect2(-largo / 2, -alto / 2, largo, alto), Colors.White, false, 1.5f);
            DrawSetTransform(Vector2.Zero);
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
        var estrellas = new List<Vector2>();
        _pintados.Clear();
        foreach (var p in _peloton.Participantes.OrderBy(p => p == _sel))
        {
            if (p.LlegadaS is not null) continue;
            // Posicion suavizada respecto al seleccionado, para que no tiemblen.
            float real = (float)(p.Estado.DistanciaM - _sel!.Estado.DistanciaM);
            float antes = _posiciones.GetValueOrDefault(p.Dorsal, real);
            float relativa = _posiciones[p.Dorsal] = Math.Abs(real - antes) > 30 ? real : Mathf.Lerp(antes, real, 0.2f);
            if (Math.Abs(relativa) > metros * 0.7f) continue;

            // Cada uno en su carril, con su pequeno vaiven para que no parezca una formacion.
            float apertura = p.Ancho <= 2 ? 0.3f : 1;
            float vaiven = MathF.Sin((float)_peloton.TiempoS * 0.12f + p.Dorsal) * 5 + (p.Dorsal * 53 % 7 - 3) * 1.6f;
            float objetivo = (p.Carril - (p.Ancho - 1) / 2f) * ancho * 0.11f * apertura
                + (p.Tirando ? vaiven * 0.2f : vaiven * ancho / 170);
            float desvio = _alturas[p.Dorsal] = Mathf.Lerp(_alturas.GetValueOrDefault(p.Dorsal, objetivo), objetivo, 0.08f);

            double d = _sel.Estado.DistanciaM + relativa;
            var centro = punto(d) + lado(d) * desvio;
            DrawLine(centro - avance(d) * 9, centro + avance(d) * 9, Colors.Black, 3);   // la bici
            float radio = _vista switch { 0 => 8, 1 => 5.5f, _ => 3.5f };
            if (p == _sel) DrawCircle(centro, radio + 4, Colors.Magenta);
            else if (p.Equipo == yo.Equipo) DrawCircle(centro, radio + 2, Colors.White);
            DrawCircle(centro, radio, _color(p.Dorsal));
            _pintados.Add((centro, p));
            if (p.Equipo != yo.Equipo && p.Papel == Papel.Lider) estrellas.Add(centro + new Vector2(0, -radio - 4));
            if (p.Equipo == yo.Equipo || p == _sel)
                nombres.Add((centro + new Vector2(11, 5), p.Ciclista.Nombre.Split(' ')[^1]));
        }
        // Una estrellita sobre los jefes de filas rivales.
        foreach (var sobre in estrellas)
        {
            var puntas = new Vector2[10];
            for (int i = 0; i < 10; i++)
                puntas[i] = sobre + Vector2.Up.Rotated(i * Mathf.Pi / 5) * (i % 2 == 0 ? 5 : 2.2f);
            DrawColoredPolygon(puntas, new Color(1f, 0.85f, 0.25f, 0.9f));
        }
        // Los nombres al final, para que ningun punto los tape.
        foreach (var (donde, texto) in nombres)
        {
            DrawStringOutline(fuente, donde, texto, fontSize: 13, size: 5, modulate: Colors.Black);
            DrawString(fuente, donde, texto, fontSize: 13);
        }
    }

    /// <summary>
    /// Arriba, la rosa (orientacion) y aparte la veleta: el gallo y la flecha miran hacia
    /// donde viene el viento. Debajo, velocidad e intensidad.
    /// </summary>
    private void DibujarViento(Font fuente)
    {
        var caja = new Rect2(Size.X - 116, 6, 110, Depurar ? 108 : 94);
        DrawStyleBox(new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.09f, 0.12f, 0.7f),
            CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
        }, caja);
        var o = caja.Position;
        var marfil = new Color(0.93f, 0.89f, 0.78f);
        var sombra = new Color(0.55f, 0.50f, 0.40f);
        Vector2 Hacia(double grados) => Vector2.Right.Rotated(Mathf.DegToRad((float)(grados - _rumbo)));

        // Rosa pequena.
        var rosa = o + new Vector2(28, 30);
        foreach (int giro in new[] { 45, 135, 225, 315, 0, 90, 180, 270 })
        {
            float largo = giro % 90 == 0 ? 15 : 9;
            var eje = Hacia(giro);
            var lado = eje.Orthogonal() * 3;
            DrawColoredPolygon([rosa, rosa + lado, rosa + eje * largo], marfil);
            DrawColoredPolygon([rosa, rosa + eje * largo, rosa - lado], sombra);
        }
        DrawString(fuente, rosa + Hacia(0) * 21 + new Vector2(-4, 4), "N", fontSize: 10, modulate: marfil);

        // Veleta aparte: mastil fijo, flecha que gira y gallo encima.
        var eje2 = o + new Vector2(80, 36);
        var viene = Hacia(_viento!.Direccion);
        var hierro = new Color(0.45f, 0.82f, 1f);
        DrawLine(eje2 + new Vector2(0, -12), eje2 + new Vector2(0, 16), sombra, 2);
        var punta = eje2 + viene * 17;
        DrawLine(eje2 - viene * 17, punta, hierro, 2, true);
        DrawColoredPolygon([punta + viene * 5, punta + viene.Orthogonal() * 4 - viene * 2, punta - viene.Orthogonal() * 4 - viene * 2], hierro);
        DrawLine(eje2 - viene * 17, eje2 - viene * 21 + viene.Orthogonal() * 5, hierro, 2, true);
        DrawLine(eje2 - viene * 17, eje2 - viene * 21 - viene.Orthogonal() * 5, hierro, 2, true);

        float mira = viene.X >= 0 ? 1 : -1;
        Vector2 G(float x, float y) => eje2 + new Vector2(x * mira * 0.75f, y * 0.75f - 6);
        Vector2[] gallo = [G(-7, -12), G(-16, -26), G(-11, -26), G(-13, -31), G(-5, -24), G(-2, -18),
            G(4, -19), G(6, -27), G(11, -27), G(10, -18), G(5, -10), G(-2, -9)];
        DrawPolyline([.. gallo, gallo[0]], new Color(1f, 0.85f, 0.35f), 2, true);
        DrawColoredPolygon(gallo, new Color(0.08f, 0.08f, 0.08f));
        DrawColoredPolygon([G(6, -27), G(7, -32), G(9, -29), G(11, -32), G(11, -27)], new Color(0.9f, 0.15f, 0.1f));

        // Intensidad: una, dos o tres rachas, y la velocidad medida.
        int fuerza = _viento.Velocidad < 8 ? 0 : _viento.Velocidad < 18 ? 1 : 2;
        var tono = fuerza switch { 0 => new Color(0.6f, 0.85f, 0.6f), 1 => new Color(1f, 0.8f, 0.3f), _ => new Color(1f, 0.45f, 0.3f) };
        for (int linea = 0; linea <= fuerza; linea++)
        {
            var racha = new Vector2[9];
            for (int i = 0; i < racha.Length; i++)
                racha[i] = o + new Vector2(10 + i * 2.5f, 68 - fuerza * 2.5f + linea * 5 + MathF.Sin(i * 1.2f) * 1.5f);
            DrawPolyline(racha, tono, 1.5f, true);
        }
        DrawString(fuente, o + new Vector2(38, 72), $"{_viento.Velocidad:F0} km/h", fontSize: 12, modulate: tono);
        double cara = _viento.DeCara(_rumbo), lateral = _viento.Lateral(_rumbo);
        string tipo = lateral > Math.Abs(cara) ? Txt("viento.costado") : cara > 0 ? Txt("viento.contra") : Txt("viento.favor");
        DrawString(fuente, o + new Vector2(10, 88), tipo, fontSize: 11);
        if (Depurar)
            DrawString(fuente, o + new Vector2(10, 102), Txt("viento.ahorra", (1 - Peloton.Abrigo(1, 15, lateral)) * 100), fontSize: 11);
    }
}
