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
    private IReadOnlyList<Corredor> _corredores = [];
    private string _error = "";

    private static BaseDatos Base() => new(ProjectSettings.GlobalizePath("user://sycling.db"));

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
            using var bd = Base();
            bd.ImportarSiVacia(Datos);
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
        Boton(c, "Carreras (calendario)", _error == "" ? Calendario : null);
        Boton(c, "Opciones", Opciones);
        Boton(c, "Salir", () => GetTree().Quit());
        if (_error != "") c.AddChild(Texto($"No se han podido cargar los datos:\n{_error}", 16));
    }

    private static readonly string[] Meses =
        ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];

    private static readonly string[] Tipos = ["Todas", "Un día", "Vueltas", "Grandes vueltas"];
    private int _tipo;

    private static int TipoDe(CarreraGuardada c) => c.Etapas.Count switch { 1 => 1, >= 15 => 3, _ => 2 };

    private void Calendario()
    {
        var c = Nueva("Calendario");
        var filtro = new OptionButton();
        foreach (var t in Tipos) filtro.AddItem(t);
        filtro.Selected = _tipo;
        filtro.ItemSelected += i => { _tipo = (int)i; Calendario(); };
        c.AddChild(filtro);

        // La lista se desplaza: habra muchas carreras.
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 420) };
        var lista = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(lista);
        c.AddChild(scroll);
        using (var bd = Base())
            foreach (var carrera in bd.Calendario().Where(x => _tipo == 0 || TipoDe(x) == _tipo))
            {
                string dias = carrera.Etapas.Count == 1 ? "1 día" : $"{carrera.Etapas.Count} etapas";
                Boton(lista, $"{carrera.Dia} {Meses[carrera.Mes - 1]}  ·  {carrera.Nombre}  ·  {dias}  ·  nivel {carrera.Nivel}",
                    () => Seleccion(carrera));
            }
        if (lista.GetChildCount() == 0) lista.AddChild(Texto("No hay carreras de este tipo.", 16));
        Boton(c, "Crear carrera", CrearCarrera);
        Boton(c, "Volver", Principal);
    }

    private void CrearCarrera()
    {
        var c = Nueva("Nueva carrera");
        var nombre = new LineEdit { PlaceholderText = "Nombre de la carrera" };
        c.AddChild(nombre);

        var fecha = new HBoxContainer();
        fecha.AddChild(Texto("Fecha de salida", 16));
        var dia = new SpinBox { MinValue = 1, MaxValue = 31, Value = 1 };
        var mes = new OptionButton();
        foreach (var m in Meses) mes.AddItem(m);
        fecha.AddChild(dia);
        fecha.AddChild(mes);
        c.AddChild(fecha);
        var nivel = new OptionButton();
        foreach (var n in new[] { "Nivel 1: ProTour, 180 corredores", "Nivel 2: 112 corredores", "Nivel 3: continental, 72 corredores" })
            nivel.AddItem(n);
        nivel.Selected = 2;
        c.AddChild(nivel);

        c.AddChild(Texto("Pulsa las etapas en el orden en que se corren", 14));
        var elegidas = new List<(string Clave, Etapa Etapa)>();
        var lista = Texto("(ninguna)", 16);
        void Listar() => lista.Text = elegidas.Count == 0 ? "(ninguna)"
            : string.Join("\n", elegidas.Select((e, i) => $"{i + 1}. {e.Etapa.Nombre}"));
        using (var bd = Base())
            foreach (var etapa in bd.EtapasConClave())
                Boton(c, "+ " + etapa.Etapa.Nombre, () => { elegidas.Add(etapa); Listar(); });
        c.AddChild(lista);
        Boton(c, "Vaciar la lista", () => { elegidas.Clear(); Listar(); });

        var aviso = Texto("", 16);
        Boton(c, "Guardar", () =>
        {
            try
            {
                using var bd = Base();
                string titulo = nombre.Text.Trim();
                if (bd.Carreras().Contains(titulo)) { aviso.Text = "Ya hay una carrera con ese nombre."; return; }
                bd.GuardarCarrera(titulo, mes.Selected + 1, (int)dia.Value, elegidas.Select(e => e.Clave).ToList(), nivel.Selected + 1);
                Calendario();
            }
            catch (DatosInvalidosException ex) { aviso.Text = ex.Message; }
        });
        Boton(c, "Volver", Calendario);
        c.AddChild(aviso);
    }

    private void Seleccion(CarreraGuardada carrera)
    {
        var c = Nueva(carrera.Nombre);
        var (_, _, plazas) = Convocatoria.Reglas(carrera.Nivel);
        var columnas = new HBoxContainer();
        columnas.AddThemeConstantOverride("separation", 30);
        c.AddChild(columnas);
        var izquierda = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) };
        var derecha = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) };
        columnas.AddChild(izquierda);
        columnas.AddChild(derecha);

        var equipos = _corredores.Select(x => x.Equipo).Distinct().ToList();
        var equipo = new OptionButton();
        equipos.ForEach(e => equipo.AddItem($"{e}  ({_corredores.First(x => x.Equipo == e).Categoria})"));
        izquierda.AddChild(equipo);
        var cuenta = Texto("", 14);
        izquierda.AddChild(cuenta);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 430) };
        var lista = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(lista);
        izquierda.AddChild(scroll);

        derecha.AddChild(Texto(string.Join("\n", carrera.Etapas.Take(8).Select(e => e.Nombre)) +
            (carrera.Etapas.Count > 8 ? $"\ny {carrera.Etapas.Count - 8} más" : ""), 14));
        derecha.AddChild(Texto("Tu corredor", 16));
        var mio = new OptionButton();
        derecha.AddChild(mio);
        derecha.AddChild(Texto("Cómo quieres correr", 16));
        var modo = new OptionButton();
        modo.AddItem("Como ciclista: a tu equipo, solo órdenes");
        modo.AddItem("Como equipo: manejas a todos");
        derecha.AddChild(modo);
        derecha.AddChild(Texto("Dificultad", 16));
        var dificultad = new OptionButton();
        foreach (var nombre in new[] { "Fácil", "Normal", "Difícil" }) dificultad.AddItem(nombre);
        dificultad.Selected = 1;
        derecha.AddChild(dificultad);

        var plantilla = new List<Corredor>();
        var casillas = new List<CheckBox>();
        var convocados = new List<Corredor>();
        Button? empezar = null;
        int necesarios = 0;

        void Contar()
        {
            int antes = mio.Selected >= 0 && mio.Selected < convocados.Count ? convocados[mio.Selected].Dorsal : -1;
            convocados = plantilla.Where((_, i) => casillas[i].ButtonPressed).ToList();
            mio.Clear();
            convocados.ForEach(x => mio.AddItem(x.Ciclista.Nombre));
            if (convocados.Count > 0) mio.Selected = Math.Max(0, convocados.FindIndex(x => x.Dorsal == antes));
            cuenta.Text = $"Convocados: {convocados.Count} de {necesarios}";
            if (empezar is not null) empezar.Disabled = convocados.Count != necesarios || necesarios == 0;
        }
        void Rellenar()
        {
            plantilla = _corredores.Where(x => x.Equipo == equipos[equipo.Selected]).ToList();
            necesarios = Math.Min(plazas, plantilla.Count);
            var sugeridos = Convocatoria.Sugerida(plantilla, necesarios);
            foreach (var hijo in lista.GetChildren()) hijo.QueueFree();
            casillas.Clear();
            foreach (var x in plantilla)
            {
                var a = x.Ciclista.Atributos;
                var casilla = new CheckBox
                {
                    Text = $"{x.Ciclista.Nombre}  {x.Ciclista.Nacionalidad} {x.Ciclista.Edad}  ·  esc {a.Escalador} rod {a.Rodador} spr {a.Sprint}",
                    ButtonPressed = sugeridos.Contains(x),
                };
                casilla.Toggled += _ => Contar();
                casillas.Add(casilla);
                lista.AddChild(casilla);
            }
            Contar();
        }

        if (equipos.Count > 0)
        {
            empezar = Boton(derecha, "Empezar", () => Correr(carrera, convocados.Select(x => x.Dorsal).ToList(),
                convocados[mio.Selected].Dorsal, (Dificultad)dificultad.Selected, modo.Selected == 1));
            equipo.ItemSelected += _ => Rellenar();
            Rellenar();
        }
        Boton(derecha, "Borrar carrera", () =>
        {
            using (var bd = Base()) bd.BorrarCarrera(carrera.Nombre);
            Calendario();
        });
        Boton(derecha, "Volver", Calendario);
    }

    private void AbrirEditor()
    {
        _pantalla?.QueueFree();
        _pantalla = new Editor
        {
            Base = Base,
            Datos = Datos,
            Salir = () =>
            {
                using (var bd = Base()) _corredores = bd.Corredores();
                Opciones();
            },
        };
        AddChild(_pantalla);
    }

    private void Correr(CarreraGuardada carrera, IReadOnlyCollection<int> mios, int dorsal, Dificultad dificultad, bool modoEquipo)
    {
        _pantalla?.QueueFree();
        var salida = Convocatoria.Carrera(_corredores, mios, carrera.Nivel, System.Environment.TickCount);
        _pantalla = new Principal
        {
            Etapas = carrera.Etapas, Corredores = salida, Dorsal = dorsal, Dificultad = dificultad, ModoEquipo = modoEquipo, Salir = Principal,
        };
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

        Boton(c, "Gestionar base de datos", _error == "" ? AbrirEditor : null);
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
