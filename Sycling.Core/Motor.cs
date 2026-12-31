using static Sycling.Core.Textos;
namespace Sycling.Core;

/// <summary>
/// Lo que cambia al rodar en grupo. PotenciaW: se pide esa potencia en vez de la
/// del nivel de intensidad. LimiteMs: toca el freno para no pasar de esa velocidad.
/// </summary>
public sealed record Ayuda(double FactorAire, double? PotenciaW = null, double LimiteMs = double.MaxValue);

/// <summary>Avanza la carrera paso a paso segun lo que decide el jugador.</summary>
public sealed class Motor
{
    private readonly Ciclista _ciclista;
    private readonly Etapa _etapa;
    private readonly IReadOnlyList<Tramo> _tramos;
    private int _indice;
    private readonly Curva[] _curvas;

    public Estado Estado { get; private set; }
    public Tramo TramoActual => _tramos[_indice];
    public double LongitudM => _tramos[^1].InicioM + _tramos[^1].LongitudM;
    public bool Terminada => Estado.DistanciaM >= LongitudM;

    /// <summary>Parte de la barra de etapa que queda, de 0 a 1.</summary>
    public double EnergiaRestante => Estado.EnergiaJ / Fisiologia.EnergiaMaxima(_ciclista);
    public double VientoLateralMs => _etapa.Viento.Lateral(TramoActual.Rumbo);
    public double VientoCaraMs => _etapa.Viento.DeCara(TramoActual.Rumbo);

    public Motor(Etapa etapa, Ciclista ciclista, double salidaM = 0)
    {
        _etapa = etapa;
        _ciclista = ciclista;
        _tramos = etapa.Tramos();
        _curvas = Curvas.De(_tramos).ToArray();
        Estado = new Estado
        {
            ReservaJ = Fisiologia.ReservaMaxima(ciclista),
            EnergiaJ = Fisiologia.EnergiaMaxima(ciclista),
            DistanciaM = salidaM,
        };
    }

    /// <summary>Agua y sales recuperan la barra de ataques; los geles, la de etapa.</summary>
    public void Avituallar(bool agua, bool geles)
    {
        double etapa = Estado.EnergiaJ, ataques = Estado.ReservaJ;
        if (geles) etapa = Math.Min(Fisiologia.EnergiaMaxima(_ciclista), etapa + 0.15 * Fisiologia.EnergiaMaxima(_ciclista));
        if (agua) ataques = Math.Min(Fisiologia.TopeAtaques(_ciclista, EnergiaRestante),
            ataques + 0.35 * Fisiologia.ReservaMaxima(_ciclista));
        Estado = Estado with { EnergiaJ = etapa, ReservaJ = ataques };
    }

    public void Paso(Controles k, double dt = Fisica.PasoS, Ayuda? ayuda = null)
    {
        Validar(k);
        if (Terminada) return;

        var e = Estado;
        var t = TramoActual;
        double ftpBase = Fisiologia.Ftp(_ciclista, t.PendientePct, EnergiaRestante);
        double animo = Motivacion.Factor(_ciclista, _etapa);
        // Con la reserva casi vacia cuesta hasta un 8 % mantener el ritmo.
        ftpBase *= 0.92 + 0.08 * Math.Min(1, e.ReservaJ / (0.3 * Fisiologia.ReservaMaxima(_ciclista)));
        ftpBase *= _ciclista.Frescura;
        double ftp = ftpBase * animo;
        double desarrollo = _ciclista.Bicicleta.Desarrollo(k.Plato, k.Pinon);
        double cadencia = e.VelocidadMs / desarrollo * 60;

        double potencia = 0, penalizacion = 1;
        if (ayuda?.PotenciaW is double pedida)
        {
            // Siguiendo rueda: se pide justo lo necesario, hasta donde den las fuerzas.
            var aTope = k with { Intensidad = 10, Postura = Postura.Sentado };
            double tope = e.ReservaJ <= 0 ? ftp
                : Fisiologia.PotenciaPedida(_ciclista, aTope, ftpBase, e.ReservaJ) * animo;
            potencia = Math.Min(pedida, tope);
            if (cadencia > Fisiologia.CadenciaLimite) (potencia, cadencia) = (0, 0);
        }
        else if (cadencia <= Fisiologia.CadenciaLimite)
        {
            double factor = Fisiologia.FactorCadencia(cadencia, k);
            penalizacion = 1 + 0.5 * (1 - factor);   // pedalear mal cansa mas
            potencia = Fisiologia.PotenciaPedida(_ciclista, k, ftpBase, e.ReservaJ) * animo * factor;
            if (e.ReservaJ <= 0) potencia = Math.Min(potencia, ftp / penalizacion);
        }
        else cadencia = 0;   // va lanzado: rueda libre

        // Las piernas tardan en responder: cadencia y potencia cambian poco a poco.
        double suave = Math.Min(1, dt / (ayuda?.PotenciaW is null ? 1.5 : 0.5));
        cadencia = e.CadenciaRpm + (cadencia - e.CadenciaRpm) * suave;
        potencia = e.PotenciaW + (potencia - e.PotenciaW) * suave;
        double coste = potencia * penalizacion;

        var condiciones = new Condiciones(
            _ciclista.PesoKg + _ciclista.Bicicleta.PesoKg, t.PendientePct, t.Carretera,
            k.Postura, k.Rebufo, _etapa.Viento.DeCara(t.Rumbo),
            t.AltitudInicio + (e.DistanciaM - t.InicioM) * Math.Sin(Math.Atan(t.PendientePct / 100)),
            ayuda?.FactorAire);
        double v = Fisica.Avanzar(e.VelocidadMs, potencia, condiciones, dt);
        double limite = Curvas.Limite(_curvas, e.DistanciaM, t.PendientePct, _ciclista.Atributos.Habilidad);
        limite = Math.Min(limite, ayuda?.LimiteMs ?? double.MaxValue);
        bool frenando = v > limite;
        if (frenando)
        {
            // Frenada progresiva tambien cuando el limite cambia de golpe.
            v = Math.Max(limite, e.VelocidadMs - 5 * dt);
            (potencia, coste, cadencia) = (e.PotenciaW * (1 - suave), 0, e.CadenciaRpm * (1 - suave));
        }

        double maxima = Fisiologia.TopeAtaques(_ciclista, EnergiaRestante);
        double reserva = coste > ftp
            ? e.ReservaJ - (coste - ftp) * dt
            : e.ReservaJ + (maxima - e.ReservaJ) * Math.Max(0, 1 - coste / (0.9 * ftp)) * dt / 130;
        int zona = coste > ftp ? 1 : coste >= 0.9 * ftp ? 0 : -1;
        double pulso = e.Pulsaciones
            + (Fisiologia.PulsoObjetivo(coste, ftp, e.TrabajoJ) - e.Pulsaciones) * dt / 30;

        Estado = new Estado
        {
            TiempoS = e.TiempoS + dt,
            DistanciaM = e.DistanciaM + v * dt,
            VelocidadMs = v,
            Frenando = frenando,
            Zona = zona,
            CadenciaRpm = cadencia,
            PotenciaW = potencia,
            Pulsaciones = pulso,
            ReservaJ = Math.Clamp(reserva, 0, maxima),
            TrabajoJ = e.TrabajoJ + potencia * dt,
            EnergiaJ = Math.Max(0, e.EnergiaJ - Fisiologia.CosteDeEtapa(coste, ftp) * dt),
        };

        while (_indice < _tramos.Count - 1 && Estado.DistanciaM >= _tramos[_indice + 1].InicioM)
            _indice++;
    }

    private void Validar(Controles k)
    {
        if (!_ciclista.Bicicleta.Platos.Contains(k.Plato))
            throw new DatosInvalidosException(Txt("error.plato", k.Plato));
        if (!_ciclista.Bicicleta.Pinones.Contains(k.Pinon))
            throw new DatosInvalidosException(Txt("error.pinon", k.Pinon));
        if (k.Intensidad is < 1 or > 10)
            throw new DatosInvalidosException(Txt("error.intensidad"));
    }
}
