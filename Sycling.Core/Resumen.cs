namespace Sycling.Core;

/// <summary>Acumula los datos de la carrera para la pantalla de resultados.</summary>
public sealed class Resumen
{
    private double _pulsoPorTiempo, _ultimoTiempo;

    public double TiempoS { get; private set; }
    public double DistanciaM { get; private set; }
    public double MaximaKmh { get; private set; }
    public double PulsoMaximo { get; private set; }
    public double VatiosMaximos { get; private set; }
    public double TrabajoJ { get; private set; }
    public double MediaKmh => TiempoS > 0 ? DistanciaM / TiempoS * 3.6 : 0;
    public double VatiosMedios => TiempoS > 0 ? TrabajoJ / TiempoS : 0;
    public double PulsoMedio => TiempoS > 0 ? _pulsoPorTiempo / TiempoS : 0;

    public void Anotar(Estado e)
    {
        _pulsoPorTiempo += e.Pulsaciones * (e.TiempoS - _ultimoTiempo);
        _ultimoTiempo = TiempoS = e.TiempoS;
        DistanciaM = e.DistanciaM;
        TrabajoJ = e.TrabajoJ;
        MaximaKmh = Math.Max(MaximaKmh, e.VelocidadMs * 3.6);
        PulsoMaximo = Math.Max(PulsoMaximo, e.Pulsaciones);
        VatiosMaximos = Math.Max(VatiosMaximos, e.PotenciaW);
    }
}
