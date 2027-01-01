using Godot;
using Sycling.Core;
using static Sycling.Core.Textos;

/// <summary>
/// El perfil de la etapa. Con Cerca muestra solo lo que viene.
/// </summary>
public partial class Grafico : Control
{
    private IReadOnlyList<Tramo> _tramos = null!;
    private double _distancia;

    private IReadOnlyList<(double Distancia, int Cuantos)> _grupos = [];

    /// <summary>Si es true muestra de 500 m atras a 1.500 m adelante.</summary>
    public bool Cerca { get; init; }

    /// <summary>Lineas de texto del recuadro (lo siguiente, la curva...).</summary>
    public IReadOnlyList<string> Leyenda { get; set; } = [];

    public IReadOnlyList<Meta> Metas { get; set; } = [];

    public void Mostrar(IReadOnlyList<Tramo> tramos, double distanciaM,
        IEnumerable<(double, int)>? grupos = null)
    {
        _grupos = grupos?.ToList() ?? [];
        _tramos = tramos;
        _distancia = distanciaM;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_tramos is null) return;
        double total = _tramos[^1].InicioM + _tramos[^1].LongitudM;
        double desde = Cerca ? _distancia - 500 : 0;
        double hasta = Cerca ? _distancia + 1500 : total;

        // Escala vertical: fija de cerca (para comparar pendientes), toda la etapa de lejos.
        double abajo, rango;
        if (Cerca)
        {
            rango = 260;
            abajo = Perfil.Altitud(_tramos, _distancia) - 130;
        }
        else
        {
            var altitudes = _tramos.Select(t => t.AltitudInicio)
                .Append(Perfil.Altitud(_tramos, total)).ToList();
            abajo = altitudes.Min() - 50;
            rango = Math.Max(300, altitudes.Max() - abajo + 30);
        }

        float ancho = Size.X, alto = Size.Y - 18;   // debajo van los kilometros
        float X(double d) => (float)((d - desde) / (hasta - desde) * ancho);
        float techo = Cerca ? 54 : 0;               // sitio para la leyenda
        float Y(double d) => (float)(alto - (Perfil.Altitud(_tramos, d) - abajo) / rango * (alto - techo));

        DrawRect(new Rect2(0, 0, ancho, Cerca ? Size.Y : alto), new Color(0.12f, 0.14f, 0.18f));

        // Franjas verticales, cada una del color de su pendiente.
        const float paso = 3;
        for (float x = 0; x < ancho; x += paso)
        {
            float x2 = Math.Min(ancho, x + paso);
            double d1 = desde + x / ancho * (hasta - desde);
            double d2 = desde + x2 / ancho * (hasta - desde);
            if (d2 < 0 || d1 > total) continue;
            var tramo = _tramos.LastOrDefault(t => t.InicioM <= (d1 + d2) / 2) ?? _tramos[0];
            var color = ColorPendiente(tramo.PendientePct);
            var a = new Vector2(x, Y(d1));
            var b = new Vector2(x2, Y(d2));
            DrawPolygon([a, b, new Vector2(x2, alto), new Vector2(x, alto)], [color, color, color, color]);
            DrawLine(a, b, Colors.White, 2);
        }

        var fuente = ThemeDB.FallbackFont;
        double cada = Cerca ? 500 : 5000;
        for (double d = Math.Ceiling(Math.Max(0, desde) / cada) * cada; d <= Math.Min(total, hasta); d += cada)
        {
            float x = Math.Min(X(d), ancho - 45);
            DrawLine(new Vector2(X(d), alto - 6), new Vector2(X(d), alto), Colors.White);
            DrawString(fuente, new Vector2(x, alto + 15), $"km {d / 1000:0.#}", fontSize: 13);
        }
        if (Cerca)
        {
            DrawRect(new Rect2(0, 0, ancho, Size.Y), new Color(1, 1, 1, 0.8f), false, 2);
            for (int i = 0; i < Leyenda.Count; i++)
                DrawString(fuente, new Vector2(8, 16 + i * 17), Leyenda[i], fontSize: 13);
        }
        else
            DrawString(fuente, new Vector2(8, 16), Txt("perfil.altitud", Perfil.Altitud(_tramos, _distancia)), fontSize: 13);

        // Banderas de metas volantes (verdes) y cimas (rojas, con su categoria).
        foreach (var m in Metas.Where(m => m.Km * 1000 >= desde && m.Km * 1000 <= hasta))
        {
            var pie = new Vector2(Math.Min(X(m.Km * 1000), ancho - 2), Y(m.Km * 1000));
            var tono = m.Tipo == TipoMeta.Volante ? new Color(0.2f, 0.75f, 0.35f) : new Color(0.85f, 0.15f, 0.15f);
            string letra = m.Tipo switch { TipoMeta.Volante => "S", TipoMeta.HC => "HC", _ => $"{(int)m.Tipo - 1}" };
            var caja = new Rect2(pie + new Vector2(-9, -30), new Vector2(18, 14));
            DrawLine(pie, pie + new Vector2(0, -16), Colors.White, 1);
            DrawRect(caja, tono);
            DrawString(fuente, caja.Position + new Vector2(m.Tipo == TipoMeta.HC ? 1 : 5, 11), letra, fontSize: 11);
        }

        // Curvas cercanas: una marca roja donde hay que pasar despacio.
        if (Cerca)
            foreach (var c in Curvas.De(_tramos).Where(c => c.PosicionM > desde && c.PosicionM < hasta))
            {
                var punto = new Vector2(X(c.PosicionM), Y(c.PosicionM));
                DrawLine(punto, punto + new Vector2(0, -16), Colors.Red, 3);
                DrawString(fuente, punto + new Vector2(-10, -19), $"{Math.Abs(c.Giro):F0}°", fontSize: 13);
            }

        // Un punto por grupo, mas grande cuantos mas van, con su numero encima.
        float anterior = float.MaxValue;
        foreach (var (d, cuantos) in _grupos)
        {
            var punto = new Vector2(X(d), Y(d) - 7);
            DrawCircle(punto, 3 + MathF.Sqrt(cuantos) * 0.7f, new Color(1, 0.85f, 0.2f));
            if (anterior - punto.X < 22) continue;   // sin numeros amontonados
            DrawString(fuente, punto + new Vector2(-6, -12), $"{cuantos}", fontSize: 12);
            anterior = punto.X;
        }

        var ciclista = new Vector2(X(_distancia), Y(_distancia) - 7);
        DrawCircle(ciclista, 7, Colors.White);
        DrawCircle(ciclista, 5, new Color(0.9f, 0.1f, 0.5f));
    }

    private static Color ColorPendiente(double p) => p switch
    {
        < -2 => new Color(0.20f, 0.45f, 0.85f),   // bajada
        < 3 => new Color(0.25f, 0.60f, 0.35f),    // llano
        < 6 => new Color(0.85f, 0.70f, 0.15f),
        < 9 => new Color(0.90f, 0.45f, 0.10f),
        _ => new Color(0.80f, 0.15f, 0.15f),
    };
}
