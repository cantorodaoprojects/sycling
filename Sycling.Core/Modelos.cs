namespace Sycling.Core;

public enum Postura { Sentado, Acoplado, DePie }
public enum Rebufo { Ninguno, Rueda, Grupo }
public enum TipoCarretera { Pequena = 1, Mediana = 2, Nacional = 3 }

/// <summary>Atributos de 0 a 100.</summary>
public sealed record Atributos
{
    public required int Escalador { get; init; }
    public required int Rodador { get; init; }
    public required int Sprint { get; init; }
    public required int Energia { get; init; }
    public required int Resistencia { get; init; }
    public required int Habilidad { get; init; }
    public required int Recuperacion { get; init; }
}

public sealed record Ciclista
{
    public required string Nombre { get; init; }
    public required double PesoKg { get; init; }
    public required Atributos Atributos { get; init; }
    public required Bicicleta Bicicleta { get; init; }
    /// <summary>Estado de forma, 0-100. 50 es lo normal.</summary>
    public int Forma { get; init; } = 50;
    /// <summary>Temperatura a la que mejor rinde.</summary>
    public double TemperaturaIdeal { get; init; } = 20;
}

public sealed record Bicicleta
{
    public required double PesoKg { get; init; }
    public required int[] Platos { get; init; }
    public required int[] Pinones { get; init; }
    public double CircunferenciaRuedaM { get; init; } = 2.105;

    /// <summary>Metros que avanza la bici en una pedalada.</summary>
    public double Desarrollo(int plato, int pinon) => (double)plato / pinon * CircunferenciaRuedaM;
}

/// <summary>Direccion: grados desde los que sopla (0 = norte, 90 = este).</summary>
public sealed record Viento
{
    public required double Velocidad { get; init; }   // km/h
    public required double Direccion { get; init; }

    /// <summary>m/s de viento en contra para un rumbo dado (negativo = a favor).</summary>
    public double DeCara(double rumbo) =>
        Velocidad / 3.6 * Math.Cos((Direccion - rumbo) * Math.PI / 180);
}

public sealed record Punto
{
    public required double X { get; init; }
    public required double Y { get; init; }
    public required double Altitud { get; init; }
    public required TipoCarretera Carretera { get; init; }
}

/// <summary>Union de dos puntos consecutivos.</summary>
public sealed record Tramo(
    double InicioM, double LongitudM, double PendientePct,
    double Rumbo, double Giro, TipoCarretera Carretera, double AltitudInicio);

/// <summary>Lo que decide el jugador.</summary>
public sealed record Controles(
    int Plato, int Pinon, int Intensidad,
    Postura Postura = Postura.Sentado, Rebufo Rebufo = Rebufo.Ninguno);

/// <summary>Situacion del ciclista en un instante. La calculara el motor.</summary>
public sealed record Estado
{
    public double TiempoS { get; init; }
    public double DistanciaM { get; init; }
    public double VelocidadMs { get; init; }
    public double CadenciaRpm { get; init; }
    public double PotenciaW { get; init; }
    public double Pulsaciones { get; init; } = 120;
    public double ReservaJ { get; init; }
    public double TrabajoJ { get; init; }
    public bool Frenando { get; init; }
}
