using Godot;
using Sycling.Core;

/// <summary>Interfaz de pruebas: solo muestra datos y recoge ordenes. La simulacion esta en Core.</summary>
public partial class Principal : Control
{
    private static readonly int[] Escalas = [1, 5, 20];
    private static readonly string[] Campos =
    [
        "Velocidad", "Vatios", "Cadencia", "Pulsaciones",
        "Marcha", "Intensidad", "Postura", "Rebufo",
        "Pendiente", "Lo siguiente", "Viento", "Distancia", "Tiempo", "Curva",
    ];

    private readonly Dictionary<string, Label> _valores = new();
    private Etapa _etapa = null!;
    private Ciclista _ciclista = null!;
    private IReadOnlyList<Tramo> _tramos = null!;
    private Motor _motor = null!;
    private Mando _mando = null!;
    private Resumen _resumen = null!;
    private PanelContainer _resultados = null!;
    private Label _textoResultados = null!;
    private ProgressBar _reserva = null!;
    private Label _aviso = null!;
    private Grafico _etapaEntera = null!;
    private Grafico _cerca = null!;
    private int _escala;
    private string[] _ficheros = [];
    private int _fichero;
    private bool _pausa;
    private double _pendiente;   // tiempo real aun sin simular

    public override void _Ready()
    {
        var raiz = new MarginContainer();
        raiz.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var lado in new[] { "left", "right", "top", "bottom" })
            raiz.AddThemeConstantOverride("margin_" + lado, 20);
        AddChild(raiz);
        var columna = new VBoxContainer();
        columna.AddThemeConstantOverride("separation", 12);
        raiz.AddChild(columna);

        _aviso = Texto("", 20);
        columna.AddChild(_aviso);

        if (!CargarDatos())
        {
            SetProcess(false);
            SetProcessInput(false);
            return;
        }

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

        _etapaEntera = new Grafico { CustomMinimumSize = new Vector2(0, 150) };
        columna.AddChild(_etapaEntera);
        // Ocupa el espacio que sobre al agrandar la ventana.
        _cerca = new Grafico { Cerca = true, CustomMinimumSize = new Vector2(0, 130), SizeFlagsVertical = SizeFlags.ExpandFill };
        columna.AddChild(_cerca);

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
        Boton(botones, "Rebufo (R)", Key.R);
        Boton(botones, "Tiempo x1/x5/x20 (T)", Key.T);
        Boton(botones, "Pausa (Espacio)", Key.Space);
        Boton(botones, "Reiniciar (Intro)", Key.Enter);
        Boton(botones, "Otra etapa (E)", Key.E);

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
        _textoResultados = Texto("", 24);
        _resultados.AddChild(_textoResultados);
        centro.AddChild(_resultados);

        Reiniciar();
    }

    private static string Datos => OS.HasFeature("editor")
        ? ProjectSettings.GlobalizePath("res://").PathJoin("../data")
        : OS.GetExecutablePath().GetBaseDir().PathJoin("data");

    private bool CargarDatos()
    {
        try
        {
            if (_ficheros.Length == 0)
            {
                _ficheros = Directory.GetFiles(Datos.PathJoin("etapas"), "?-*.json").Order().ToArray();
            }
            var etapa = Carga.Etapa(File.ReadAllText(_ficheros[_fichero]));
            _ciclista = Carga.Ciclista(File.ReadAllText(Datos.PathJoin("ciclistas/base.json")));
            _etapa = etapa;
            _tramos = etapa.Tramos();
            return true;
        }
        catch (Exception ex) when (ex is DatosInvalidosException or IOException or ArgumentOutOfRangeException)
        {
            _aviso.Text = ex.Message;
            return false;
        }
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
            case Key.R: _mando.CambiarRebufo(); break;
            case Key.T: _escala = (_escala + 1) % Escalas.Length; break;
            case Key.Space: _pausa = !_pausa; break;
            case Key.Enter: Reiniciar(); return;
            case Key.E:
                _fichero = (_fichero + 1) % _ficheros.Length;
                if (CargarDatos()) Reiniciar();
                return;
            default: return;
        }
        Pintar();
    }

    private void Reiniciar()
    {
        _motor = new Motor(_etapa, _ciclista);
        _resumen = new Resumen();
        _mando = new Mando(_ciclista.Bicicleta);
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
            _motor.Paso(_mando.Controles);
            _resumen.Anotar(_motor.Estado);
            _pendiente -= Fisica.PasoS;
        }
        Pintar();
    }

    private string Cabecera() =>
        $"{_etapa.Nombre}  |  {_etapa.Temperatura:F0} °C  |  motivación {(Motivacion.Factor(_ciclista, _etapa) - 1) * 100:+0.0;-0.0;0} %";

    private void Pintar()
    {
        var e = _motor.Estado;
        var k = _mando.Controles;
        var t = _motor.TramoActual;
        int siguiente = _tramos.ToList().IndexOf(t) + 1;
        double viento = _etapa.Viento.DeCara(t.Rumbo) * 3.6;

        _valores["Velocidad"].Text = $"{e.VelocidadMs * 3.6:F1} km/h";
        _valores["Vatios"].Text = $"{e.PotenciaW:F0} W";
        _valores["Cadencia"].Text = $"{e.CadenciaRpm:F0} rpm";
        _valores["Pulsaciones"].Text = $"{e.Pulsaciones:F0} ppm";
        _valores["Marcha"].Text = $"{k.Plato} x {k.Pinon} ({_ciclista.Bicicleta.Desarrollo(k.Plato, k.Pinon):F1} m)";
        _valores["Intensidad"].Text = $"{k.Intensidad}";
        _valores["Postura"].Text = k.Postura == Postura.DePie ? "De pie" : k.Postura.ToString();
        _valores["Rebufo"].Text = k.Rebufo switch { Rebufo.Rueda => "A rueda", Rebufo.Grupo => "En grupo", _ => "Solo" };
        _valores["Pendiente"].Text = $"{t.PendientePct:F1} %";
        _valores["Lo siguiente"].Text = siguiente < _tramos.Count
            ? $"{_tramos[siguiente].PendientePct:F1} % en {(_tramos[siguiente].InicioM - e.DistanciaM) / 1000:F2} km"
            : "Meta";
        _valores["Viento"].Text = viento >= 0 ? $"{viento:F0} km/h en contra" : $"{-viento:F0} km/h a favor";
        _valores["Distancia"].Text = $"{e.DistanciaM / 1000:F2} / {_motor.LongitudM / 1000:F2} km";
        _valores["Tiempo"].Text = $"{TimeSpan.FromSeconds(e.TiempoS):hh\\:mm\\:ss}  x{Escalas[_escala]}";
        _etapaEntera.Mostrar(_tramos, e.DistanciaM);
        _cerca.Mostrar(_tramos, e.DistanciaM);
        var curva = Curvas.De(_tramos).FirstOrDefault(c => c.PosicionM > e.DistanciaM);
        _valores["Curva"].Text = e.Frenando ? "FRENANDO"
            : curva is null ? "-"
            : $"{Math.Abs(curva.Giro):F0}° en {curva.PosicionM - e.DistanciaM:F0} m, {Curvas.Velocidad(curva, _ciclista.Atributos.Habilidad) * 3.6:F0} km/h";
        _resultados.Visible = _motor.Terminada;
        if (_motor.Terminada)
        {
            var r = _resumen;
            _textoResultados.Text = $"""
                META: {_etapa.Nombre}

                Tiempo: {TimeSpan.FromSeconds(r.TiempoS):hh\:mm\:ss}
                Distancia: {r.DistanciaM / 1000:F1} km
                Velocidad media: {r.MediaKmh:F1} km/h (máxima {r.MaximaKmh:F1})
                Vatios medios: {r.VatiosMedios:F0} W (máximos {r.VatiosMaximos:F0})
                Pulso medio: {r.PulsoMedio:F0} ppm (máximo {r.PulsoMaximo:F0})
                Reserva al llegar: {e.ReservaJ / Fisiologia.ReservaMaxima(_ciclista) * 100:F0} %

                Intro: repetir    E: otra etapa
                """;
        }
        _reserva.Value = e.ReservaJ / Fisiologia.ReservaMaxima(_ciclista) * 100;
        _aviso.Text = _motor.Terminada ? "META. Pulsa Intro para repetir."
            : _pausa ? $"{Cabecera()}  |  En pausa: pulsa Espacio." : Cabecera();
    }
}
