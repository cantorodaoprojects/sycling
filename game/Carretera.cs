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

    /// <summary>Muestra los numeros que normalmente no se ensenan.</summary>
    public bool Depurar { get; set; }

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

    /// <summary>
    /// Rosa de los vientos con veleta: el gallo y la punta miran hacia donde viene
    /// el viento. Debajo, cuanto se nota.
    /// </summary>
    private void DibujarViento(Font fuente)
    {
        var caja = new Rect2(Size.X - 136, 6, 130, Depurar ? 208 : 188);
        DrawStyleBox(new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.09f, 0.12f, 0.72f),
            CornerRadiusTopLeft = 12, CornerRadiusTopRight = 12,
            CornerRadiusBottomLeft = 12, CornerRadiusBottomRight = 12,
        }, caja);
        var centro = caja.Position + new Vector2(65, 82);
        var marfil = new Color(0.93f, 0.89f, 0.78f);
        var sombra = new Color(0.55f, 0.50f, 0.40f);
        Vector2 Hacia(double grados) => Vector2.Right.Rotated(Mathf.DegToRad((float)(grados - _rumbo)));

        // Estrella de ocho puntas, cada una mitad clara y mitad oscura.
        DrawArc(centro, 36, 0, Mathf.Tau, 64, new Color(marfil, 0.35f), 1, true);
        foreach (int giro in new[] { 45, 135, 225, 315, 0, 90, 180, 270 })
        {
            float largo = giro % 90 == 0 ? 42 : 26;
            var eje = Hacia(giro);
            var lado = eje.Orthogonal() * 7;
            DrawColoredPolygon([centro, centro + lado, centro + eje * largo], marfil);
            DrawColoredPolygon([centro, centro + eje * largo, centro - lado], sombra);
        }
        DrawString(fuente, centro + Hacia(0) * 52 + new Vector2(-5, 5), "N", fontSize: 13, modulate: marfil);

        // La flecha de la veleta.
        var viene = Hacia(_viento!.Direccion);
        var hierro = new Color(0.45f, 0.82f, 1f);
        var punta = centro + viene * 50;
        DrawLine(centro - viene * 46, punta, hierro, 3, true);
        DrawColoredPolygon([punta + viene * 8, punta + viene.Orthogonal() * 7 - viene * 4, punta - viene.Orthogonal() * 7 - viene * 4], hierro);
        var cola = centro - viene * 46;
        DrawLine(cola, cola - viene * 6 + viene.Orthogonal() * 8, hierro, 3, true);
        DrawLine(cola, cola - viene * 6 - viene.Orthogonal() * 8, hierro, 3, true);

        // El gallo, de pie sobre el eje, mirando hacia donde viene.
        float mira = viene.X >= 0 ? 1 : -1;
        Vector2 G(float x, float y) => centro + new Vector2(x * mira, y) * 1.5f;
        var negro = new Color(0.08f, 0.08f, 0.08f);
        DrawLine(G(0, 0), G(0, -10), negro, 2);
        Vector2[] cuerpo = [G(-7, -12), G(-16, -26), G(-11, -26), G(-13, -31), G(-5, -24), G(-2, -18),
            G(4, -19), G(6, -27), G(11, -27), G(10, -18), G(5, -10), G(-2, -9)];
        DrawPolyline([.. cuerpo, cuerpo[0]], new Color(1f, 0.85f, 0.35f), 4, true);   // borde dorado
        DrawColoredPolygon(cuerpo, negro);
        DrawColoredPolygon([G(6, -27), G(7, -32), G(9, -29), G(11, -32), G(11, -27)], new Color(0.9f, 0.15f, 0.1f));
        DrawColoredPolygon([G(11, -25), G(16, -23), G(10, -21)], new Color(1f, 0.75f, 0.2f));

        // Intensidad: una, dos o tres rachas.
        int fuerza = _viento.Velocidad < 8 ? 0 : _viento.Velocidad < 18 ? 1 : 2;
        var tono = fuerza switch { 0 => new Color(0.6f, 0.85f, 0.6f), 1 => new Color(1f, 0.8f, 0.3f), _ => new Color(1f, 0.45f, 0.3f) };
        var origen = caja.Position + new Vector2(14, 148);
        for (int linea = 0; linea <= fuerza; linea++)
        {
            var racha = new Vector2[13];
            for (int i = 0; i < racha.Length; i++)
                racha[i] = origen + new Vector2(i * 3, linea * 8 + MathF.Sin(i * 0.9f) * (1 + fuerza));
            DrawPolyline(racha, tono, 2, true);
        }
        string nombre = fuerza switch { 0 => "Calma", 1 => "Viento", _ => "Fuerte" };
        DrawString(fuente, caja.Position + new Vector2(60, 162), nombre, fontSize: 13, modulate: tono);
        double cara = _viento.DeCara(_rumbo), lateral = _viento.Lateral(_rumbo);
        string tipo = lateral > Math.Abs(cara) ? "de costado" : cara > 0 ? "en contra" : "a favor";
        DrawString(fuente, caja.Position + new Vector2(14, 182), tipo, fontSize: 12);

        if (Depurar)
        {
            double ahorro = (1 - Peloton.Abrigo(1, 15, lateral)) * 100;
            DrawString(fuente, caja.Position + new Vector2(14, 200), $"{_viento.Velocidad:F0} km/h · ahorra {ahorro:F0} %", fontSize: 11);
        }
    }
}
