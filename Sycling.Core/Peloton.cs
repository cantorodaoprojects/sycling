namespace Sycling.Core;

public enum Colocacion { Cabeza, Medio, Cola }

/// <summary>Un ciclista dentro de la carrera.</summary>
public sealed class Participante(int dorsal, string equipo, Ciclista ciclista, Motor motor)
{
    public int Dorsal { get; } = dorsal;
    public string Equipo { get; } = equipo;
    public Ciclista Ciclista { get; } = ciclista;
    public Motor Motor { get; } = motor;
    public Estado Estado => Motor.Estado;
    public double? LlegadaS { get; internal set; }
    public Controles Controles { get; internal set; } = null!;
    public int Grupo { get; internal set; }        // 1 = cabeza de carrera
    public int EnGrupo { get; internal set; }      // cuantos van en su grupo
    public int Carril { get; internal set; }       // 0 = a un borde de la carretera
    public int Ancho { get; internal set; } = 1;   // cuantos caben en paralelo en su grupo
    internal double? RitmoVisto;                   // velocidad que cree que lleva quien tira
    internal double AtaqueS;                       // cuanto lleva viendo un ataque
    internal int Indice;                           // sitio en su grupo al empezar el paso
    internal double AtacaHastaS;                   // mientras dure, va por libre
    public Papel Papel { get; internal set; } = Papel.Gregario;
    public bool Tirando { get; internal set; }     // va en la fila de relevos
    public OrdenEquipo Orden { get; set; }         // lo que le has pedido (tu equipo)
    public Viaje Viaje { get; internal set; }      // recado al coche
    public bool LlevaAgua { get; internal set; }
    public bool LlevaGeles { get; internal set; }
    internal int SiguienteMeta;
    internal double ViajeS, ProximaAguaS, ProximoGelS;

    // Solo para los de tu equipo: lo que les ordenas.
    public Mando? Mando { get; internal set; }
    public bool Manual { get; internal set; }                 // manual = mandan sus controles (relevos)
    public Colocacion? Colocacion { get; internal set; }      // sin valor: decide la IA
}

/// <summary>
/// Todos los corredores en carretera. Los rivales llevan un ritmo sencillo
/// (la IA de verdad llegara despues).
/// </summary>
public sealed partial class Peloton
{
    private const double CorteM = 25;     // hueco a partir del cual es otro grupo

    private readonly List<Participante> _todos = [];

    /// <summary>Contra el reloj: sin ataques ni avituallamiento, a ritmo fijo y con bici de crono.</summary>
    public bool Contrarreloj { get; init; }
    private readonly IA _ia;
    private double _proximaDecisionS = 10;
    public int Ataques { get; private set; }        // ataques de los rivales
    public IReadOnlyList<Participante> Participantes => _todos;
    public Participante Jugador { get; }
    public double TiempoS { get; private set; }

    public IReadOnlyList<Meta> Metas { get; }
    private readonly List<int>[] _pasos;
    /// <summary>Dorsales en el orden en que han pasado por cada marca.</summary>
    public IReadOnlyList<IReadOnlyList<int>> Pasos => _pasos;
    public double LongitudM => Jugador.Motor.LongitudM;

    /// <summary>Tus seis corredores, por dorsal.</summary>
    public IReadOnlyList<Participante> Equipo { get; }

    public Colocacion Colocacion
    {
        get => Jugador.Colocacion ?? Colocacion.Medio;
        set => Jugador.Colocacion = value;
    }
    public bool DaRelevos { get => Jugador.Manual; set => Jugador.Manual = value; }

    /// <summary>Pasa de automatico a manual, o al reves. En manual conserva la marcha que llevaba.</summary>
    public void CambiarModo(Participante p)
    {
        if (p.Mando is null || !ModoEquipo && p != Jugador) return;
        if (!p.Manual && p.Controles is { } actual) p.Mando.Adoptar(actual.Plato, actual.Pinon);
        p.Manual = !p.Manual;
    }

    /// <summary>Cabeza, medio, cola. Los companeros pueden volver a dejarlo en manos de la IA.</summary>
    public void CambiarColocacion(Participante p)
    {
        if (p.Mando is null || !ModoEquipo && p != Jugador) return;
        p.Colocacion = p.Colocacion switch
        {
            null => Colocacion.Cabeza,
            Colocacion.Cabeza => Colocacion.Medio,
            Colocacion.Medio => Colocacion.Cola,
            _ => p == Jugador ? Colocacion.Cabeza : null,
        };
    }

    public Peloton(Etapa etapa, IEnumerable<(int Dorsal, string Equipo, Ciclista Ciclista)> corredores, int dorsalJugador,
        Dificultad dificultad = Dificultad.Normal, int semilla = 1)
    {
        _ia = new IA(dificultad, semilla);
        Metas = Sycling.Core.Metas.De(etapa);
        _pasos = Metas.Select(_ => new List<int>()).ToArray();
        foreach (var (dorsal, equipo, c) in corredores)
        {
            // Salida agrupada: cada uno unos metros mas adelante o atras.
            var motor = new Motor(etapa, c, (dorsal * 17 % 48) * 0.8);
            _todos.Add(new Participante(dorsal, equipo, c, motor));
        }
        Jugador = _todos.Single(p => p.Dorsal == dorsalJugador);
        IA.RepartirPapeles(_todos);
        Equipo = _todos.Where(p => p.Equipo == Jugador.Equipo).OrderBy(p => p.Dorsal).ToList();
        foreach (var p in Equipo) p.Mando = new Mando(p.Ciclista.Bicicleta);
        Jugador.Colocacion = Colocacion.Medio;
        Agrupar();
    }

    /// <summary>Orden en carrera: primero los llegados, por tiempo; luego por distancia.</summary>
    public IEnumerable<Participante> Clasificacion() =>
        _todos.OrderBy(p => p.LlegadaS ?? double.MaxValue).ThenByDescending(p => p.Estado.DistanciaM);

    public void Paso(Controles jugador, double dt = Fisica.PasoS)
    {
        var grupos = Agrupar();
        bool decidir = TiempoS >= _proximaDecisionS;
        if (decidir && !Contrarreloj)
        {
            _proximaDecisionS += 10;
            AvituallarRivales();
        }

        foreach (var grupo in grupos)
        {
            var equiposDelante = grupos.Where(g => g[0].Grupo < grupo[0].Grupo)
                .SelectMany(g => g).Select(p => p.Equipo).ToHashSet();
            // Los que pueden tirar: ni tus corredores con ordenes ni los que van atacando.
            var libres = Contrarreloj
                // Todo el equipo releva, menos quien lleves tu a mano.
                ? grupo.Where(p => !p.Manual && IA.Reserva(p) > 0.1).OrderBy(p => p.Dorsal).ToList()
                : grupo.Where(p => p != Jugador && !p.Manual && p.Colocacion is null
                && p.AtacaHastaS <= TiempoS && p.Viaje == Viaje.Ninguno && p.Orden == OrdenEquipo.Libre).ToList();
            var fila = Contrarreloj ? Rotar(libres)
                : Tactica.Relevos(grupo, libres, equiposDelante,
                    LongitudM - grupo[0].Estado.DistanciaM, _ia.Dificultad, TiempoS);
            // Tus corredores mandados a tirar se ponen los primeros.
            if (!Contrarreloj) fila.InsertRange(0, grupo.Where(p => p.Orden == OrdenEquipo.Tirar && !p.Manual
                && p.Viaje == Viaje.Ninguno && p != Jugador));
            var tirador = fila.Count > 0 ? fila[0] : grupo[0];
            double faltan = LongitudM - grupo[0].Estado.DistanciaM;
            if (decidir && !Contrarreloj && _ia.Atacante(grupo, Jugador, faltan) is { } nuevo)
            {
                nuevo.AtacaHastaS = TiempoS + _ia.DuracionAtaque();
                Ataques++;
            }

            // Los sitios se cuentan desde quien tira, o desde tu corredor en manual si va delante.
            var mandado = grupo.Where(p => p.Manual && p.Estado.DistanciaM > tirador.Estado.DistanciaM)
                .MaxBy(p => p.Estado.DistanciaM);
            // Hay ataque si ese ademas va claramente mas rapido, o si ataca un rival.
            var atacante = mandado is not null && mandado.Estado.VelocidadMs > tirador.Estado.VelocidadMs + 0.8
                ? mandado
                : grupo.Where(p => p.AtacaHastaS > TiempoS && !p.Manual).MaxBy(p => p.Estado.DistanciaM);
            var referencia = mandado is not null && atacante != mandado ? mandado : tirador;

            var sitios = Ordenar(grupo, referencia, fila, faltan);
            var enFila = fila.ToHashSet();
            foreach (var p in grupo) p.Tirando = grupo.Count > 1 && (enFila.Contains(p) || p == mandado);
            // Los grupos cortados aprietan para volver.
            double caza = grupo[0].Grupo > 1 ? _ia.Caza : 1;

            foreach (var p in grupo)
            {
                bool esprinta = !Contrarreloj && p != Jugador
                    && LongitudM - p.Estado.DistanciaM < _ia.SprintM && IA.Reserva(p) > 0.1;
                var suyos = p == Jugador ? jugador : p.Mando?.Controles;
                var postura = suyos?.Postura ?? Postura.Sentado;
                if (Recado(p, referencia, grupo, dt))
                    continue;
                if (p.Orden == OrdenEquipo.Proteger && p != Jugador && p.Grupo < Jugador.Grupo)
                    Seguir(p, Jugador, grupo, -2, postura, dt, 2.5);   // espera a tu corredor
                else if (suyos is not null && (p.Manual || p == Jugador && grupo.Count == 1 && !Contrarreloj))
                    Mover(p, suyos, new Ayuda(FactorAire(p, grupo)), dt);
                else if (esprinta && p.Orden != OrdenEquipo.Proteger)
                    Lanzarse(p, grupo, 10, dt);
                else if (!Contrarreloj && p != Jugador && !p.Manual && Disputa(p))
                    Lanzarse(p, grupo, 1.5, dt);
                else if (p.AtacaHastaS > TiempoS && p.Orden == OrdenEquipo.Libre)
                    Lanzarse(p, grupo, 1.7, dt);
                else
                {
                    bool sale = atacante is not null && p != Jugador && p != atacante
                        && p.Orden == OrdenEquipo.Libre
                        && _ia.Responde(p, atacante, equiposDelante.Contains(p.Equipo));
                    p.AtaqueS = sale ? p.AtaqueS + dt : 0;
                    sale = sale && p.AtaqueS > _ia.Reaccion(p);
                    if (sale)
                        Seguir(p, atacante!, grupo, 2, postura, dt);
                    else if (p == referencia)
                        Marcar(p, grupo, caza, dt);
                    else
                        Seguir(p, referencia, grupo, sitios[p], postura, dt);
                }
            }
        }
        TiempoS += dt;
        // Quien acaba de pasar por una marca; si varios, primero el mas adelantado.
        foreach (var p in _todos.Where(Paso_).OrderByDescending(p => p.Estado.DistanciaM))
            while (Paso_(p)) _pasos[p.SiguienteMeta++].Add(p.Dorsal);
        foreach (var p in _todos.Where(p => p.LlegadaS is null && p.Motor.Terminada))
            p.LlegadaS = TiempoS;
    }

    private bool Paso_(Participante p) =>
        p.SiguienteMeta < Metas.Count && p.Estado.DistanciaM >= Math.Min(Metas[p.SiguienteMeta].Km * 1000, LongitudM - 0.01);

    /// <summary>Los que disputan una marca cercana: sprinters la volante, escaladores la cima.</summary>
    private bool Disputa(Participante p)
    {
        if (p.SiguienteMeta >= Metas.Count || p.Orden != OrdenEquipo.Libre || IA.Reserva(p) < 0.3) return false;
        var meta = Metas[p.SiguienteMeta];
        double falta = meta.Km * 1000 - p.Estado.DistanciaM;
        return meta.Tipo == TipoMeta.Volante
            ? falta < 250 && p.Papel == Papel.Sprinter
            : falta < 400 && p.Papel is Papel.Escalador or Papel.Lider;
    }

    private List<Participante> Rotar(List<Participante> fila)
    {
        if (fila.Count < 2) return fila;
        int primero = (int)(TiempoS / 30) % fila.Count;
        return fila.Skip(primero).Concat(fila.Take(primero)).ToList();
    }

    /// <summary>Parte de la potencia umbral a la que rueda un rival contra el reloj.</summary>
    private double RitmoCrono(Participante p)
    {
        double pendiente = p.Motor.TramoActual.PendientePct;
        double ritmo = pendiente > 3 ? 1.02 : pendiente < -3 ? 0.7 : 0.95;
        if (LongitudM - p.Estado.DistanciaM < 3000) ritmo += 0.1;
        // En facil se reparten peor las fuerzas.
        return ritmo * _ia.Dificultad switch { Dificultad.Facil => 0.93, Dificultad.Normal => 0.98, _ => 1.0 };
    }

    private List<List<Participante>> Agrupar()
    {
        var grupos = new List<List<Participante>>();
        Participante? anterior = null;
        foreach (var p in _todos.Where(p => !p.Motor.Terminada).OrderByDescending(p => p.Estado.DistanciaM))
        {
            if (anterior is null || anterior.Estado.DistanciaM - p.Estado.DistanciaM > CorteM)
                grupos.Add([]);
            grupos[^1].Add(p);
            anterior = p;
        }
        for (int i = 0; i < grupos.Count; i++)
            for (int j = 0; j < grupos[i].Count; j++)
                (grupos[i][j].Grupo, grupos[i][j].EnGrupo, grupos[i][j].Indice) = (i + 1, grupos[i].Count, j);
        return grupos;
    }

    /// <summary>Cuantos ruedan en paralelo: menos en carreteras estrechas y a mucha velocidad.</summary>
    public static int Ancho(TipoCarretera carretera, double velocidadMs)
    {
        int ancho = carretera switch
        {
            TipoCarretera.Pequena => 3,
            TipoCarretera.Mediana => 5,
            _ => 7,
        };
        if (velocidadMs > 16) return 2;              // bajando rapido, casi en fila
        return velocidadMs > 12 ? Math.Min(ancho, 4) : ancho;
    }

    /// <summary>
    /// Parte de la resistencia del aire que queda. huecoM es la distancia a la rueda
    /// de delante y delante, cuantos corredores le tapan.
    /// </summary>
    public static double Abrigo(double huecoM, int delante, double vientoLateralMs)
    {
        if (delante == 0) return 1;
        double ahorro = delante switch { 1 => 0.30, < 5 => 0.38, < 15 => 0.45, _ => 0.50 };
        double cerca = Math.Clamp((8 - huecoM) / 6, 0, 1);   // entero hasta 2 m, nada a 8 m
        double lateral = 1 - 0.5 * Math.Min(1, vientoLateralMs / 8);
        return 1 - ahorro * cerca * lateral;
    }

    private double FactorAire(Participante p, List<Participante> grupo)
    {
        double d = p.Estado.DistanciaM, hueco = double.MaxValue;
        int delante = 0;
        // El grupo va ordenado de delante atras: basta mirar hacia delante hasta 30 m.
        for (int i = p.Indice - 1; i >= 0; i--)
        {
            double g = grupo[i].Estado.DistanciaM - d;
            if (g <= 0.3) continue;
            if (g > 30) break;
            delante++;
            hueco = Math.Min(hueco, g);
        }
        double bici = Contrarreloj ? 0.85 : 1;   // bici de crono, mas aerodinamica
        return bici * Abrigo(hueco, delante, p.Motor.VientoLateralMs);
    }

    /// <summary>
    /// Reparte los sitios del grupo en filas. Devuelve los metros que cada uno
    /// quiere llevar por detras de quien tira, y le asigna carril.
    /// </summary>
    private Dictionary<Participante, double> Ordenar(List<Participante> grupo, Participante referencia,
        List<Participante> fila, double faltanM)
    {
        // En cabeza, quien tira y detras el resto de la fila, uno a uno.
        var cabeza = fila.Where(p => p != referencia).Prepend(referencia).ToList();
        var enCabeza = cabeza.ToHashSet();
        bool subida = referencia.Motor.TramoActual.PendientePct > 3;
        var interesados = Tactica.Interesados(grupo, subida, faltanM, 3);

        var orden = Tactica.Trenes(grupo.Where(p => !enCabeza.Contains(p) && p.Colocacion is null),
            interesados, faltanM).ToList();
        // Los que tienen sitio ordenado se meten donde toca.
        foreach (var p in grupo.Where(p => !enCabeza.Contains(p) && p.Colocacion is not null).OrderBy(p => p.Dorsal))
        {
            int sitio = p.Colocacion switch
            {
                Colocacion.Cabeza => Math.Min(1, orden.Count),
                Colocacion.Medio => orden.Count / 2,
                _ => orden.Count,
            };
            orden.Insert(sitio, p);
        }

        // Los protectores se colocan justo delante de tu corredor.
        if (orden.Contains(Jugador))
            foreach (var p in orden.Where(p => p.Orden == OrdenEquipo.Proteger && p != Jugador).ToList())
            {
                orden.Remove(p);
                orden.Insert(orden.IndexOf(Jugador), p);
            }

        int ancho = Ancho(referencia.Motor.TramoActual.Carretera, referencia.Estado.VelocidadMs);
        var sitios = new Dictionary<Participante, double>();
        for (int i = 0; i < cabeza.Count; i++)
        {
            (cabeza[i].Carril, cabeza[i].Ancho) = (ancho / 2, ancho);
            sitios[cabeza[i]] = i * 2.0;
        }
        for (int i = 0; i < orden.Count; i++)
        {
            (orden[i].Carril, orden[i].Ancho) = (i % ancho, ancho);
            sitios[orden[i]] = cabeza.Count * 2.0 + i / ancho * 2.2 + orden[i].Dorsal * 53 % 10 * 0.25;
        }
        return sitios;
    }

    /// <summary>Ataque o sprint: va por libre, a tantas veces su potencia umbral.</summary>
    private void Lanzarse(Participante p, List<Participante> grupo, double veces, double dt)
    {
        var t = p.Motor.TramoActual;
        double ftp = Fisiologia.Ftp(p.Ciclista, t.PendientePct, p.Motor.EnergiaRestante);
        // El motor recorta lo que pase de sus fuerzas.
        Mover(p, Automaticos(p, Postura.DePie), new Ayuda(FactorAire(p, grupo), ftp * veces), dt);
    }

    private void Marcar(Participante p, List<Participante> grupo, double caza, double dt)
    {
        var t = p.Motor.TramoActual;
        double ftp = Fisiologia.Ftp(p.Ciclista, t.PendientePct, p.Motor.EnergiaRestante);
        double parte = (t.PendientePct > 3 ? 0.97 : 0.72) * caza;
        if (LongitudM - p.Estado.DistanciaM < 3000) parte *= 1.2;   // final lanzado
        if (Contrarreloj) parte = RitmoCrono(p);
        // Si aun no va delante, aprieta un poco para pasar al frente.
        if (grupo.Max(o => o.Estado.DistanciaM) - p.Estado.DistanciaM > 3) parte *= 1.2;
        var k = Automaticos(p, Postura.Sentado);
        Mover(p, k, new Ayuda(FactorAire(p, grupo), ftp * parte), dt);
    }

    private void Seguir(Participante p, Participante referencia, List<Participante> grupo,
        double hueco, Postura posturaJugador, double dt, double frenar = 0.7)
    {
        double error = referencia.Estado.DistanciaM - hueco - p.Estado.DistanciaM;
        double v = p.Estado.VelocidadMs;
        // Nadie reacciona al instante: tarda entre 1 y 4 segundos en ver un cambio de ritmo.
        double reaccion = 1 + p.Dorsal * 13 % 7 * 0.5;
        double visto = p.RitmoVisto ?? referencia.Estado.VelocidadMs;
        p.RitmoVisto = visto += (referencia.Estado.VelocidadMs - visto) * Math.Min(1, dt / reaccion);
        double deseada = Math.Max(1, visto + Math.Clamp(error * 0.2, -frenar, 1.2));

        var k = Automaticos(p, p == Jugador ? posturaJugador : Postura.Sentado);
        var t = p.Motor.TramoActual;
        double aire = FactorAire(p, grupo);
        double masa = p.Ciclista.PesoKg + p.Ciclista.Bicicleta.PesoKg;
        var condiciones = new Condiciones(masa, t.PendientePct, t.Carretera, k.Postura,
            VientoCaraMs: p.Motor.VientoCaraMs, AltitudM: t.AltitudInicio, FactorAire: aire);
        double fuerza = Fisica.Resistencia(deseada, condiciones) + masa * (deseada - v);
        double potencia = Math.Max(0, fuerza * Math.Max(v, 2) / Fisica.Rendimiento);
        // Perseguir tiene un limite: nadie va a tope solo por no perder la rueda.
        double reserva = p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista);
        double limite = Fisiologia.Ftp(p.Ciclista, t.PendientePct, p.Motor.EnergiaRestante)
            * (reserva > 0.3 ? 1.5 : 1.15);
        Mover(p, k, new Ayuda(aire, Math.Min(potencia, limite), deseada + 1), dt);
    }

    /// <summary>Marcha automatica para una cadencia comoda.</summary>
    private static Controles Automaticos(Participante p, Postura postura)
    {
        var bici = p.Ciclista.Bicicleta;
        var (plato, pinon) = bici.MarchaPara(p.Estado.VelocidadMs, 90);
        return new Controles(plato, pinon, 5, postura);
    }

    private static void Mover(Participante p, Controles k, Ayuda ayuda, double dt)
    {
        p.Controles = k;
        p.Motor.Paso(k, dt, ayuda);
    }
}
