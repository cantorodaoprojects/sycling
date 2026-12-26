using Sycling.Core;
using Sycling.Datos;

// Uso: sim [plan.json]  o  sprint [pinon]  o  [vatios] [Sentado|Acoplado|DePie] [Ninguno|Rueda|Grupo]
try
{
    if (args.Length > 0 && args[0] == "bd")
    {
        Directory.CreateDirectory("datos");
        using var bd = new BaseDatos("datos/sycling.db");
        bd.ImportarCarpeta("data");
        foreach (var equipo in bd.Corredores().GroupBy(c => c.Equipo))
        {
            Console.WriteLine($"\n{equipo.Key}");
            Console.WriteLine("  Dor  Nombre                  Esc Rod Spr Ene Res Hab Rec  Peso");
            foreach (var (dorsal, _, c, _) in equipo)
            {
                var a = c.Atributos;
                Console.WriteLine($"  {dorsal,3}  {c.Nombre,-22} {a.Escalador,4}{a.Rodador,4}{a.Sprint,4}{a.Energia,4}{a.Resistencia,4}{a.Habilidad,4}{a.Recuperacion,4} {c.PesoKg,5}");
            }
        }
        foreach (var carrera in bd.Carreras())
            Console.WriteLine($"\n{carrera}: {string.Join(" | ", bd.EtapasDe(carrera).Select(e => e.Nombre))}");
        return 0;
    }
    if (args.Length > 0 && args[0] == "sim")
    {
        Informe.Generar(args.Length > 1 ? args[1] : "data/planes/base.json");
        return 0;
    }
    if (args.Length > 0 && args[0] == "sprint")
    {
        DemoSprint(args.Length > 1 ? int.Parse(args[1]) : 13);
        return 0;
    }
    double vatios = args.Length > 0 ? double.Parse(args[0]) : 200;
    var postura = args.Length > 1 ? Enum.Parse<Postura>(args[1], true) : Postura.Sentado;
    var rebufo = args.Length > 2 ? Enum.Parse<Rebufo>(args[2], true) : Rebufo.Ninguno;

    var etapa = Carga.Etapa(File.ReadAllText("data/etapas/prueba.json"));
    var ciclista = Carga.Ciclista(File.ReadAllText("data/ciclistas/base.json"));
    double masa = ciclista.PesoKg + ciclista.Bicicleta.PesoKg;

    Console.WriteLine($"{etapa.Nombre} | {vatios} W, {postura}, rebufo: {rebufo}, {masa} kg");
    Console.WriteLine("Km inicial  Largo km  Pendiente  Viento cara km/h  Media km/h    Tiempo");
    var resultados = Recorrido.Simular(etapa, masa, vatios, postura, rebufo);
    foreach (var r in resultados)
    {
        var t = r.Tramo;
        Console.WriteLine($"{t.InicioM / 1000,10:F2} {t.LongitudM / 1000,9:F2} {t.PendientePct,9:F1}% {etapa.Viento.DeCara(t.Rumbo) * 3.6,17:F1} {r.VelocidadKmh,11:F1}  {TimeSpan.FromSeconds(r.TiempoS):mm\\:ss}");
    }
    double total = resultados.Sum(r => r.TiempoS);
    double km = resultados.Sum(r => r.Tramo.LongitudM) / 1000;
    Console.WriteLine($"Total: {km:F2} km en {TimeSpan.FromSeconds(total):hh\\:mm\\:ss}, media {km / total * 3600:F1} km/h");
    return 0;
}
catch (Exception ex) when (ex is DatosInvalidosException or IOException or FormatException or ArgumentException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

// 60 s a ritmo (54x17), 30 s de sprint de pie y 3 min suaves.
static void DemoSprint(int pinon)
{
    var llano = new Etapa
    {
        Nombre = "Llano",
        Viento = new Viento { Velocidad = 0, Direccion = 0 },
        Puntos =
        [
            new Punto { X = 0, Y = 0, Altitud = 0, Carretera = TipoCarretera.Nacional },
            new Punto { X = 20000, Y = 0, Altitud = 0, Carretera = TipoCarretera.Nacional },
        ],
    };
    var motor = new Motor(llano, Carga.Ciclista(File.ReadAllText("data/ciclistas/base.json")));
    Console.WriteLine("Seg  Nivel  km/h  rpm  Vatios  Pulso  Reserva kJ");
    for (int paso = 1; paso <= 2700; paso++)
    {
        var k = paso <= 600 ? new Controles(54, 17, 5)
            : paso <= 900 ? new Controles(54, pinon, 10, Postura.DePie)
            : new Controles(54, 17, 3);
        motor.Paso(k);
        if (paso % 100 != 0) continue;
        var e = motor.Estado;
        Console.WriteLine($"{paso / 10,3} {k.Intensidad,6} {e.VelocidadMs * 3.6,5:F1} {e.CadenciaRpm,4:F0} {e.PotenciaW,7:F0} {e.Pulsaciones,6:F0} {e.ReservaJ / 1000,11:F1}");
    }
}
