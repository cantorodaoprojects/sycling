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
}

/// <summary>
/// Todos los corredores en carretera. Los rivales llevan un ritmo sencillo
/// (la IA de verdad llegara despues).
/// </summary>
public sealed class Peloton
{
    private const double CorteM = 25;     // hueco a partir del cual es otro grupo
    private const double RelevoS = 45;    // cada cuanto cambia quien tira

    private readonly List<Participante> _todos = [];
    public IReadOnlyList<Participante> Participantes => _todos;
    public Participante Jugador { get; }
    public double TiempoS { get; private set; }
    public double LongitudM => Jugador.Motor.LongitudM;

    public Colocacion Colocacion { get; set; } = Colocacion.Medio;
    public bool DaRelevos { get; set; }

    public Peloton(Etapa etapa, IEnumerable<(int Dorsal, string Equipo, Ciclista Ciclista)> corredores, int dorsalJugador)
    {
        foreach (var (dorsal, equipo, c) in corredores)
        {
            // Salida agrupada: cada uno unos metros mas adelante o atras.
            var motor = new Motor(etapa, c, (dorsal * 17 % 48) * 0.8);
            _todos.Add(new Participante(dorsal, equipo, c, motor));
        }
        Jugador = _todos.Single(p => p.Dorsal == dorsalJugador);
        Agrupar();
    }

    /// <summary>Orden en carrera: primero los llegados, por tiempo; luego por distancia.</summary>
    public IEnumerable<Participante> Clasificacion() =>
        _todos.OrderBy(p => p.LlegadaS ?? double.MaxValue).ThenByDescending(p => p.Estado.DistanciaM);

    public void Paso(Controles jugador, double dt = Fisica.PasoS)
    {
        var grupos = Agrupar();
        foreach (var grupo in grupos)
        {
            var tirador = Tirador(grupo);
            // Los sitios se cuentan desde quien tira, o desde el jugador si va delante dando relevos.
            bool delante = DaRelevos && grupo.Contains(Jugador)
                && Jugador.Estado.DistanciaM > tirador.Estado.DistanciaM;
            // Si ademas va claramente mas rapido, es un ataque.
            bool ataque = delante && Jugador.Estado.VelocidadMs > tirador.Estado.VelocidadMs + 0.8;
            var referencia = delante && !ataque ? Jugador : tirador;

            var sitios = Ordenar(grupo, referencia);
            foreach (var p in grupo)
            {
                bool solo = grupo.Count == 1;
                if (p == Jugador && (DaRelevos || solo))
                    Mover(p, jugador, new Ayuda(FactorAire(p, grupo)), dt);
                else if (p == referencia)
                    Marcar(p, grupo, dt);
                else
                {
                    // Cada uno tarda lo suyo (de 2 a 8 segundos) en salir a por un ataque.
                    p.AtaqueS = ataque ? p.AtaqueS + dt : 0;
                    bool sale = ataque && p != Jugador && p.AtaqueS > 2 + p.Dorsal * 31 % 13 * 0.5;
                    Seguir(p, sale ? Jugador : referencia, grupo, sale ? 2 : sitios[p], jugador.Postura, dt);
                }
            }
        }
        TiempoS += dt;
        foreach (var p in _todos.Where(p => p.LlegadaS is null && p.Motor.Terminada))
            p.LlegadaS = TiempoS;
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
            foreach (var p in grupos[i]) (p.Grupo, p.EnGrupo) = (i + 1, grupos[i].Count);
        return grupos;
    }

    /// <summary>Rival que marca el ritmo: se turnan los que van mas frescos.</summary>
    private Participante Tirador(List<Participante> grupo)
    {
        // Subiendo marcan el ritmo los mejores escaladores; en llano, los rodadores.
        bool subida = grupo[0].Motor.TramoActual.PendientePct > 3;
        var candidatos = grupo.Where(p => p != Jugador)
            .OrderByDescending(p => p.Estado.ReservaJ / Fisiologia.ReservaMaxima(p.Ciclista) > 0.5)
            .ThenByDescending(p => subida ? p.Ciclista.Atributos.Escalador : p.Ciclista.Atributos.Rodador)
            .ThenBy(p => p.Dorsal)   // desempate fijo: si no, el relevo salta a cada paso
            .ToList();
        if (candidatos.Count == 0) return Jugador;
        int frescos = Math.Max(1, candidatos.Count / 4);
        return candidatos[(int)(TiempoS / RelevoS) * 7 % frescos];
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

    private static double FactorAire(Participante p, List<Participante> grupo)
    {
        double d = p.Estado.DistanciaM, hueco = double.MaxValue;
        int delante = 0;
        foreach (var o in grupo)
        {
            double g = o.Estado.DistanciaM - d;
            if (o == p || g is <= 0.3 or > 30) continue;
            delante++;
            hueco = Math.Min(hueco, g);
        }
        return Abrigo(hueco, delante, p.Motor.VientoLateralMs);
    }

    /// <summary>
    /// Reparte los sitios del grupo en filas. Devuelve los metros que cada uno
    /// quiere llevar por detras de quien tira, y le asigna carril.
    /// </summary>
    private Dictionary<Participante, double> Ordenar(List<Participante> grupo, Participante referencia)
    {
        var orden = grupo.Where(p => p != referencia && p != Jugador)
            .OrderBy(p => p.Dorsal * 29 % 97).ThenBy(p => p.Dorsal).ToList();
        if (grupo.Contains(Jugador) && Jugador != referencia)
        {
            int sitio = Colocacion switch
            {
                Colocacion.Cabeza => Math.Min(2, orden.Count),
                Colocacion.Medio => orden.Count / 2,
                _ => orden.Count,
            };
            orden.Insert(sitio, Jugador);
        }
        orden.Insert(0, referencia);

        int ancho = Ancho(referencia.Motor.TramoActual.Carretera, referencia.Estado.VelocidadMs);
        var sitios = new Dictionary<Participante, double>();
        for (int i = 0; i < orden.Count; i++)
        {
            orden[i].Carril = i % ancho;
            orden[i].Ancho = ancho;
            sitios[orden[i]] = i / ancho * 2.2 + i % ancho * 0.25;
        }
        return sitios;
    }

    private void Marcar(Participante p, List<Participante> grupo, double dt)
    {
        var t = p.Motor.TramoActual;
        double ftp = Fisiologia.Ftp(p.Ciclista, t.PendientePct, p.Estado.TrabajoJ);
        double parte = t.PendientePct > 3 ? 0.97 : 0.72;
        // Si aun no va delante, aprieta un poco para pasar al frente.
        if (grupo.Max(o => o.Estado.DistanciaM) - p.Estado.DistanciaM > 3) parte *= 1.2;
        var k = Automaticos(p, Postura.Sentado);
        Mover(p, k, new Ayuda(FactorAire(p, grupo), ftp * parte), dt);
    }

    private void Seguir(Participante p, Participante referencia, List<Participante> grupo,
        double hueco, Postura posturaJugador, double dt)
    {
        double error = referencia.Estado.DistanciaM - hueco - p.Estado.DistanciaM;
        double v = p.Estado.VelocidadMs;
        // Nadie reacciona al instante: tarda entre 1 y 4 segundos en ver un cambio de ritmo.
        double reaccion = 1 + p.Dorsal * 13 % 7 * 0.5;
        double visto = p.RitmoVisto ?? referencia.Estado.VelocidadMs;
        p.RitmoVisto = visto += (referencia.Estado.VelocidadMs - visto) * Math.Min(1, dt / reaccion);
        double deseada = Math.Max(1, visto + Math.Clamp(error * 0.2, -0.7, 1.2));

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
        double limite = Fisiologia.Ftp(p.Ciclista, t.PendientePct, p.Estado.TrabajoJ)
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
