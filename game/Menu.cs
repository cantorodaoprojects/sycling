using Godot;
using Sycling.Core;
using Sycling.Datos;

/// <summary>Pantalla de inicio: menu, seleccion de carrera y opciones.</summary>
public partial class Menu : Control
{
    private static readonly Vector2I[] Resoluciones = [new(1366, 768), new(1600, 900), new(1920, 1080)];

    private readonly ConfigFile _opciones = new();
    private readonly AudioStreamPlayer _musica = new();
    private Control? _pantalla;
    private IReadOnlyList<Etapa> _etapas = [];
    private IReadOnlyList<Corredor> _corredores = [];
    private string _error = "";

    private static string Datos => OS.HasFeature("editor")
        ? ProjectSettings.GlobalizePath("res://").PathJoin("../data")
        : OS.GetExecutablePath().GetBaseDir().PathJoin("data");

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_musica);
        _opciones.Load("user://opciones.cfg");   // si no existe, quedan los valores por defecto
        AplicarPantalla();
        AplicarMusica();
        try
        {
            using var bd = new BaseDatos(ProjectSettings.GlobalizePath("user://sycling.db"));
            bd.ImportarCarpeta(Datos);   // hasta que haya editor, mandan los ficheros de data/
            _etapas = bd.Etapas();
            _corredores = bd.Corredores();
        }
        catch (Exception ex)
        {
            _error = ex.GetBaseException().Message;
            GD.PushError(ex.ToString());
        }
        Principal();
    }

    private VBoxContainer Nueva(string titulo)
    {
        _pantalla?.QueueFree();
        var centro = new CenterContainer();
        centro.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var columna = new VBoxContainer { CustomMinimumSize = new Vector2(420, 0) };
        columna.AddThemeConstantOverride("separation", 10);
        centro.AddChild(columna);
        AddChild(centro);
        _pantalla = centro;
        columna.AddChild(Texto(titulo, 36));
        return columna;
    }

    private static Label Texto(string texto, int tamano)
    {
        var etiqueta = new Label { Text = texto, HorizontalAlignment = HorizontalAlignment.Center };
        etiqueta.AddThemeFontSizeOverride("font_size", tamano);
        return etiqueta;
    }

    private static Button Boton(Container padre, string texto, Action? accion)
    {
        var boton = new Button { Text = texto, Disabled = accion is null, CustomMinimumSize = new Vector2(0, 44) };
        if (accion is not null) boton.Pressed += accion;
        padre.AddChild(boton);
        return boton;
    }

    private void Principal()
    {
        var c = Nueva("SYCLING");
        Boton(c, "Nueva carrera profesional (más adelante)", null);
        Boton(c, "Nueva carrera por etapas", _error == "" ? Seleccion : null);
        Boton(c, "Opciones", Opciones);
        Boton(c, "Salir", () => GetTree().Quit());
        if (_error != "") c.AddChild(Texto($"No se han podido cargar los datos:\n{_error}", 16));
    }

    private void Seleccion()
    {
        var c = Nueva("Carrera por etapas");
        c.AddChild(Texto("Etapas", 20));
        var casillas = _etapas.Select(e =>
        {
            var casilla = new CheckBox { Text = e.Nombre, ButtonPressed = true };
            c.AddChild(casilla);
            return casilla;
        }).ToList();

        var equipos = _corredores.Select(x => x.Equipo).Distinct().ToList();
        c.AddChild(Texto("Tu equipo y tu corredor", 20));
        var equipo = new OptionButton();
        var corredor = new OptionButton();
        equipos.ForEach(e => equipo.AddItem(e));
        c.AddChild(equipo);
        c.AddChild(corredor);

        List<Corredor> Plantilla() => _corredores.Where(x => x.Equipo == equipos[equipo.Selected]).ToList();
        void Rellenar()
        {
            corredor.Clear();
            foreach (var x in Plantilla())
            {
                var a = x.Ciclista.Atributos;
                corredor.AddItem($"{x.Dorsal}  {x.Ciclista.Nombre}  (esc {a.Escalador}, rod {a.Rodador}, spr {a.Sprint})");
            }
        }
        equipo.ItemSelected += _ => Rellenar();
        Rellenar();

        c.AddChild(Texto("Dificultad", 20));
        var dificultad = new OptionButton();
        foreach (var nombre in new[] { "Fácil", "Normal", "Difícil" }) dificultad.AddItem(nombre);
        dificultad.Selected = 1;
        c.AddChild(dificultad);

        var aviso = Texto("", 16);
        Boton(c, "Empezar", () =>
        {
            var elegidas = _etapas.Where((_, i) => casillas[i].ButtonPressed).ToList();
            if (elegidas.Count == 0) aviso.Text = "Elige al menos una etapa.";
            else Correr(elegidas, Plantilla()[corredor.Selected].Dorsal, (Dificultad)dificultad.Selected);
        });
        Boton(c, "Volver", Principal);
        c.AddChild(aviso);
    }

    private void Correr(IReadOnlyList<Etapa> etapas, int dorsal, Dificultad dificultad)
    {
        _pantalla?.QueueFree();
        _pantalla = new Principal { Etapas = etapas, Corredores = _corredores, Dorsal = dorsal, Dificultad = dificultad, Salir = Principal };
        AddChild(_pantalla);
    }

    private void Opciones()
    {
        var c = Nueva("Opciones");
        c.AddChild(Texto("Resolución", 20));
        var resolucion = new OptionButton();
        foreach (var r in Resoluciones) resolucion.AddItem($"{r.X} x {r.Y}");
        resolucion.AddItem("Pantalla completa");
        resolucion.Selected = Elegida;
        resolucion.ItemSelected += i => { Guardar("resolucion", (int)i); AplicarPantalla(); };
        c.AddChild(resolucion);

        var musica = new CheckBox { Text = "Música", ButtonPressed = ConMusica };
        musica.Toggled += activa => { Guardar("musica", activa); AplicarMusica(); };
        c.AddChild(musica);
        c.AddChild(Texto("Pon un fichero .ogg en data/musica para oírlo.", 14));

        Boton(c, "Gestionar base de datos (versión 0.3)", null);
        Boton(c, "Volver", Principal);
    }

    private int Elegida => Math.Clamp(_opciones.GetValue("juego", "resolucion", 0).AsInt32(), 0, Resoluciones.Length);
    private bool ConMusica => _opciones.GetValue("juego", "musica", true).AsBool();

    private void Guardar(string clave, Variant valor)
    {
        _opciones.SetValue("juego", clave, valor);
        _opciones.Save("user://opciones.cfg");
    }

    private void AplicarPantalla()
    {
        var ventana = GetWindow();
        if (Elegida == Resoluciones.Length)
        {
            ventana.Mode = Window.ModeEnum.Fullscreen;
            return;
        }
        ventana.Mode = Window.ModeEnum.Windowed;
        ventana.Size = Resoluciones[Elegida];
        ventana.MoveToCenter();
    }

    private void AplicarMusica()
    {
        _musica.Stop();
        var carpeta = Datos.PathJoin("musica");
        if (!ConMusica || !Directory.Exists(carpeta)) return;
        var fichero = Directory.GetFiles(carpeta, "*.ogg").Order().FirstOrDefault();
        if (fichero is null) return;
        var pista = AudioStreamOggVorbis.LoadFromFile(fichero);
        pista.Loop = true;
        _musica.Stream = pista;
        _musica.Play();
    }
}
