using Sycling.Core;

// Uso: [vatios] [Sentado|Acoplado|DePie] [Ninguno|Rueda|Grupo]
try
{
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
