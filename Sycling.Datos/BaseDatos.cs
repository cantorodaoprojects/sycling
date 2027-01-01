using System.Text.Json;
using Microsoft.Data.Sqlite;
using Sycling.Core;
using static Sycling.Core.Textos;

namespace Sycling.Datos;

public enum CategoriaEquipo { ProTour, Continental }
public enum Maillot { Liso, Franjas, Banda, Mitades, Cuadros, Lunares }

public sealed record Corredor(int Dorsal, string Equipo, Ciclista Ciclista, string Color, CategoriaEquipo Categoria);
public sealed record FichaEquipo(string Nombre, string Color, string Color2, Maillot Maillot,
    CategoriaEquipo Categoria, string Pais);
public sealed record Equipo(string Nombre, string Color, string Color2, Maillot Maillot,
    CategoriaEquipo Categoria, string Pais, Ciclista[] Corredores);
public sealed record Liga(Equipo[] Equipos);

/// <summary>Una carrera del calendario, de uno o varios dias.</summary>
public sealed record CarreraGuardada(string Nombre, int Mes, int Dia, IReadOnlyList<Etapa> Etapas, int Nivel);

/// <summary>Equipos, ciclistas, etapas y carreras en un fichero SQLite.</summary>
public sealed class BaseDatos : IDisposable
{
    private static readonly JsonSerializerOptions JsonEtapa = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly SqliteConnection _conexion;
    private readonly string _ruta;
    private const int Version = 3;   // 2 = equipos ampliados; 3 = etapas largas y cronos

    public BaseDatos(string ruta)
    {
        _ruta = ruta;
        _conexion = new SqliteConnection($"Data Source={ruta};Pooling=False");
        _conexion.Open();
        Ejecutar("PRAGMA foreign_keys = ON");
        Ejecutar("""
            CREATE TABLE IF NOT EXISTS equipos (
                id INTEGER PRIMARY KEY, nombre TEXT NOT NULL UNIQUE, color TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS ciclistas (
                dorsal INTEGER PRIMARY KEY,
                equipo_id INTEGER NOT NULL REFERENCES equipos(id) ON DELETE CASCADE,
                nombre TEXT NOT NULL UNIQUE,
                ficha TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS etapas (
                id INTEGER PRIMARY KEY, clave TEXT NOT NULL UNIQUE, ficha TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS carreras (
                id INTEGER PRIMARY KEY, nombre TEXT NOT NULL UNIQUE);
            CREATE TABLE IF NOT EXISTS carrera_etapas (
                carrera_id INTEGER NOT NULL REFERENCES carreras(id) ON DELETE CASCADE,
                orden INTEGER NOT NULL,
                etapa_id INTEGER NOT NULL REFERENCES etapas(id),
                PRIMARY KEY (carrera_id, orden));
            """);
        Ejecutar("""
            CREATE TABLE IF NOT EXISTS ajustes (clave TEXT PRIMARY KEY, valor TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS uci (
                carrera TEXT NOT NULL, nombre TEXT NOT NULL, equipo TEXT NOT NULL, puntos INTEGER NOT NULL);
            """);
        // Bases creadas antes del calendario: se les anade la fecha (mes-dia).
        if (!Leer("SELECT name FROM pragma_table_info('carreras')", f => f.GetString(0)).Contains("fecha"))
            Ejecutar("ALTER TABLE carreras ADD COLUMN fecha TEXT NOT NULL DEFAULT '01-01'");
        if (!Leer("SELECT name FROM pragma_table_info('carreras')", f => f.GetString(0)).Contains("nivel"))
        {
            Ejecutar("ALTER TABLE carreras ADD COLUMN nivel INTEGER NOT NULL DEFAULT 3");
            Ejecutar("UPDATE carreras SET nivel = 1 WHERE nombre = 'Clásica de la montaña'");
        }
        var columnas = Leer("SELECT name FROM pragma_table_info('equipos')", f => f.GetString(0));
        foreach (var (columna, tipo) in new[]
        {
            ("color2", "TEXT NOT NULL DEFAULT '#ffffff'"), ("maillot", "INTEGER NOT NULL DEFAULT 0"),
            ("categoria", "INTEGER NOT NULL DEFAULT 0"), ("pais", "TEXT NOT NULL DEFAULT 'ESP'"),
        })
            if (!columnas.Contains(columna)) Ejecutar($"ALTER TABLE equipos ADD COLUMN {columna} {tipo}");
    }

    /// <summary>Sustituye todos los equipos y ciclistas.</summary>
    public void ImportarEquipos(Liga liga)
    {
        using var transaccion = _conexion.BeginTransaction();
        Ejecutar("DELETE FROM equipos");
        int dorsal = 1;
        foreach (var e in liga.Equipos)
        {
            Ejecutar("INSERT INTO equipos (nombre, color, color2, maillot, categoria, pais) VALUES ($a, $b, $c, $d, $e, $f)",
                e.Nombre, e.Color, e.Color2, (int)e.Maillot, (int)e.Categoria, e.Pais);
            foreach (var c in e.Corredores)
            {
                var ficha = JsonSerializer.Serialize(c);
                Carga.Ciclista(ficha);   // rechaza datos fuera de rango
                Ejecutar("INSERT INTO ciclistas (dorsal, equipo_id, nombre, ficha) " +
                    "VALUES ($a, (SELECT id FROM equipos WHERE nombre = $b), $c, $d)",
                    dorsal++, e.Nombre, c.Nombre, ficha);
            }
        }
        transaccion.Commit();
        Ejecutar($"PRAGMA user_version = {Version}");
    }

    /// <summary>Anade la etapa, o la actualiza si ya existe esa clave.</summary>
    public void ImportarEtapa(string clave, string json)
    {
        Carga.Etapa(json);
        Ejecutar("INSERT INTO etapas (clave, ficha) VALUES ($a, $b) " +
            "ON CONFLICT(clave) DO UPDATE SET ficha = excluded.ficha", clave, json);
    }

    /// <summary>Crea la carrera, o la sustituye si ya hay una con ese nombre.</summary>
    public void GuardarCarrera(string nombre, int mes, int dia, IReadOnlyList<string> claves, int nivel = 3)
    {
        if (nivel is < 1 or > 3) throw new DatosInvalidosException(Txt("error.nivel"));
        if (string.IsNullOrWhiteSpace(nombre)) throw new DatosInvalidosException(Txt("error.carreraNombre"));
        if (claves.Count == 0) throw new DatosInvalidosException(Txt("error.carreraEtapas"));
        if (mes is < 1 or > 12 || dia < 1 || dia > DateTime.DaysInMonth(2027, mes))
            throw new DatosInvalidosException(Txt("error.fecha"));

        using var transaccion = _conexion.BeginTransaction();
        Ejecutar("DELETE FROM carreras WHERE nombre = $a", nombre);
        Ejecutar("INSERT INTO carreras (nombre, fecha, nivel) VALUES ($a, $b, $c)", nombre, $"{mes:00}-{dia:00}", nivel);
        for (int i = 0; i < claves.Count; i++)
            Ejecutar("INSERT INTO carrera_etapas (carrera_id, orden, etapa_id) VALUES (" +
                "(SELECT id FROM carreras WHERE nombre = $a), $b, (SELECT id FROM etapas WHERE clave = $c))",
                nombre, i + 1, claves[i]);
        transaccion.Commit();
    }

    public void BorrarCarrera(string nombre) => Ejecutar("DELETE FROM carreras WHERE nombre = $a", nombre);

    /// <summary>Las carreras ordenadas por fecha.</summary>
    public IReadOnlyList<CarreraGuardada> Calendario() => Leer(
        "SELECT nombre, fecha, nivel FROM carreras ORDER BY fecha, nombre",
        f => (Nombre: f.GetString(0), Fecha: f.GetString(1), Nivel: f.GetInt32(2)))
        .Select(c => new CarreraGuardada(c.Nombre, int.Parse(c.Fecha[..2]), int.Parse(c.Fecha[3..]),
            EtapasDe(c.Nombre), c.Nivel))
        .ToList();

    /// <summary>Las etapas con la clave que las identifica.</summary>
    public IReadOnlyList<(string Clave, Etapa Etapa)> EtapasConClave() => Leer(
        "SELECT clave, ficha FROM etapas ORDER BY clave", f => (f.GetString(0), Carga.Etapa(f.GetString(1))));

    public IReadOnlyList<Corredor> Corredores() => Leer(
        "SELECT c.dorsal, e.nombre, c.ficha, e.color, e.categoria FROM ciclistas c " +
        "JOIN equipos e ON e.id = c.equipo_id ORDER BY c.dorsal",
        f => new Corredor(f.GetInt32(0), f.GetString(1), Carga.Ciclista(f.GetString(2)), f.GetString(3),
            (CategoriaEquipo)f.GetInt32(4)));

    public IReadOnlyList<Etapa> Etapas() => Leer(
        "SELECT ficha FROM etapas ORDER BY clave", f => Carga.Etapa(f.GetString(0)));

    public IReadOnlyList<string> Carreras() => Leer(
        "SELECT nombre FROM carreras ORDER BY nombre", f => f.GetString(0));

    public IReadOnlyList<Etapa> EtapasDe(string carrera) => Leer(
        "SELECT e.ficha FROM carrera_etapas x JOIN etapas e ON e.id = x.etapa_id " +
        "JOIN carreras c ON c.id = x.carrera_id WHERE c.nombre = $a ORDER BY x.orden",
        f => Carga.Etapa(f.GetString(0)), carrera);

    // ---- Puntos ----

    /// <summary>La tabla de puntos tal como la ha dejado el jugador; si no, la de partida.</summary>
    public string TablaPuntos() => Leer("SELECT valor FROM ajustes WHERE clave = 'puntos'", f => f.GetString(0))
        .FirstOrDefault() ?? Puntuacion.PorDefecto;

    public void GuardarTablaPuntos(string texto)
    {
        _ = new Puntuacion(texto);   // rechaza lineas mal escritas
        Ejecutar("INSERT INTO ajustes (clave, valor) VALUES ('puntos', $a) " +
            "ON CONFLICT(clave) DO UPDATE SET valor = excluded.valor", texto);
    }

    /// <summary>Apunta los puntos de una carrera. Si se repite, sustituye los de antes.</summary>
    public void GuardarUci(string carrera, IEnumerable<PremioUci> premios)
    {
        using var transaccion = _conexion.BeginTransaction();
        Ejecutar("DELETE FROM uci WHERE carrera = $a", carrera);
        foreach (var p in premios)
            Ejecutar("INSERT INTO uci (carrera, nombre, equipo, puntos) VALUES ($a, $b, $c, $d)",
                carrera, p.Nombre, p.Equipo, p.Puntos);
        transaccion.Commit();
    }

    public IReadOnlyList<PremioUci> RankingUci() => Leer(
        "SELECT nombre, equipo, SUM(puntos) FROM uci GROUP BY nombre, equipo ORDER BY SUM(puntos) DESC, nombre",
        f => new PremioUci(f.GetString(0), f.GetString(1), f.GetInt32(2)));

    public void NuevaTemporada() => Ejecutar("DELETE FROM uci");

    // ---- Editor ----

    public IReadOnlyList<FichaEquipo> Equipos() => Leer(
        "SELECT nombre, color, color2, maillot, categoria, pais FROM equipos ORDER BY categoria, nombre",
        f => new FichaEquipo(f.GetString(0), f.GetString(1), f.GetString(2), (Maillot)f.GetInt32(3),
            (CategoriaEquipo)f.GetInt32(4), f.GetString(5)));

    /// <summary>Crea un equipo (anterior = null) o cambia el que se llamaba asi.</summary>
    public void GuardarEquipo(string? anterior, FichaEquipo e)
    {
        var nombre = e.Nombre.Trim();
        Exigir(nombre.Length > 0, Txt("error.equipoNombre"));
        Exigir(nombre == anterior || Equipos().All(x => x.Nombre != nombre), Txt("error.equipoRepetido"));
        if (anterior is null)
            Ejecutar("INSERT INTO equipos (nombre, color, color2, maillot, categoria, pais) VALUES ($a, $b, $c, $d, $e, $f)",
                nombre, e.Color, e.Color2, (int)e.Maillot, (int)e.Categoria, e.Pais);
        else
            Ejecutar("UPDATE equipos SET nombre = $a, color = $b, color2 = $c, maillot = $d, categoria = $e, pais = $f " +
                "WHERE nombre = $g", nombre, e.Color, e.Color2, (int)e.Maillot, (int)e.Categoria, e.Pais, anterior);
    }

    /// <summary>Borra el equipo y sus corredores.</summary>
    public void BorrarEquipo(string nombre) => Ejecutar("DELETE FROM equipos WHERE nombre = $a", nombre);

    /// <summary>Crea un corredor (dorsal = null) o cambia el de ese dorsal.</summary>
    public int GuardarCiclista(int? dorsal, string equipo, Ciclista ciclista)
    {
        var ficha = JsonSerializer.Serialize(ciclista);
        Carga.Ciclista(ficha);   // rechaza datos fuera de rango
        var corredores = Corredores();
        Exigir(ciclista.Nombre.Trim().Length > 0, Txt("error.corredorNombre"));
        Exigir(Equipos().Any(e => e.Nombre == equipo), Txt("error.eligeEquipo"));
        Exigir(corredores.All(c => c.Dorsal == dorsal || c.Ciclista.Nombre != ciclista.Nombre),
            Txt("error.corredorRepetido"));

        int numero = dorsal ?? corredores.Select(c => c.Dorsal).DefaultIfEmpty(0).Max() + 1;
        Ejecutar("INSERT INTO ciclistas (dorsal, equipo_id, nombre, ficha) " +
            "VALUES ($a, (SELECT id FROM equipos WHERE nombre = $b), $c, $d) ON CONFLICT(dorsal) DO UPDATE SET " +
            "equipo_id = excluded.equipo_id, nombre = excluded.nombre, ficha = excluded.ficha",
            numero, equipo, ciclista.Nombre, ficha);
        return numero;
    }

    public void BorrarCiclista(int dorsal) => Ejecutar("DELETE FROM ciclistas WHERE dorsal = $a", dorsal);

    public void GuardarEtapa(string clave, Etapa etapa) => ImportarEtapa(clave, JsonSerializer.Serialize(etapa, JsonEtapa));

    public void BorrarEtapa(string clave)
    {
        var carreras = Leer(
            "SELECT DISTINCT c.nombre FROM carreras c JOIN carrera_etapas x ON x.carrera_id = c.id " +
            "JOIN etapas e ON e.id = x.etapa_id WHERE e.clave = $a", f => f.GetString(0), clave);
        Exigir(carreras.Count == 0, Txt("error.etapaEnUso", string.Join(", ", carreras)));
        Ejecutar("DELETE FROM etapas WHERE clave = $a", clave);
    }

    /// <summary>
    /// La primera vez llena la base; despues manda la base. Una base de una version
    /// anterior cambia sus equipos por los nuevos, tras guardar una copia.
    /// </summary>
    public void ImportarSiVacia(string carpeta)
    {
        bool hayEquipos = Equipos().Count > 0;
        if (!hayEquipos && EtapasConClave().Count == 0)
        {
            ImportarCarpeta(carpeta);
            return;
        }
        int version = Leer("PRAGMA user_version", f => f.GetInt32(0))[0];
        if (version >= Version) return;
        if (hayEquipos) File.Copy(_ruta, _ruta + ".copia", overwrite: true);
        if (version < 2) ImportarEquipos(Generador.Liga());
        // Las etapas y carreras nuevas se anaden sin tocar las tuyas.
        var tengo = EtapasConClave().Select(e => e.Clave).ToHashSet();
        ImportarEtapas(carpeta, clave => !tengo.Contains(clave));
        ImportarCarreras();
        Ejecutar($"PRAGMA user_version = {Version}");
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new DatosInvalidosException(mensaje);
    }

    /// <summary>Carga lo que hay en la carpeta data/.</summary>
    public void ImportarCarpeta(string carpeta)
    {
        ImportarEquipos(Generador.Liga());
        ImportarEtapas(carpeta, _ => true);
        ImportarCarreras();
    }

    private void ImportarEtapas(string carpeta, Func<string, bool> cuales)
    {
        foreach (var f in Directory.GetFiles(Path.Combine(carpeta, "etapas"), "?-*.json").Order())
        {
            var clave = Path.GetFileNameWithoutExtension(f);
            if (cuales(clave)) ImportarEtapa(clave, File.ReadAllText(f));
        }
    }

    /// <summary>Carreras de partida: solo si no existen, para no pisar lo que cambies.</summary>
    private void ImportarCarreras()
    {
        var claves = EtapasConClave().Select(e => e.Clave).ToHashSet();
        var hay = Carreras();
        void Partida(string nombre, int mes, int dia, int nivel, params string[] etapas)
        {
            if (!hay.Contains(nombre) && etapas.All(claves.Contains)) GuardarCarrera(nombre, mes, dia, etapas, nivel);
        }
        Partida("Clásica de la montaña", 4, 18, 1, "3-montana");
        Partida("Clásica quebrada", 5, 3, 2, "4-quebrada");
        Partida("Vuelta de prueba", 6, 7, 3, "1-llana", "2-media-montana", "3-montana");
        Partida("Vuelta a los Montes", 7, 8, 1, "7-crono-equipos", "4-quebrada", "6-crono-individual", "5-alta-montana");
        Ejecutar("UPDATE carreras SET fecha = '06-07' WHERE nombre = 'Vuelta de prueba' AND fecha = '01-01'");
    }

    private SqliteCommand Orden(string sql, object[] valores)
    {
        var orden = _conexion.CreateCommand();
        orden.CommandText = sql;
        // Los parametros se llaman $a, $b, $c... en el mismo orden que los valores.
        for (int i = 0; i < valores.Length; i++)
            orden.Parameters.AddWithValue("$" + (char)('a' + i), valores[i]);
        return orden;
    }

    private void Ejecutar(string sql, params object[] valores)
    {
        using var orden = Orden(sql, valores);
        orden.ExecuteNonQuery();
    }

    private List<T> Leer<T>(string sql, Func<SqliteDataReader, T> fila, params object[] valores)
    {
        using var orden = Orden(sql, valores);
        using var lector = orden.ExecuteReader();
        var lista = new List<T>();
        while (lector.Read()) lista.Add(fila(lector));
        return lista;
    }

    public void Dispose() => _conexion.Dispose();
}
