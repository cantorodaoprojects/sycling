using System.Text.Json;
using Microsoft.Data.Sqlite;
using Sycling.Core;

namespace Sycling.Datos;

public sealed record Corredor(int Dorsal, string Equipo, Ciclista Ciclista, string Color);
public sealed record Equipo(string Nombre, string Color, Ciclista[] Corredores);
public sealed record Liga(Equipo[] Equipos);

/// <summary>Equipos, ciclistas, etapas y carreras en un fichero SQLite.</summary>
public sealed class BaseDatos : IDisposable
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private readonly SqliteConnection _conexion;

    public BaseDatos(string ruta)
    {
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
    }

    /// <summary>Sustituye todos los equipos y ciclistas por los del fichero.</summary>
    public void ImportarEquipos(string json)
    {
        var liga = JsonSerializer.Deserialize<Liga>(json, Json)
            ?? throw new DatosInvalidosException("No hay equipos.");
        using var transaccion = _conexion.BeginTransaction();
        Ejecutar("DELETE FROM equipos");
        int dorsal = 1;
        foreach (var equipo in liga.Equipos)
        {
            Ejecutar("INSERT INTO equipos (nombre, color) VALUES ($a, $b)", equipo.Nombre, equipo.Color);
            foreach (var c in equipo.Corredores)
            {
                var ficha = JsonSerializer.Serialize(c);
                Carga.Ciclista(ficha);   // rechaza datos fuera de rango
                Ejecutar("INSERT INTO ciclistas (dorsal, equipo_id, nombre, ficha) " +
                    "VALUES ($a, (SELECT id FROM equipos WHERE nombre = $b), $c, $d)",
                    dorsal++, equipo.Nombre, c.Nombre, ficha);
            }
        }
        transaccion.Commit();
    }

    /// <summary>Anade la etapa, o la actualiza si ya existe esa clave.</summary>
    public void ImportarEtapa(string clave, string json)
    {
        Carga.Etapa(json);
        Ejecutar("INSERT INTO etapas (clave, ficha) VALUES ($a, $b) " +
            "ON CONFLICT(clave) DO UPDATE SET ficha = excluded.ficha", clave, json);
    }

    public void GuardarCarrera(string nombre, params string[] claves)
    {
        using var transaccion = _conexion.BeginTransaction();
        Ejecutar("DELETE FROM carreras WHERE nombre = $a", nombre);
        Ejecutar("INSERT INTO carreras (nombre) VALUES ($a)", nombre);
        for (int i = 0; i < claves.Length; i++)
            Ejecutar("INSERT INTO carrera_etapas (carrera_id, orden, etapa_id) VALUES (" +
                "(SELECT id FROM carreras WHERE nombre = $a), $b, (SELECT id FROM etapas WHERE clave = $c))",
                nombre, i + 1, claves[i]);
        transaccion.Commit();
    }

    public IReadOnlyList<Corredor> Corredores() => Leer(
        "SELECT c.dorsal, e.nombre, c.ficha, e.color FROM ciclistas c JOIN equipos e ON e.id = c.equipo_id ORDER BY c.dorsal",
        f => new Corredor(f.GetInt32(0), f.GetString(1), Carga.Ciclista(f.GetString(2)), f.GetString(3)));

    public IReadOnlyList<Etapa> Etapas() => Leer(
        "SELECT ficha FROM etapas ORDER BY clave", f => Carga.Etapa(f.GetString(0)));

    public IReadOnlyList<string> Carreras() => Leer(
        "SELECT nombre FROM carreras ORDER BY nombre", f => f.GetString(0));

    public IReadOnlyList<Etapa> EtapasDe(string carrera) => Leer(
        "SELECT e.ficha FROM carrera_etapas x JOIN etapas e ON e.id = x.etapa_id " +
        "JOIN carreras c ON c.id = x.carrera_id WHERE c.nombre = $a ORDER BY x.orden",
        f => Carga.Etapa(f.GetString(0)), carrera);

    /// <summary>Carga lo que hay en la carpeta data/.</summary>
    public void ImportarCarpeta(string carpeta)
    {
        ImportarEquipos(File.ReadAllText(Path.Combine(carpeta, "equipos.json")));
        var ficheros = Directory.GetFiles(Path.Combine(carpeta, "etapas"), "?-*.json").Order().ToArray();
        foreach (var f in ficheros)
            ImportarEtapa(Path.GetFileNameWithoutExtension(f), File.ReadAllText(f));
        GuardarCarrera("Vuelta de prueba", ficheros.Select(f => Path.GetFileNameWithoutExtension(f)!).ToArray());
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
