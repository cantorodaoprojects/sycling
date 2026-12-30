using Godot;
using Sycling.Core;
using Sycling.Datos;

/// <summary>Pantalla de carrera: solo muestra datos y recoge ordenes. La simulacion esta en Core.</summary>
public partial class Principal : Control
{
    private static readonly int[] Escalas = [1, 5, 20];
    private static readonly string[] Campos =
        ["Velocidad", "Pendiente", "Distancia", "Tiempo", "Grupo", "Puesto"];

    private readonly Dictionary<string, Label> _valores = new();
    public required IReadOnlyList<Etapa> Etapas { get; init; }
    public required IReadOnlyList<Corredor> Corredores { get; init; }
    public required int Dorsal { get; init; }
    public required Dificultad Dificultad { get; init; }
    public required bool ModoEquipo { get; init; }
    private Peloton _peloton = null!;
    private Participante _sel = null!;           // el corredor de tu equipo que manejas
    private PanelEquipo _equipo = null!;
    private Carretera _carretera = null!;
    private Ciclista Ciclista => _peloton.Jugador.Ciclista;
    private Motor _motor => _peloton.Jugador.Motor;
    /// <summary>Vuelve al menu.</summary>
    public required Action Salir { get; init; }

    private readonly Carrera _historial = new();
    private Crono? _crono;
    private bool _registrada;
    private int _tabla;              // 0 etapa, 1 general, 2 equipos
    private string _fichero = "";
    private Etapa _etapa = null!;
    private int _numero;
    private bool _depurar;             // F3: muestra los porcentajes
    private readonly DateTime _inicio = DateTime.Now;
    private Label _pie = null!;
    private IReadOnlyList<Tramo> _tramos = null!;
    private Resumen _resumen = null!;
    private PanelContainer _resultados = null!;
    private RichTextLabel _textoResultados = null!;
    private BarraEtiquetada _reserva = null!;     // ataques (roja)
    private BarraEtiquetada _etapaBarra = null!;  // energia de etapa (amarilla)
    private Indicadores _indicadores = null!;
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
        var lateral = new VBoxContainer { CustomMinimumSize = new Vector2(300, 0) };
        filas.AddChild(lateral);
        _panel = new PanelCarrera { BbcodeEnabled = true, SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 90) };
        _panel.AddThemeFontSizeOverride("normal_font_size", 11);
        _panel.AddThemeFontSizeOverride("bold_font_size", 11);
        lateral.AddChild(_panel);
        lateral.AddChild(new HSeparator());
        _equipo = new PanelEquipo { Orden = Orden };
        lateral.AddChild(_equipo);

        _aviso = Texto("", 16);
        columna.AddChild(_aviso);

        Elegir(0);

        var rejilla = new GridContainer { Columns = 8 };
        rejilla.AddThemeConstantOverride("h_separation", 10);
        foreach (var campo in Campos) Dato(rejilla, campo);
        columna.AddChild(rejilla);

        // La etapa entera y, a su derecha, lo que viene.
        var perfiles = new HBoxContainer { CustomMinimumSize = new Vector2(0, 140) };
        _etapaEntera = new Grafico { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2.6f };
        _cerca = new Grafico { Cerca = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        perfiles.AddChild(_etapaEntera);
        perfiles.AddChild(_cerca);
        columna.AddChild(perfiles);

        // La carretera se queda con el espacio que sobre.
        _carretera = new Carretera
        {
            CustomMinimumSize = new Vector2(0, 240), SizeFlagsVertical = SizeFlags.ExpandFill,
            Elegido = p => { _sel = p; Pintar(); },
        };
        columna.AddChild(_carretera);

        var energia = new HBoxContainer();
        energia.AddThemeConstantOverride("separation", 10);
        BarraEtiquetada Barra(string nombre, Color color)
        {
            var barra = new BarraEtiquetada
            {
                Nombre = nombre, Color = color,
                CustomMinimumSize = new Vector2(0, 30), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            energia.AddChild(barra);
            return barra;
        }
        _etapaBarra = Barra("Estamina", new Color(0.82f, 0.62f, 0.08f));
        _reserva = Barra("Energía", new Color(0.78f, 0.18f, 0.14f));
        _indicadores = new Indicadores { CustomMinimumSize = new Vector2(280, 30) };
        energia.AddChild(_indicadores);
        columna.AddChild(energia);

        var botones = new HFlowContainer();
        columna.AddChild(botones);
        Boton(botones, "Zoom (Z)", Key.Z);
        Boton(botones, "Tiempo x1/x5/x20 (T)", Key.T);
        Boton(botones, "Pausa (Espacio)", Key.Space);
        Boton(botones, "Reiniciar (Intro)", Key.Enter);
        Boton(botones, "Siguiente etapa (N)", Key.N);
        Boton(botones, "Menú (Esc)", Key.Escape);

        var ayuda = Texto("1-9 tu equipo  0 tu corredor  clic: seguir  ·  Q W E órdenes  F agua  H geles  ·  V modo  ·  C posición  ·  D S A postura  ·  ↑↓ piñón  ·  P plato  ·  ←→ intensidad", 12);
        ayuda.Modulate = new Color(1, 1, 1, 0.65f);
        columna.AddChild(ayuda);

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
        var contenido = new VBoxContainer();
        _textoResultados = new RichTextLabel { BbcodeEnabled = true, CustomMinimumSize = new Vector2(760, 520) };
        contenido.AddChild(_textoResultados);   // con la rueda del raton se ve entera
        _pie = Texto("", 15);
        contenido.AddChild(_pie);
        _resultados.AddChild(contenido);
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

    private void Dato(Container padre, string campo)
    {
        var nombre = Texto(campo, 12);
        nombre.Modulate = new Color(1, 1, 1, 0.65f);
        padre.AddChild(nombre);
        var valor = Texto("", 16);
        if (padre is GridContainer { Columns: > 2 }) valor.CustomMinimumSize = new Vector2(150, 0);
        _valores[campo] = valor;
        padre.AddChild(valor);
    }

    private void Boton(Container padre, string texto, Key tecla)
    {
        // Sin foco, para que las flechas y el espacio lleguen siempre al juego.
        var boton = new Button { Text = texto, FocusMode = FocusModeEnum.None };
        boton.AddThemeFontSizeOverride("font_size", 13);
        boton.Pressed += () => Orden(tecla);
        padre.AddChild(boton);
    }

    public override void _Input(InputEvent evento)
    {
        if (evento is InputEventKey { Pressed: true, Echo: false } tecla)
            Orden(tecla.Keycode);
    }

    /// <summary>A quien mueven las teclas de conducir: en "como ciclista", siempre al tuyo.</summary>
    private Participante Conducido => ModoEquipo && _sel.Mando is not null ? _sel : _peloton.Jugador;

    private void Orden(Key tecla)
    {
        switch (tecla)
        {
            case >= Key.Key1 and <= Key.Key9:
                int numero = (int)(tecla - Key.Key1);
                if (numero < _peloton.Equipo.Count) _sel = _peloton.Equipo[numero];
                break;
            case Key.Key0: _sel = _peloton.Jugador; break;
            // Ordenes al companero seleccionado (a los rivales no se les manda).
            case Key.Q or Key.W or Key.E or Key.F or Key.H when _sel.Mando is null: break;
            case Key.Q: _sel.Orden = OrdenEquipo.Libre; break;
            case Key.W: _sel.Orden = OrdenEquipo.Tirar; break;
            case Key.E: _sel.Orden = OrdenEquipo.Proteger; break;
            case Key.F: _peloton.PedirAvituallamiento(_sel, agua: true, geles: false); break;
            case Key.H: _peloton.PedirAvituallamiento(_sel, agua: false, geles: true); break;
            // Marcha e intensidad solo cuentan con el corredor en manual.
            case Key.Up: if (Conducido.Manual) Conducido.Mando!.MasDuro(); break;
            case Key.Down: if (Conducido.Manual) Conducido.Mando!.MasSuave(); break;
            case Key.P: if (Conducido.Manual) Conducido.Mando!.CambiarPlato(); break;
            case Key.Left: if (Conducido.Manual) Conducido.Mando!.Apretar(-1); break;
            case Key.Right: if (Conducido.Manual) Conducido.Mando!.Apretar(1); break;
            case Key.D: Conducido.Mando!.Postura = Postura.DePie; break;
            case Key.S: Conducido.Mando!.Postura = Postura.Sentado; break;
            case Key.A: Conducido.Mando!.Postura = Postura.Acoplado; break;
            case Key.C: _peloton.CambiarColocacion(Conducido); break;
            case Key.V: _peloton.CambiarModo(Conducido); break;
            case Key.Z: _carretera.CambiarZoom(); break;
            case Key.F3: _carretera.Depurar = _depurar = !_depurar; break;
            case Key.T: _escala = (_escala + 1) % Escalas.Length; break;
            case Key.Space: _pausa = !_pausa; break;
            case Key.Enter: Reiniciar(); return;
            case Key.N:
                if (!_motor.Terminada || _numero + 1 >= Etapas.Count) return;
                Elegir(_numero + 1);
                Reiniciar();
                return;
            case Key.Escape: Salir(); return;
            case Key.G:
                if (!_motor.Terminada) return;
                _tabla = (_tabla + 1) % 3;
                break;
            default: return;
        }
        Pintar();
    }

    private void Reiniciar()
    {
        var salida = Corredores.Select(c => (c.Dorsal, c.Equipo,
            c.Ciclista with { Cansancio = _historial.Cansancio(_numero, c.Dorsal, c.Ciclista.Atributos.Recuperacion) })).ToList();
        // En las cronos, los rivales se calculan aqui: tarda unos segundos.
        _crono = _etapa.Tipo == TipoEtapa.EnLinea ? null
            : new Crono(_etapa, salida, Dorsal, Dificultad, ModoEquipo);
        _peloton = _crono?.Directo
            ?? new Peloton(_etapa, salida, Dorsal, Dificultad, System.Environment.TickCount) { ModoEquipo = ModoEquipo };
        _sel = _peloton.Jugador;
        _resumen = new Resumen();
        _registrada = false;
        _tabla = 0;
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
            _peloton.Paso(_peloton.Jugador.Mando!.Controles);
            _resumen.Anotar(_motor.Estado);
            _crono?.Apuntar();
            _pendiente -= Fisica.PasoS;
        }
        if (_motor.Terminada)
        {
            // Los que faltan llegan de golpe, para tener la clasificacion completa.
            for (int i = 0; i < 100_000 && _peloton.Participantes.Any(p => p.LlegadaS is null); i++)
            {
                // Nadie los mira ya: pasos mas largos para no hacer esperar.
                _peloton.Paso(_peloton.Jugador.Mando!.Controles, 0.4);
                _crono?.Apuntar();
            }
        }
        Pintar();
    }

    private string Cabecera()
    {
        double animo = Motivacion.Factor(_sel.Ciclista, _etapa);
        string motivacion = Motivacion.Nivel(animo) switch
        {
            2 => "▲▲ muy alta",
            1 => "▲ alta",
            0 => "► normal",
            -1 => "▼ baja",
            _ => "▼▼ muy baja",
        };
        double frescura = _sel.Ciclista.Frescura;
        string cuerpo = frescura > 0.99 ? "fresco" : frescura > 0.97 ? "algo cansado" : "cansado";
        if (_depurar)
        {
            motivacion += $" ({(animo - 1) * 100:+0.0;-0.0;0} %)";
            cuerpo += $" ({(frescura - 1) * 100:0.0;-0.0;0} %)";
        }
        return $"{_etapa.Nombre}  |  {_etapa.Temperatura:F0} °C  |  motivación {motivacion}  |  {cuerpo}";
    }

    private Dictionary<int, Color>? _colores;
    private Color ColorDe(int dorsal) =>
        (_colores ??= Corredores.ToDictionary(c => c.Dorsal, c => new Color(c.Color)))[dorsal];

    private string TextoGrupo()
    {
        var yo = _sel;
        int grupos = _peloton.Participantes.Where(p => p.LlegadaS is null).Select(p => p.Grupo).DefaultIfEmpty(1).Max();
        if (yo.Grupo <= 1) return $"cabeza, {yo.EnGrupo} corredores";
        double lider = _peloton.Participantes.Max(p => p.Estado.DistanciaM);
        double segundos = (lider - yo.Estado.DistanciaM) / Math.Max(3, yo.Estado.VelocidadMs);
        return $"{yo.Grupo} de {grupos} ({yo.EnGrupo}), a {segundos:F0} s";
    }

    private void PintarResultados()
    {
        if (!_registrada)
        {
            _registrada = true;
            if (_crono is null) _historial.Registrar(_numero, _peloton);
            else _historial.Registrar(_numero, _crono.Resultados(), agrupar: false);
            Exportar();
        }
        var filas = _tabla switch
        {
            0 => _historial.Etapa(_numero),
            1 => _historial.General(_numero),
            _ => null,
        };
        var t = new System.Text.StringBuilder();
        t.Append($"[b]META: {_etapa.Nombre}[/b]\n");
        t.Append($"Media {_resumen.MediaKmh:F1} km/h  ·  {_resumen.VatiosMedios:F0} W  ·  {_resumen.PulsoMedio:F0} ppm\n\n");
        string titulo = _tabla switch { 0 => "Etapa", 1 => "General", _ => "Equipos" };
        t.Append($"[b]Clasificación: {titulo}[/b]   (G cambia)\n");

        if (filas is not null)
        {
            t.Append("[table=4]");
            foreach (var titular in new[] { "Puesto", "Corredor", "Equipo", "Tiempo" })
                t.Append($"[cell][b]{titular}[/b]    [/cell]");
            foreach (var p in filas)
            {
                var (a, b) = p.Dorsal == Dorsal ? ("[color=#ff60ff]", "[/color]") : ("", "");
                string tiempo = p.Posicion == 1 ? Carrera.Reloj(p.TiempoS) : "+" + Carrera.Reloj(p.TiempoS - filas[0].TiempoS);
                foreach (var celda in new[] { $"{p.Posicion}.", p.Nombre, p.Equipo, tiempo })
                    t.Append($"[cell]{a}{celda}    {b}[/cell]");
            }
            t.Append("[/table]");
        }
        else
        {
            var equipos = _historial.Equipos(_numero);
            t.Append("[table=3]");
            foreach (var p in equipos)
                t.Append($"[cell]{p.Posicion}.    [/cell][cell]{p.Equipo}    [/cell][cell]{(p.Posicion == 1 ? Carrera.Reloj(p.TiempoS) : "+" + Carrera.Reloj(p.TiempoS - equipos[0].TiempoS))}[/cell]");
            t.Append("[/table]");
        }
        _textoResultados.Text = t.ToString();

        string siguiente = _numero + 1 < Etapas.Count ? "N: siguiente etapa    " : "FIN DE LA CARRERA    ";
        _pie.Text = $"{siguiente}G: otra tabla    Intro: repetir etapa    Esc: menú\n{_fichero}";
    }

    /// <summary>Guarda los resultados en Documentos/SYCLING.</summary>
    private void Exportar()
    {
        try
        {
            var carpeta = OS.GetSystemDir(OS.SystemDir.Documents).PathJoin("SYCLING");
            Directory.CreateDirectory(carpeta);
            var ruta = carpeta.PathJoin($"carrera-{_inicio:yyyyMMdd-HHmmss}.csv");
            var nombres = Etapas.Select(e => e.Nombre).ToList();
            File.WriteAllText(ruta, _historial.Csv(System.Globalization.CultureInfo.CurrentCulture, nombres),
                System.Text.Encoding.UTF8);
            _fichero = $"Resultados en {ruta}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _fichero = $"No se han podido guardar los resultados: {ex.Message}";
        }
    }

    private void Pintar()
    {
        // Todo lo que se ve es del corredor que sigues, sea tuyo o rival.
        var motor = _sel.Motor;
        var e = motor.Estado;
        var yo = _sel;
        var t = motor.TramoActual;
        int siguiente = _tramos.ToList().IndexOf(t) + 1;

        _valores["Velocidad"].Text = $"{e.VelocidadMs * 3.6:F1} km/h";

        int puesto = _peloton.Clasificacion().ToList().IndexOf(yo) + 1;
        _valores["Puesto"].Text = $"{puesto} de {_peloton.Participantes.Count}";
        _valores["Grupo"].Text = TextoGrupo();
        if (_crono is not null)
        {
            // Contra el reloj no hay puesto en carretera: vale el ultimo parcial.
            var ultimo = Enumerable.Range(0, 3).Select(_crono.Parcial).LastOrDefault(x => x is not null);
            _valores["Puesto"].Text = ultimo is { } u ? $"{u.Puesto} (parcial)" : "-";
            _valores["Grupo"].Text = "contrarreloj";
        }
        _valores["Pendiente"].Text = $"{t.PendientePct:F1} %";
        string proximo = siguiente < _tramos.Count
            ? $"{_tramos[siguiente].PendientePct:F1} % en {(_tramos[siguiente].InicioM - e.DistanciaM) / 1000:F2} km"
            : "Meta";
        _valores["Distancia"].Text = $"{e.DistanciaM / 1000:F2} / {motor.LongitudM / 1000:F2} km";
        _valores["Tiempo"].Text = $"{TimeSpan.FromSeconds(e.TiempoS):hh\\:mm\\:ss}  x{Escalas[_escala]}";
        _etapaEntera.Mostrar(_tramos, e.DistanciaM,
            GrupoEnCarrera.De(_peloton).Select(g => (g.FrenteM, g.Corredores.Count)));
        _cerca.Mostrar(_tramos, e.DistanciaM);
        _carretera.Mostrar(_peloton, _sel, _etapa, _tramos, ColorDe);
        _equipo.Mostrar(_peloton, _sel, ColorDe);
        ulong ahora = Time.GetTicksMsec();
        if (_pausa || _motor.Terminada || ahora - _refresco > 300)
        {
            if (_crono is null) _panel.Mostrar(_peloton, ColorDe);
            else _panel.MostrarCrono(_crono, _etapa.Tipo);
            _refresco = ahora;
        }
        var curva = Curvas.De(_tramos).FirstOrDefault(c => c.PosicionM > e.DistanciaM);
        string textoCurva = e.Frenando ? "FRENANDO"
            : curva is null ? "-"
            : $"{Math.Abs(curva.Giro):F0}° en {curva.PosicionM - e.DistanciaM:F0} m, {Curvas.Velocidad(curva, _sel.Ciclista.Atributos.Habilidad) * 3.6:F0} km/h";
        _resultados.Visible = _motor.Terminada;
        if (_motor.Terminada) PintarResultados();
        _cerca.Leyenda =
        [
            $"Lo siguiente: {proximo}",
            textoCurva == "FRENANDO" ? "FRENANDO" : $"Curva: {textoCurva}",
        ];
        _etapaBarra.Mostrar(motor.EnergiaRestante);
        _indicadores.Mostrar(e, _sel.Ciclista.PesoKg);
        _reserva.Mostrar(e.ReservaJ / Fisiologia.ReservaMaxima(_sel.Ciclista));
        _aviso.Text = _motor.Terminada ? "META"
            : _pausa ? $"{Cabecera()}  |  En pausa: pulsa Espacio." : Cabecera();
    }
}
