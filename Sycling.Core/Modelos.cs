namespace Sycling.Core;

public enum Postura { Sentado, Acoplado, DePie }
public enum Rebufo { Ninguno, Rueda, Grupo }
public enum VelloFacial { Ninguno, Barba, Bigote, Perilla }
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

    public string Nacionalidad { get; init; } = "ESP";
    public int Edad { get; init; } = 27;
    /// <summary>Margen de mejora, de 1 a 10 (para la carrera profesional).</summary>
    public int Potencial { get; init; } = 5;

    // Aspecto, para cuando haya graficos.
    public int AlturaCm { get; init; } = 178;
    public int Piel { get; init; } = 1;              // 1 a 4
    public int Pelo { get; init; } = 1;              // 1 a 3
    public VelloFacial Vello { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int Talla => AlturaCm < 174 ? 1 : AlturaCm < 183 ? 2 : 3;
    [System.Text.Json.Serialization.JsonIgnore]
    public int Complexion => PesoKg / (AlturaCm * AlturaCm / 10_000.0) < 21.5 ? 1 : 2;
    public required Bicicleta Bicicleta { get; init; }
    /// <summary>Estado de forma, 0-100. 50 es lo normal.</summary>
    public int Forma { get; init; } = 50;
    /// <summary>Acumulado en la carrera por etapas; 0 = fresco.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double Cansancio { get; init; }
    /// <summary>Parte de la potencia umbral que conserva.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double Frescura => 1 - Math.Min(0.06, 0.03 * Cansancio);
    /// <summary>Temperatura a la que mejor rinde.</summary>
    public double TemperaturaIdeal { get; init; } = 20;
}

public sealed record Bicicleta
{
    public required double PesoKg { get; init; }
    public required int[] Platos { get; init; }
    public required int[] Pinones { get; init; }
    public double CircunferenciaRuedaM { get; init; } = 2.105;

    /// <summary>Marcha que mas se acerca a esa cadencia, sin cruzar la cadena.</summary>
    public (int Plato, int Pinon) MarchaPara(double velocidadMs, double cadencia)
    {
        var mejor = (Plato: Platos[0], Pinon: Pinones[0]);
        double error = double.MaxValue;
        foreach (var plato in Platos)
            foreach (var pinon in Pinones)
            {
                if (plato == Platos.Max() ? pinon > 21 : pinon < 13) continue;
                double desarrollo = Desarrollo(plato, pinon);
                double e = Math.Abs(velocidadMs / desarrollo * 60 - cadencia) + desarrollo * 0.001;
                if (e < error) (mejor, error) = ((plato, pinon), e);
            }
        return mejor;
    }

    /// <summary>Metros que avanza la bici en una pedalada.</summary>
    public double Desarrollo(int plato, int pinon) => (double)plato / pinon * CircunferenciaRuedaM;
}

/// <summary>Direccion: grados desde los que sopla (0 = norte, 90 = este).</summary>
public sealed record Viento
{
    public required double Velocidad { get; init; }   // km/h
    public required double Direccion { get; init; }

    /// <summary>m/s de viento en contra para un rumbo dado (negativo = a favor).</summary>
    public double Lateral(double rumbo) =>
        Velocidad / 3.6 * Math.Abs(Math.Sin((Direccion - rumbo) * Math.PI / 180));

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
    public double EnergiaJ { get; init; }     // barra de etapa; ReservaJ es la de ataques
    public bool Frenando { get; init; }
    public int Zona { get; init; } = -1;       // -1 recupera ataques, 0 ni gasta ni recupera, 1 gasta
}
