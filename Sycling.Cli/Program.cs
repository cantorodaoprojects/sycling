using Sycling.Core;

var ruta = args.Length > 0 ? args[0] : "data/etapas/prueba.json";
try
{
    var etapa = Carga.Etapa(File.ReadAllText(ruta));
    Console.WriteLine($"{etapa.Nombre} - viento {etapa.Viento.Velocidad} km/h desde {etapa.Viento.Direccion} grados");
    Console.WriteLine("Desde km   Largo km  Pendiente  Rumbo  Viento de cara km/h  Carretera");
    foreach (var t in etapa.Tramos())
        Console.WriteLine($"{t.InicioM / 1000,8:F2} {t.LongitudM / 1000,10:F2} {t.PendientePct,9:F1}% {t.Rumbo,6:F0} {etapa.Viento.DeCara(t.Rumbo) * 3.6,20:F1}  {t.Carretera}");
    return 0;
}
catch (Exception ex) when (ex is DatosInvalidosException or IOException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
