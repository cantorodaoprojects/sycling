using Godot;
using Sycling.Core;
using static Sycling.Core.Textos;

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
    private HuecoSkin _skin = null!;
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
            boton.AddThemeFontSizeOverride("font_size", 11);
            foreach (var estado in new[] { "normal", "hover", "pressed", "disabled" })
                boton.AddThemeStyleboxOverride(estado, new StyleBoxFlat
                {
                    BgColor = new Color(0.17f, 0.17f, 0.19f, estado == "hover" ? 1 : 0.85f),
                    ContentMarginLeft = 6, ContentMarginTop = 1, ContentMarginBottom = 1,
                });
            _corredores.Add(boton);
            var barras = new BarrasEnergia { CustomMinimumSize = new Vector2(270, 7) };
            AddChild(barras);
            _barras.Add(barras);
        }
        // La ficha, enmarcada, con sitio a la derecha para el dibujo del ciclista.
        var marco = new PanelContainer();
        marco.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.12f, 0.13f, 0.16f), BorderColor = new Color(1, 1, 1, 0.25f),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            ContentMarginLeft = 8, ContentMarginRight = 6, ContentMarginTop = 4, ContentMarginBottom = 4,
        });
        AddChild(marco);
        var dentro = new HBoxContainer();
        marco.AddChild(dentro);
        _ficha = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true };
        _ficha.AddThemeFontSizeOverride("font_size", 11);
        dentro.AddChild(_ficha);
        _skin = new HuecoSkin { CustomMinimumSize = new Vector2(52, 62) };
        dentro.AddChild(_skin);

        var ordenes = Fila();
        _ordenes.Add(ConIcono(Boton(ordenes, Txt("orden.libre"), Key.Q), "libre", arriba: true));
        _ordenes.Add(ConIcono(Boton(ordenes, Txt("orden.tirar"), Key.W), "tirar", arriba: true));
        _ordenes.Add(ConIcono(Boton(ordenes, Txt("orden.proteger"), Key.E), "proteger", arriba: true));
        _avituallar.Add(ConIcono(Boton(ordenes, Txt("orden.agua"), Key.F), "agua", arriba: true));
        _avituallar.Add(ConIcono(Boton(ordenes, Txt("orden.geles"), Key.H), "geles", arriba: true));

        var modo = _filaModo = Fila();
        _modo = ConIcono(Boton(modo, "", Key.V), "modo");
        _posicion = ConIcono(Boton(modo, "", Key.C), "sitio");

        var posturas = Fila();
        _posturas.Add(ConIcono(Boton(posturas, Txt("postura.depie"), Key.D), "depie"));
        _posturas.Add(ConIcono(Boton(posturas, Txt("postura.sentado"), Key.S), "sentado"));
        _posturas.Add(ConIcono(Boton(posturas, Txt("postura.acoplado"), Key.A), "acoplado"));

        _transmision = new Transmision { CustomMinimumSize = new Vector2(280, 100) };
        AddChild(_transmision);

        var marchas = Fila();
        _deManual.Add(Boton(marchas, Txt("mandos.pinonArriba"), Key.Up));
        _deManual.Add(Boton(marchas, Txt("mandos.pinonAbajo"), Key.Down));
        _deManual.Add(Boton(marchas, Txt("mandos.plato"), Key.P));
        _deManual.Add(Boton(marchas, "−", Key.Left));
        _deManual.Add(Boton(marchas, "+", Key.Right));
    }

    private static Button ConIcono(Button boton, string icono, bool arriba = false)
    {
        boton.Icon = Iconos.De(icono);
        if (arriba)
        {
            boton.IconAlignment = HorizontalAlignment.Center;
            boton.VerticalIconAlignment = VerticalAlignment.Top;
            boton.AddThemeFontSizeOverride("font_size", 11);
        }
        return boton;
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
            string donde = p.LlegadaS is not null ? Txt("equipo.meta") : $"g{p.Grupo}";
            _barras[i].Mostrar(p.Motor.EnergiaRestante, p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista));
            _corredores[i].Text = $"{(p == sel ? "►" : "  ")} {i + 1}. {p.Ciclista.Nombre}{(p == peloton.Jugador ? " ★" : "")}  ·  {donde}{(p.Manual ? "  M" : "")}{(p.Viaje != Viaje.Ninguno ? "  " + Txt("equipo.coche") : p.Orden == OrdenEquipo.Proteger ? "  " + Txt("equipo.protege") : p.Tirando ? "  " + Txt("equipo.tira") : "")}";
            _corredores[i].AddThemeColorOverride("font_color", p == sel ? Colors.White : color(p.Dorsal).Lightened(0.5f));
        }

        var a = sel.Ciclista.Atributos;
        bool rival = sel.Mando is null;
        _ficha.Text = $"{sel.Ciclista.Nombre}\n{sel.Equipo}\n" +
            Txt("ficha.datos", Nombre(sel.Papel), sel.Ciclista.Edad, sel.Ciclista.PesoKg) + "\n" +
            Txt("ficha.atributos", a.Escalador, a.Rodador, a.Sprint) + "\n" + Txt("ficha.atributos2", a.Resistencia, a.Habilidad, a.Recuperacion);
        _skin.Mostrar(color(sel.Dorsal));

        for (int i = 0; i < 3; i++)
        {
            _ordenes[i].Disabled = rival || sel == peloton.Jugador;
            _ordenes[i].Modulate = (int)sel.Orden == i ? new Color(1f, 0.75f, 0.2f) : Colors.White;
        }
        _avituallar.ForEach(b => b.Disabled = rival || !peloton.PuedeAvituallar(sel));

        // Como ciclista (o mirando a un rival), los mandos son los de tu corredor.
        var conducido = peloton.ModoEquipo && !rival ? sel : peloton.Jugador;
        _modo.Text = conducido.Manual ? Txt("modo.manual") : Txt("modo.auto");
        _posicion.Text = Txt("modo.sitio", conducido.Colocacion is { } sitio ? Nombre(sitio) : Txt("modo.libre"));

        var postura = conducido.Mando!.Postura;
        Postura[] orden = [Postura.DePie, Postura.Sentado, Postura.Acoplado];
        for (int i = 0; i < 3; i++)
            _posturas[i].Modulate = orden[i] == postura ? new Color(1f, 0.75f, 0.2f) : Colors.White;

        // La transmision es la del corredor que sigues; solo se toca si lo conduces.
        bool activa = sel == conducido && conducido.Manual;
        var controles = activa ? conducido.Mando.Controles : sel.Controles ?? conducido.Mando.Controles;
        _transmision.Mostrar(sel.Ciclista.Bicicleta, controles, activa);
        _deManual.ForEach(b => b.Disabled = !conducido.Manual);
    }
}
