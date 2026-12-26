namespace Sycling.Core;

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

    public Motor(Etapa etapa, Ciclista ciclista)
    {
        _etapa = etapa;
        _ciclista = ciclista;
        _tramos = etapa.Tramos();
        _curvas = Curvas.De(_tramos).ToArray();
        Estado = new Estado { ReservaJ = Fisiologia.ReservaMaxima(ciclista) };
    }

    public void Paso(Controles k, double dt = Fisica.PasoS)
    {
        Validar(k);
        if (Terminada) return;

        var e = Estado;
        var t = TramoActual;
        double ftpBase = Fisiologia.Ftp(_ciclista, t.PendientePct, e.TrabajoJ);
        double animo = Motivacion.Factor(_ciclista, _etapa);
        double ftp = ftpBase * animo;
        double desarrollo = _ciclista.Bicicleta.Desarrollo(k.Plato, k.Pinon);
        double cadencia = e.VelocidadMs / desarrollo * 60;

        double potencia = 0, penalizacion = 1;
        if (cadencia <= Fisiologia.CadenciaLimite)
        {
            double factor = Fisiologia.FactorCadencia(cadencia, k);
            penalizacion = 1 + 0.5 * (1 - factor);   // pedalear mal cansa mas
            potencia = Fisiologia.PotenciaPedida(_ciclista, k, ftpBase, e.ReservaJ) * animo * factor;
            if (e.ReservaJ <= 0) potencia = Math.Min(potencia, ftp / penalizacion);
        }
        else cadencia = 0;   // va lanzado: rueda libre

        // Las piernas tardan en responder: cadencia y potencia cambian poco a poco.
        double suave = Math.Min(1, dt / 1.5);
        cadencia = e.CadenciaRpm + (cadencia - e.CadenciaRpm) * suave;
        potencia = e.PotenciaW + (potencia - e.PotenciaW) * suave;
        double coste = potencia * penalizacion;

        var condiciones = new Condiciones(
            _ciclista.PesoKg + _ciclista.Bicicleta.PesoKg, t.PendientePct, t.Carretera,
            k.Postura, k.Rebufo, _etapa.Viento.DeCara(t.Rumbo),
            t.AltitudInicio + (e.DistanciaM - t.InicioM) * Math.Sin(Math.Atan(t.PendientePct / 100)));
        double v = Fisica.Avanzar(e.VelocidadMs, potencia, condiciones, dt);
        double limite = Curvas.Limite(_curvas, e.DistanciaM, t.PendientePct, _ciclista.Atributos.Habilidad);
        bool frenando = v > limite;
        if (frenando)
        {
            // Frenada progresiva tambien cuando el limite cambia de golpe.
            v = Math.Max(limite, e.VelocidadMs - 5 * dt);
            (potencia, coste, cadencia) = (e.PotenciaW * (1 - suave), 0, e.CadenciaRpm * (1 - suave));
        }

        double maxima = Fisiologia.ReservaMaxima(_ciclista);
        double reserva = coste > ftp
            ? e.ReservaJ - (coste - ftp) * dt
            : e.ReservaJ + (maxima - e.ReservaJ) * (1 - coste / ftp) * dt / 150;
        double pulso = e.Pulsaciones
            + (Fisiologia.PulsoObjetivo(coste, ftp, e.TrabajoJ) - e.Pulsaciones) * dt / 30;

        Estado = new Estado
        {
            TiempoS = e.TiempoS + dt,
            DistanciaM = e.DistanciaM + v * dt,
            VelocidadMs = v,
            Frenando = frenando,
            CadenciaRpm = cadencia,
            PotenciaW = potencia,
            Pulsaciones = pulso,
            ReservaJ = Math.Clamp(reserva, 0, maxima),
            TrabajoJ = e.TrabajoJ + potencia * dt,
        };

        while (_indice < _tramos.Count - 1 && Estado.DistanciaM >= _tramos[_indice + 1].InicioM)
            _indice++;
    }

    private void Validar(Controles k)
    {
        if (!_ciclista.Bicicleta.Platos.Contains(k.Plato))
            throw new DatosInvalidosException($"No hay plato de {k.Plato}.");
        if (!_ciclista.Bicicleta.Pinones.Contains(k.Pinon))
            throw new DatosInvalidosException($"No hay pinon de {k.Pinon}.");
        if (k.Intensidad is < 1 or > 10)
            throw new DatosInvalidosException("La intensidad va de 1 a 10.");
    }
}
