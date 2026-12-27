using Godot;
using Sycling.Core;
using Sycling.Datos;

/// <summary>Pantalla de carrera: solo muestra datos y recoge ordenes. La simulacion esta en Core.</summary>
public partial class Principal : Control
{
    private static readonly int[] Escalas = [1, 5, 20];
    private static readonly string[] Campos =
    [
        "Velocidad", "Vatios", "Cadencia", "Pulsaciones",
        "Marcha", "Intensidad", "Postura", "Posición",
        "Pendiente", "Lo siguiente", "Viento", "Distancia", "Tiempo", "Curva", "Grupo", "Puesto",
    ];

    private readonly Dictionary<string, Label> _valores = new();
    public required IReadOnlyList<Etapa> Etapas { get; init; }
    public required IReadOnlyList<Corredor> Corredores { get; init; }
    public required int Dorsal { get; init; }
    public required Dificultad Dificultad { get; init; }
    private Peloton _peloton = null!;
    private Carretera _carretera = null!;
    private Ciclista Ciclista => _peloton.Jugador.Ciclista;
    private Motor _motor => _peloton.Jugador.Motor;
    /// <summary>Vuelve al menu.</summary>
    public required Action Salir { get; init; }

    private readonly Dictionary<int, double> _tiempos = new();   // por etapa terminada
    private Etapa _etapa = null!;
    private int _numero;
    private IReadOnlyList<Tramo> _tramos = null!;
    private Mando _mando = null!;
    private Resumen _resumen = null!;
    private PanelContainer _resultados = null!;
    private Label _textoResultados = null!;
    private ProgressBar _reserva = null!;
    private Label _aviso = null!;
    private Grafico _etapaEntera = null!;
    private Grafico _cerca = null!;
    private PanelCarrera _panel = null!;
    private double _refresco;   // el panel se rehace pocas veces por segundo
    private int _escala;
    private bool _pausa;
    private double _pendiente;   // tiempo real aun sin simular

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var raiz = new MarginContainer();
        raiz.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var lado in new[] { "left", "right", "top", "bottom" })
            raiz.AddThemeConstantOverride("margin_" + lado, 20);
        AddChild(raiz);
        var filas = new HBoxContainer();
        filas.AddThemeConstantOverride("separation", 16);
        raiz.AddChild(filas);
        var columna = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        columna.AddThemeConstantOverride("separation", 8);
        filas.AddChild(columna);
        _panel = new PanelCarrera { BbcodeEnabled = true, CustomMinimumSize = new Vector2(260, 0) };
        filas.AddChild(_panel);

        _aviso = Texto("", 20);
        columna.AddChild(_aviso);

        Elegir(0);

        var rejilla = new GridContainer { Columns = 6 };
        rejilla.AddThemeConstantOverride("h_separation", 16);
        foreach (var campo in Campos)
        {
            rejilla.AddChild(Texto(campo, 15));
            var valor = Texto("", 21);
            valor.CustomMinimumSize = new Vector2(215, 0);
            _valores[campo] = valor;
            rejilla.AddChild(valor);
        }
        columna.AddChild(rejilla);

        _etapaEntera = new Grafico { CustomMinimumSize = new Vector2(0, 100) };
        columna.AddChild(_etapaEntera);
        // Ocupa el espacio que sobre al agrandar la ventana.
        _cerca = new Grafico { Cerca = true, CustomMinimumSize = new Vector2(0, 90), SizeFlagsVertical = SizeFlags.ExpandFill };
        columna.AddChild(_cerca);

        _carretera = new Carretera { CustomMinimumSize = new Vector2(0, 130) };
        columna.AddChild(_carretera);

        columna.AddChild(Texto("Reserva de energía", 18));
        _reserva = new ProgressBar { CustomMinimumSize = new Vector2(0, 28) };
        columna.AddChild(_reserva);

        var botones = new HFlowContainer();
        columna.AddChild(botones);
        Boton(botones, "Más duro (Arriba)", Key.Up);
        Boton(botones, "Más suave (Abajo)", Key.Down);
        Boton(botones, "Plato (P)", Key.P);
        Boton(botones, "Menos (Izq.)", Key.Left);
        Boton(botones, "Más (Der.)", Key.Right);
        Boton(botones, "De pie (D)", Key.D);
        Boton(botones, "Sentado (S)", Key.S);
        Boton(botones, "Acoplado (A)", Key.A);
        Boton(botones, "Cabeza/medio/cola (C)", Key.C);
        Boton(botones, "Relevos (V)", Key.V);
        Boton(botones, "Zoom (Z)", Key.Z);
        Boton(botones, "Tiempo x1/x5/x20 (T)", Key.T);
        Boton(botones, "Pausa (Espacio)", Key.Space);
        Boton(botones, "Reiniciar (Intro)", Key.Enter);
        Boton(botones, "Siguiente etapa (N)", Key.N);
        Boton(botones, "Menú (Esc)", Key.Escape);

        // Panel de resultados, centrado y oculto hasta llegar a meta.
        var centro = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centro.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centro);
        _resultados = new PanelContainer();
        _resultados.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.05f, 0.06f, 0.09f, 0.97f),
            ContentMarginLeft = 40, ContentMarginRight = 40, ContentMarginTop = 30, ContentMarginBottom = 30,
        });
        _textoResultados = Texto("", 19);
        _resultados.AddChild(_textoResultados);
        centro.AddChild(_resultados);

        Reiniciar();
    }

    private void Elegir(int numero)
    {
        _numero = numero;
        _etapa = Etapas[numero];
        _tramos = _etapa.Tramos();
    }

    private static Label Texto(string texto, int tamano)
    {
        var etiqueta = new Label { Text = texto };
        etiqueta.AddThemeFontSizeOverride("font_size", tamano);
        return etiqueta;
    }

    private void Boton(Container padre, string texto, Key tecla)
    {
        // Sin foco, para que las flechas y el espacio lleguen siempre al juego.
        var boton = new Button { Text = texto, FocusMode = FocusModeEnum.None };
        boton.Pressed += () => Orden(tecla);
        padre.AddChild(boton);
    }

    public override void _Input(InputEvent evento)
    {
        if (evento is InputEventKey { Pressed: true, Echo: false } tecla)
            Orden(tecla.Keycode);
    }

    private void Orden(Key tecla)
    {
        switch (tecla)
        {
            case Key.Up: _mando.MasDuro(); break;
            case Key.Down: _mando.MasSuave(); break;
            case Key.P: _mando.CambiarPlato(); break;
            case Key.Left: _mando.Apretar(-1); break;
            case Key.Right: _mando.Apretar(1); break;
            case Key.D: _mando.Postura = Postura.DePie; break;
            case Key.S: _mando.Postura = Postura.Sentado; break;
            case Key.A: _mando.Postura = Postura.Acoplado; break;
            case Key.C: _peloton.Colocacion = (Colocacion)(((int)_peloton.Colocacion + 1) % 3); break;
            case Key.Z: _carretera.CambiarZoom(); break;
            case Key.V:
                // Al pasar a relevos se conserva la marcha que puso el automatico.
                if (!_peloton.DaRelevos && _peloton.Jugador.Controles is { } actual)
                    _mando.Adoptar(actual.Plato, actual.Pinon);
                _peloton.DaRelevos = !_peloton.DaRelevos;
                break;
            case Key.T: _escala = (_escala + 1) % Escalas.Length; break;
            case Key.Space: _pausa = !_pausa; break;
            case Key.Enter: Reiniciar(); return;
            case Key.N:
                if (!_motor.Terminada || _numero + 1 >= Etapas.Count) return;
                Elegir(_numero + 1);
                Reiniciar();
                return;
            case Key.Escape: Salir(); return;
            default: return;
        }
        Pintar();
    }

    private void Reiniciar()
    {
        _peloton = new Peloton(_etapa, Corredores.Select(c => (c.Dorsal, c.Equipo, c.Ciclista)), Dorsal,
            Dificultad, System.Environment.TickCount);
        _resumen = new Resumen();
        _mando = new Mando(Ciclista.Bicicleta);
        _escala = 0;
        _pendiente = 0;
        _pausa = true;
        Pintar();
    }

    public override void _Process(double delta)
    {
        if (_pausa || _motor.Terminada) return;
        _pendiente += Math.Min(delta, 0.25) * Escalas[_escala];
        while (_pendiente >= Fisica.PasoS && !_motor.Terminada)
        {
            _peloton.Paso(_mando.Controles);
            _resumen.Anotar(_motor.Estado);
            _pendiente -= Fisica.PasoS;
        }
        if (_motor.Terminada)
        {
            // Los que faltan llegan de golpe, para tener la clasificacion completa.
            for (int i = 0; i < 100_000 && _peloton.Participantes.Any(p => p.LlegadaS is null); i++)
                _peloton.Paso(_mando.Controles);
        }
        Pintar();
    }

    private string Cabecera() =>
        $"{_etapa.Nombre}  |  {_etapa.Temperatura:F0} °C  |  motivación {(Motivacion.Factor(Ciclista, _etapa) - 1) * 100:+0.0;-0.0;0} %";

    private Color ColorDe(int dorsal) => new(Corredores.First(c => c.Dorsal == dorsal).Color);

    private string TextoGrupo()
    {
        var yo = _peloton.Jugador;
        int grupos = _peloton.Participantes.Where(p => p.LlegadaS is null).Select(p => p.Grupo).DefaultIfEmpty(1).Max();
        if (yo.Grupo <= 1) return $"cabeza, {yo.EnGrupo} corredores";
        double lider = _peloton.Participantes.Max(p => p.Estado.DistanciaM);
        double segundos = (lider - yo.Estado.DistanciaM) / Math.Max(3, yo.Estado.VelocidadMs);
        return $"{yo.Grupo} de {grupos} ({yo.EnGrupo}), a {segundos:F0} s";
    }

    private void Pintar()
    {
        var e = _motor.Estado;
        var yo = _peloton.Jugador;
        var mio = yo.Controles ?? _mando.Controles;   // la marcha que lleva de verdad
        var k = _mando.Controles with { Plato = mio.Plato, Pinon = mio.Pinon };
        bool automatico = !_peloton.DaRelevos && yo.EnGrupo > 1;
        var t = _motor.TramoActual;
        int siguiente = _tramos.ToList().IndexOf(t) + 1;
        double viento = _etapa.Viento.DeCara(t.Rumbo) * 3.6;

        _valores["Velocidad"].Text = $"{e.VelocidadMs * 3.6:F1} km/h";
        _valores["Vatios"].Text = $"{e.PotenciaW:F0} W";
        _valores["Cadencia"].Text = $"{e.CadenciaRpm:F0} rpm";
        _valores["Pulsaciones"].Text = $"{e.Pulsaciones:F0} ppm";
        _valores["Marcha"].Text = $"{k.Plato} x {k.Pinon} ({Ciclista.Bicicleta.Desarrollo(k.Plato, k.Pinon):F1} m)";
        _valores["Intensidad"].Text = automatico ? "automática" : $"{k.Intensidad}";
        _valores["Postura"].Text = k.Postura == Postura.DePie ? "De pie" : k.Postura.ToString();
        _valores["Posición"].Text = $"{_peloton.Colocacion}, {(_peloton.DaRelevos ? "relevos" : "a rueda")}";
        int puesto = _peloton.Clasificacion().ToList().IndexOf(yo) + 1;
        _valores["Puesto"].Text = $"{puesto} de {_peloton.Participantes.Count}";
        _valores["Grupo"].Text = TextoGrupo();
        _valores["Pendiente"].Text = $"{t.PendientePct:F1} %";
        _valores["Lo siguiente"].Text = siguiente < _tramos.Count
            ? $"{_tramos[siguiente].PendientePct:F1} % en {(_tramos[siguiente].InicioM - e.DistanciaM) / 1000:F2} km"
            : "Meta";
        _valores["Viento"].Text = viento >= 0 ? $"{viento:F0} km/h en contra" : $"{-viento:F0} km/h a favor";
        _valores["Distancia"].Text = $"{e.DistanciaM / 1000:F2} / {_motor.LongitudM / 1000:F2} km";
        _valores["Tiempo"].Text = $"{TimeSpan.FromSeconds(e.TiempoS):hh\\:mm\\:ss}  x{Escalas[_escala]}";
        _etapaEntera.Mostrar(_tramos, e.DistanciaM,
            GrupoEnCarrera.De(_peloton).Select(g => (g.FrenteM, g.Corredores.Count)));
        _cerca.Mostrar(_tramos, e.DistanciaM);
        _carretera.Mostrar(_peloton, ColorDe);
        ulong ahora = Time.GetTicksMsec();
        if (_pausa || _motor.Terminada || ahora - _refresco > 300)
        {
            _panel.Mostrar(_peloton, ColorDe);
            _refresco = ahora;
        }
        var curva = Curvas.De(_tramos).FirstOrDefault(c => c.PosicionM > e.DistanciaM);
        _valores["Curva"].Text = e.Frenando ? "FRENANDO"
            : curva is null ? "-"
            : $"{Math.Abs(curva.Giro):F0}° en {curva.PosicionM - e.DistanciaM:F0} m, {Curvas.Velocidad(curva, Ciclista.Atributos.Habilidad) * 3.6:F0} km/h";
        _resultados.Visible = _motor.Terminada;
        if (_motor.Terminada)
        {
            var r = _resumen;
            _tiempos[_numero] = r.TiempoS;
            var total = TimeSpan.FromSeconds(_tiempos.Values.Sum());
            var meta = _peloton.Clasificacion().ToList();
            double primero = meta[0].LlegadaS ?? 0;
            var tabla = string.Join("\n", meta.Take(8).Select((p, i) =>
                $"{i + 1}. {p.Ciclista.Nombre} ({p.Equipo}){(p == yo ? "  ◄" : "")}  +{p.LlegadaS - primero:F0} s"));
            var avisoSiguiente = _numero + 1 < Etapas.Count ? "N: siguiente etapa    " : "";
            _textoResultados.Text = $"""
                META: {_etapa.Nombre}

                Tiempo: {TimeSpan.FromSeconds(r.TiempoS):hh\:mm\:ss}
                Tu puesto: {meta.IndexOf(yo) + 1} de {meta.Count}, a {yo.LlegadaS - primero:F0} s
                Media: {r.MediaKmh:F1} km/h   Vatios: {r.VatiosMedios:F0} W   Pulso: {r.PulsoMedio:F0} ppm

                {tabla}

                Total ({_tiempos.Count} de {Etapas.Count} etapas): {total:hh\:mm\:ss}

                {avisoSiguiente}Intro: repetir    Esc: menú
                """;
        }
        _reserva.Value = e.ReservaJ / Fisiologia.ReservaMaxima(Ciclista) * 100;
        _aviso.Text = _motor.Terminada ? "META"
            : _pausa ? $"{Cabecera()}  |  En pausa: pulsa Espacio." : Cabecera();
    }
}
