using Godot;
using Sycling.Core;

/// <summary>Tu equipo: eliges corredor y le das ordenes.</summary>
public partial class PanelEquipo : VBoxContainer
{
    /// <summary>Las ordenes son las mismas teclas del teclado.</summary>
    public required Action<Key> Orden { get; init; }

    private readonly List<Button> _corredores = [];
    private readonly List<BarrasEnergia> _barras = [];
    private readonly List<Button> _posturas = [];
    private readonly List<Button> _deManual = [];
    private Label _ficha = null!;
    private Button _modo = null!;
    private Button _posicion = null!;
    private Transmision _transmision = null!;
    private readonly List<Button> _ordenes = [];
    private readonly List<Button> _avituallar = [];
    private HBoxContainer _filaModo = null!;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 1);
        for (int i = 0; i < 9; i++)
        {
            var boton = Boton(this, "", Key.Key1 + i);
            boton.Alignment = HorizontalAlignment.Left;
            _corredores.Add(boton);
            var barras = new BarrasEnergia { CustomMinimumSize = new Vector2(270, 7) };
            AddChild(barras);
            _barras.Add(barras);
        }
        _ficha = new Label();
        _ficha.AddThemeFontSizeOverride("font_size", 12);
        AddChild(_ficha);

        var ordenes = Fila();
        _ordenes.Add(Boton(ordenes, "Libre", Key.Q));
        _ordenes.Add(Boton(ordenes, "Tirar", Key.W));
        _ordenes.Add(Boton(ordenes, "Proteger", Key.E));
        _avituallar.Add(Boton(ordenes, "Agua", Key.F));
        _avituallar.Add(Boton(ordenes, "Geles", Key.H));

        var modo = _filaModo = Fila();
        _modo = Boton(modo, "", Key.V);
        _posicion = Boton(modo, "", Key.C);

        var posturas = Fila();
        _posturas.Add(Boton(posturas, "De pie", Key.D));
        _posturas.Add(Boton(posturas, "Sentado", Key.S));
        _posturas.Add(Boton(posturas, "Acoplado", Key.A));

        _transmision = new Transmision { CustomMinimumSize = new Vector2(270, 108) };
        AddChild(_transmision);

        var marchas = Fila();
        _deManual.Add(Boton(marchas, "Piñón ↑", Key.Up));
        _deManual.Add(Boton(marchas, "Piñón ↓", Key.Down));
        _deManual.Add(Boton(marchas, "Plato", Key.P));
        _deManual.Add(Boton(marchas, "−", Key.Left));
        _deManual.Add(Boton(marchas, "+", Key.Right));
    }

    private HBoxContainer Fila()
    {
        var fila = new HBoxContainer();
        AddChild(fila);
        return fila;
    }

    private Button Boton(Container padre, string texto, Key tecla)
    {
        // Sin foco, para que las teclas lleguen siempre al juego.
        var boton = new Button { Text = texto, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        boton.AddThemeFontSizeOverride("font_size", 12);
        boton.Pressed += () => Orden(tecla);
        padre.AddChild(boton);
        return boton;
    }

    public void Mostrar(Peloton peloton, Participante sel, Func<int, Color> color)
    {
        for (int i = 0; i < _corredores.Count; i++)
        {
            _corredores[i].Visible = _barras[i].Visible = i < peloton.Equipo.Count;
            if (i >= peloton.Equipo.Count) continue;
            var p = peloton.Equipo[i];
            string donde = p.LlegadaS is not null ? "meta" : $"g{p.Grupo}";
            _barras[i].Mostrar(p.Motor.EnergiaRestante, p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista));
            _corredores[i].Text = $"{(p == sel ? "►" : "  ")} {i + 1}. {p.Ciclista.Nombre}{(p == peloton.Jugador ? " ★" : "")}  ·  {donde}{(p.Manual ? "  M" : "")}{(p.Viaje != Viaje.Ninguno ? "  ⇣ coche" : p.Orden == OrdenEquipo.Proteger ? "  ◆ protege" : p.Tirando ? "  » tira" : "")}";
            _corredores[i].AddThemeColorOverride("font_color", p == sel ? Colors.White : color(p.Dorsal).Lightened(0.5f));
        }

        var a = sel.Ciclista.Atributos;
        var e = sel.Estado;
        _ficha.Text = $"{sel.Ciclista.Nombre}  ({sel.Papel}, {sel.Ciclista.PesoKg:F0} kg)\n" +
            $"Esc {a.Escalador}  Rod {a.Rodador}  Spr {a.Sprint}  Res {a.Resistencia}  Hab {a.Habilidad}\n" +
            $"Cadencia {e.CadenciaRpm:F0} rpm";
        for (int i = 0; i < 3; i++)
        {
            _ordenes[i].Disabled = sel == peloton.Jugador;
            _ordenes[i].Modulate = (int)sel.Orden == i ? new Color(1f, 0.75f, 0.2f) : Colors.White;
        }
        _avituallar.ForEach(b => b.Disabled = !peloton.PuedeAvituallar(sel));

        // Como ciclista, los mandos son siempre los de tu corredor.
        var conducido = peloton.ModoEquipo ? sel : peloton.Jugador;
        _modo.Text = conducido.Manual ? "Modo: manual (V)" : "Modo: automático (V)";
        _posicion.Text = $"Sitio: {conducido.Colocacion?.ToString() ?? "libre"} (C)";
        sel = conducido;

        var postura = sel.Mando!.Postura;
        Postura[] orden = [Postura.DePie, Postura.Sentado, Postura.Acoplado];
        for (int i = 0; i < 3; i++)
            _posturas[i].Modulate = orden[i] == postura ? new Color(1f, 0.75f, 0.2f) : Colors.White;

        // En manual, lo que has ordenado; en automatico, lo que lleva de verdad.
        var controles = sel.Manual ? sel.Mando.Controles : sel.Controles ?? sel.Mando.Controles;
        _transmision.Mostrar(sel.Ciclista.Bicicleta, controles, sel.Manual);
        _deManual.ForEach(b => b.Disabled = !sel.Manual);
    }
}
