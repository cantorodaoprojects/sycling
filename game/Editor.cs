using Godot;
using Sycling.Core;
using Sycling.Datos;
using static Sycling.Core.Textos;

/// <summary>Editor de equipos, ciclistas y etapas.</summary>
public partial class Editor : Control
{
    public required Func<BaseDatos> Base { get; init; }
    public required string Datos { get; init; }
    public required Action Salir { get; init; }

    private static readonly string[] Atributos =
        ["escalador", "rodador", "sprint", "energia", "resistencia", "habilidad", "recuperacion"];

    private TabContainer _pestanas = null!;
    private Label _aviso = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margen = new MarginContainer();
        margen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var lado in new[] { "left", "right", "top", "bottom" })
            margen.AddThemeConstantOverride("margin_" + lado, 20);
        AddChild(margen);
        var columna = new VBoxContainer();
        margen.AddChild(columna);

        _pestanas = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columna.AddChild(_pestanas);
        _aviso = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };   // antes que las pestanas
        Equipos();
        Ciclistas();
        Etapas();
        Puntos();

        var pie = new HBoxContainer();
        columna.AddChild(pie);
        Boton(pie, Txt("comun.volver"), Salir);
        Confirmar(pie, Txt("ed.restaurar"), () =>
        {
            Hacer(bd => bd.ImportarCarpeta(Datos), Txt("ed.restaurado"));
        });
        pie.AddChild(_aviso);
    }

    // ---- piezas comunes ----

    private static Button Boton(Container padre, string texto, Action accion)
    {
        var boton = new Button { Text = texto };
        boton.Pressed += accion;
        padre.AddChild(boton);
        return boton;
    }

    /// <summary>Boton que hay que pulsar dos veces.</summary>
    private static void Confirmar(Container padre, string texto, Action accion)
    {
        var boton = new Button { Text = texto };
        boton.Pressed += () =>
        {
            if (boton.Text == texto) { boton.Text = Txt("ed.seguro"); return; }
            boton.Text = texto;
            accion();
        };
        boton.MouseExited += () => boton.Text = texto;
        padre.AddChild(boton);
    }

    private bool Hacer(Action<BaseDatos> accion, string bien)
    {
        try
        {
            using var bd = Base();
            accion(bd);
            _aviso.Text = bien;
            return true;
        }
        catch (Exception ex)
        {
            _aviso.Text = ex.GetBaseException().Message;
            return false;
        }
    }

    /// <summary>Pestana con lista a la izquierda y ficha a la derecha.</summary>
    private (ItemList Lista, VBoxContainer Izquierda, GridContainer Ficha, VBoxContainer Derecha) Pestana(string nombre)
    {
        var pagina = new HBoxContainer { Name = nombre };
        pagina.AddThemeConstantOverride("separation", 24);
        _pestanas.AddChild(pagina);
        var izquierda = new VBoxContainer { CustomMinimumSize = new Vector2(340, 0) };
        pagina.AddChild(izquierda);
        var lista = new ItemList { SizeFlagsVertical = SizeFlags.ExpandFill };
        var derecha = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pagina.AddChild(derecha);
        var ficha = new GridContainer { Columns = 4 };
        ficha.AddThemeConstantOverride("h_separation", 14);
        derecha.AddChild(ficha);
        return (lista, izquierda, ficha, derecha);
    }

    private static T Campo<T>(GridContainer ficha, string nombre, T control) where T : Control
    {
        ficha.AddChild(new Label { Text = nombre });
        control.CustomMinimumSize = new Vector2(200, 0);
        ficha.AddChild(control);
        return control;
    }

    private static SpinBox Numero(GridContainer ficha, string nombre, double min, double max, double paso = 1) =>
        Campo(ficha, nombre, new SpinBox { MinValue = min, MaxValue = max, Step = paso });

    // ---- puntos ----

    private void Puntos()
    {
        var pagina = new VBoxContainer { Name = Txt("ed.puntos") };
        _pestanas.AddChild(pagina);
        pagina.AddChild(new Label { Text = Txt("ed.puntosAyuda") });
        var texto = new TextEdit { SizeFlagsVertical = SizeFlags.ExpandFill };
        pagina.AddChild(texto);
        Hacer(bd => texto.Text = bd.TablaPuntos(), _aviso.Text);
        var botones = new HBoxContainer();
        pagina.AddChild(botones);
        Boton(botones, Txt("comun.guardar"), () => Hacer(bd => bd.GuardarTablaPuntos(texto.Text), Txt("ed.puntosGuardados")));
        Confirmar(botones, Txt("ed.puntosPartida"), () =>
        {
            texto.Text = Puntuacion.PorDefecto;
            Hacer(bd => bd.GuardarTablaPuntos(texto.Text), Txt("ed.puntosGuardados"));
        });
    }

    // ---- equipos ----

    private void Equipos()
    {
        var (lista, izquierda, ficha, derecha) = Pestana(Txt("ed.equipos"));
        izquierda.AddChild(lista);
        var nombre = Campo(ficha, Txt("ed.nombre"), new LineEdit());
        var categoria = Campo(ficha, Txt("ed.categoria"), new OptionButton());
        foreach (var c in Enum.GetValues<CategoriaEquipo>()) categoria.AddItem(Textos.Nombre(c));
        var pais = Campo(ficha, Txt("ed.pais"), new OptionButton());
        foreach (var p in Generador.Nacionalidades) pais.AddItem(p);
        var color = Campo(ficha, Txt("ed.color"), new ColorPickerButton { Color = Colors.Orange });
        var color2 = Campo(ficha, Txt("ed.color2"), new ColorPickerButton { Color = Colors.White });
        var maillot = Campo(ficha, Txt("ed.maillot"), new OptionButton());
        foreach (var m in Enum.GetValues<Maillot>()) maillot.AddItem(Textos.Nombre(m));
        IReadOnlyList<FichaEquipo> equipos = [];
        string? actual = null;

        void Rellenar()
        {
            Hacer(bd => equipos = bd.Equipos(), _aviso.Text);
            lista.Clear();
            foreach (var e in equipos) lista.AddItem($"{e.Nombre}  ({Textos.Nombre(e.Categoria)})");
        }
        void Nuevo()
        {
            actual = null;
            nombre.Text = "";
            lista.DeselectAll();
        }
        lista.ItemSelected += i =>
        {
            var e = equipos[(int)i];
            (actual, nombre.Text, color.Color, color2.Color) = (e.Nombre, e.Nombre, new Color(e.Color), new Color(e.Color2));
            (categoria.Selected, maillot.Selected) = ((int)e.Categoria, (int)e.Maillot);
            pais.Selected = Generador.Nacionalidades.ToList().IndexOf(e.Pais);
        };

        var botones = new HBoxContainer();
        derecha.AddChild(botones);
        Boton(botones, Txt("ed.nuevo"), Nuevo);
        Boton(botones, Txt("comun.guardar"), () =>
        {
            var ficha = new FichaEquipo(nombre.Text, "#" + color.Color.ToHtml(false), "#" + color2.Color.ToHtml(false),
                (Maillot)Math.Max(0, maillot.Selected), (CategoriaEquipo)Math.Max(0, categoria.Selected),
                Generador.Nacionalidades[Math.Max(0, pais.Selected)]);
            if (Hacer(bd => bd.GuardarEquipo(actual, ficha), Txt("ed.equipoGuardado")))
            { Rellenar(); Nuevo(); }
        });
        Confirmar(botones, Txt("ed.borrarEquipo"), () =>
        {
            if (actual is not null && Hacer(bd => bd.BorrarEquipo(actual), Txt("ed.equipoBorrado"))) { Rellenar(); Nuevo(); }
        });
        lista.VisibilityChanged += () => { if (lista.IsVisibleInTree()) Rellenar(); };
        Rellenar();
    }

    // ---- ciclistas ----

    private void Ciclistas()
    {
        var (lista, izquierda, ficha, derecha) = Pestana(Txt("ed.ciclistas"));
        var filtro = new OptionButton();
        izquierda.AddChild(filtro);
        izquierda.AddChild(lista);
        var nombre = Campo(ficha, Txt("ed.nombre"), new LineEdit());
        var equipo = Campo(ficha, Txt("ed.equipo"), new OptionButton());
        var peso = Numero(ficha, Txt("ed.peso"), 40, 120);
        var forma = Numero(ficha, Txt("ed.forma"), 0, 100);
        var temperatura = Numero(ficha, Txt("ed.tempIdeal"), -10, 50);
        var nacionalidad = Campo(ficha, Txt("ed.nacionalidad"), new OptionButton());
        foreach (var p in Generador.Nacionalidades) nacionalidad.AddItem(p);
        var edad = Numero(ficha, Txt("ed.edad"), 17, 45);
        var potencial = Numero(ficha, Txt("ed.potencial"), 1, 10);
        var altura = Numero(ficha, Txt("ed.altura"), 150, 210);
        var piel = Numero(ficha, Txt("ed.piel"), 1, 4);
        var pelo = Numero(ficha, Txt("ed.pelo"), 1, 3);
        var vello = Campo(ficha, Txt("ed.vello"), new OptionButton());
        foreach (var v in Enum.GetValues<VelloFacial>()) vello.AddItem(Textos.Nombre(v));
        var atributos = Atributos.Select(a => Numero(ficha, Txt("atributo." + a), 0, 100)).ToArray();

        IReadOnlyList<Corredor> corredores = [];
        var visibles = new List<Corredor>();
        List<string> equipos = [];
        Corredor? actual = null;

        void Mostrar(Ciclista c)
        {
            nombre.Text = c.Nombre;
            (peso.Value, forma.Value, temperatura.Value) = (c.PesoKg, c.Forma, c.TemperaturaIdeal);
            (edad.Value, potencial.Value, altura.Value, piel.Value, pelo.Value) = (c.Edad, c.Potencial, c.AlturaCm, c.Piel, c.Pelo);
            vello.Selected = (int)c.Vello;
            nacionalidad.Selected = Generador.Nacionalidades.ToList().IndexOf(c.Nacionalidad);
            var a = c.Atributos;
            int[] valores = [a.Escalador, a.Rodador, a.Sprint, a.Energia, a.Resistencia, a.Habilidad, a.Recuperacion];
            for (int i = 0; i < valores.Length; i++) atributos[i].Value = valores[i];
        }
        void Listar()
        {
            lista.Clear();
            visibles.Clear();
            foreach (var c in corredores.Where(c => filtro.Selected <= 0 || c.Equipo == equipos[filtro.Selected - 1]))
            {
                visibles.Add(c);
                lista.AddItem($"{c.Dorsal}  {c.Ciclista.Nombre}  ({c.Equipo})");
            }
        }
        void Nuevo()
        {
            actual = null;
            lista.DeselectAll();
            Mostrar(new Ciclista
            {
                Nombre = "", PesoKg = 68,
                Atributos = new Atributos { Escalador = 60, Rodador = 60, Sprint = 60, Energia = 60, Resistencia = 60, Habilidad = 60, Recuperacion = 60 },
                Bicicleta = Bici(),
            });
        }
        void Rellenar()
        {
            Hacer(bd => { equipos = bd.Equipos().Select(e => e.Nombre).ToList(); corredores = bd.Corredores(); }, _aviso.Text);
            filtro.Clear();
            filtro.AddItem(Txt("ed.todos"));
            equipo.Clear();
            equipos.ForEach(e => { filtro.AddItem(e); equipo.AddItem(e); });
            Listar();
        }

        filtro.ItemSelected += _ => Listar();
        lista.ItemSelected += i =>
        {
            actual = visibles[(int)i];
            equipo.Selected = equipos.IndexOf(actual.Equipo);
            Mostrar(actual.Ciclista);
        };

        var botones = new HBoxContainer();
        derecha.AddChild(botones);
        Boton(botones, Txt("ed.nuevo"), Nuevo);
        Boton(botones, Txt("comun.guardar"), () =>
        {
            var ciclista = new Ciclista
            {
                Nombre = nombre.Text.Trim(),
                PesoKg = peso.Value,
                Forma = (int)forma.Value,
                TemperaturaIdeal = temperatura.Value,
                Nacionalidad = Generador.Nacionalidades[Math.Max(0, nacionalidad.Selected)],
                Edad = (int)edad.Value, Potencial = (int)potencial.Value, AlturaCm = (int)altura.Value,
                Piel = (int)piel.Value, Pelo = (int)pelo.Value, Vello = (VelloFacial)Math.Max(0, vello.Selected),
                Bicicleta = actual?.Ciclista.Bicicleta ?? Bici(),
                Atributos = new Atributos
                {
                    Escalador = (int)atributos[0].Value, Rodador = (int)atributos[1].Value, Sprint = (int)atributos[2].Value,
                    Energia = (int)atributos[3].Value, Resistencia = (int)atributos[4].Value,
                    Habilidad = (int)atributos[5].Value, Recuperacion = (int)atributos[6].Value,
                },
            };
            string suyo = equipo.Selected >= 0 ? equipos[equipo.Selected] : "";
            if (Hacer(bd => bd.GuardarCiclista(actual?.Dorsal, suyo, ciclista), Txt("ed.corredorGuardado")))
            { Rellenar(); Nuevo(); }
        });
        Confirmar(botones, Txt("comun.borrar"), () =>
        {
            if (actual is not null && Hacer(bd => bd.BorrarCiclista(actual.Dorsal), Txt("ed.corredorBorrado"))) { Rellenar(); Nuevo(); }
        });
        lista.VisibilityChanged += () => { if (lista.IsVisibleInTree()) Rellenar(); };
        Rellenar();
        Nuevo();
    }

    private static Bicicleta Bici() => new()
    {
        PesoKg = 7.5, Platos = [38, 54], Pinones = [10, 11, 12, 13, 14, 15, 17, 19, 21, 24, 27, 30],
    };

    // ---- etapas ----

    private void Etapas()
    {
        var (lista, izquierda, ficha, derecha) = Pestana(Txt("ed.etapas"));
        izquierda.AddChild(lista);
        var nombre = Campo(ficha, Txt("ed.nombre"), new LineEdit());
        var tipo = Campo(ficha, Txt("ed.tipo"), new OptionButton());
        foreach (var t in new[] { Txt("ed.enLinea"), Txt("ed.cronoInd"), Txt("ed.cronoEq") }) tipo.AddItem(t);
        var region = Campo(ficha, Txt("ed.region"), new LineEdit());
        var mes = Numero(ficha, Txt("ed.mes"), 1, 12);
        var temperatura = Numero(ficha, Txt("ed.temperatura"), -10, 50);
        var viento = Numero(ficha, Txt("ed.viento"), 0, 150);
        var direccion = Numero(ficha, Txt("ed.vieneDe"), 0, 359);
        var altitud = Numero(ficha, Txt("ed.altitud"), -500, 6000);
        derecha.AddChild(new Label { Text = Txt("ed.segmentos") });
        var segmentos = new TextEdit { SizeFlagsVertical = SizeFlags.ExpandFill };
        derecha.AddChild(segmentos);
        derecha.AddChild(new Label { Text = Txt("ed.metas") });
        var metas = new TextEdit { CustomMinimumSize = new Vector2(0, 90) };
        derecha.AddChild(metas);

        IReadOnlyList<(string Clave, Etapa Etapa)> etapas = [];
        string? actual = null;

        void Rellenar()
        {
            Hacer(bd => etapas = bd.EtapasConClave(), _aviso.Text);
            lista.Clear();
            foreach (var e in etapas) lista.AddItem(e.Etapa.Nombre);
        }
        void Nuevo()
        {
            actual = null;
            lista.DeselectAll();
            (nombre.Text, region.Text) = ("", "");
            tipo.Selected = 0;
            (mes.Value, temperatura.Value, viento.Value, direccion.Value, altitud.Value) = (6, 20, 10, 0, 500);
            segmentos.Text = "10; 0; 90; 3\n5; 6; 45; 2\n5; -5; 90; 2";
            metas.Text = "";
        }
        lista.ItemSelected += i =>
        {
            var (clave, e) = etapas[(int)i];
            actual = clave;
            (nombre.Text, region.Text) = (e.Nombre, e.Region);
            tipo.Selected = (int)e.Tipo;
            (mes.Value, temperatura.Value) = (e.Mes, e.Temperatura);
            (viento.Value, direccion.Value, altitud.Value) = (e.Viento.Velocidad, e.Viento.Direccion, e.Puntos[0].Altitud);
            segmentos.Text = Segmentos.DeEtapa(e);
            metas.Text = Sycling.Core.Metas.ATexto(e.Metas ?? []);
        };

        var botones = new HBoxContainer();
        derecha.AddChild(botones);
        Boton(botones, Txt("ed.nueva"), Nuevo);
        Boton(botones, Txt("comun.guardar"), () =>
        {
            bool bien = Hacer(bd =>
            {
                if (nombre.Text.Trim() == "") throw new DatosInvalidosException(Txt("ed.faltaNombre"));
                bd.GuardarEtapa(actual ?? $"propia-{DateTime.Now:yyyyMMdd-HHmmss}", new Etapa
                {
                    Nombre = nombre.Text.Trim(), Tipo = (TipoEtapa)Math.Max(0, tipo.Selected), Region = region.Text, Mes = (int)mes.Value, Temperatura = temperatura.Value,
                    Viento = new Viento { Velocidad = viento.Value, Direccion = direccion.Value },
                    Puntos = Segmentos.APuntos(segmentos.Text, altitud.Value),
                    Metas = Sycling.Core.Metas.DeTexto(metas.Text),
                });
            }, Txt("ed.etapaGuardada"));
            if (bien) { Rellenar(); Nuevo(); }
        });
        Confirmar(botones, Txt("comun.borrar"), () =>
        {
            if (actual is not null && Hacer(bd => bd.BorrarEtapa(actual), Txt("ed.etapaBorrada"))) { Rellenar(); Nuevo(); }
        });

        var dialogo = new FileDialog
        {
            FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem,
            Filters = ["*.json ; Etapas"], UseNativeDialog = true,
        };
        AddChild(dialogo);
        dialogo.FileSelected += ruta =>
        {
            if (Hacer(bd => bd.ImportarEtapa(System.IO.Path.GetFileNameWithoutExtension(ruta), File.ReadAllText(ruta)), Txt("ed.etapaImportada")))
            { Rellenar(); Nuevo(); }
        };
        Boton(botones, Txt("ed.importar"), () => dialogo.PopupCentered(new Vector2I(800, 500)));
        Rellenar();
        Nuevo();
    }
}
