using Sycling.Core;

namespace Sycling.Datos;

/// <summary>Crea una base de equipos y ciclistas inventados. La misma semilla da la misma base.</summary>
public static class Generador
{
    public const int EquiposProTour = 18, EquiposContinental = 22;
    public const int PlantillaProTour = 16, PlantillaContinental = 11;

    private sealed record Pais(string Codigo, int Peso, int Calidad, string Nombres, string Apellidos);

    private static readonly Pais[] Paises =
    [
        new("BEL", 14, 3, "Arne Bram Cedric Dries Jelle Jonas Kobe Lars Lennert Maarten Milan Niels Quinten Robbe Senne Stijn Thibau Wout",
            "Aerts Bogaert Claes Coppens Declercq DeSmet Goossens Hermans Jacobs Lambrecht Maes Mertens Peeters Segers Smets Verbeke Vermeulen Willems Wouters Verstraete Michiels Pauwels"),
        new("FRA", 14, 3, "Adrien Baptiste Clément Dorian Enzo Florian Gaël Hugo Julien Killian Léo Mathis Nathan Quentin Romain Théo Valentin Yann",
            "Arnaud Barbier Carpentier Dumont Fabre Garnier Girard Lacroix Lefèvre Marchand Mercier Moreau Perrin Renard Rolland Roussel Vasseur Vidal Chevalier Leclerc Masson Bailly"),
        new("ESP", 13, 3, "Adrián Álvaro Carlos Daniel David Diego Hugo Iker Javier Jorge Mario Pablo Raúl Rubén Sergio Unai Víctor Xabier",
            "Abad Barreiro Calvo Castaño Echave Ferrer Garrido Herrera Iriarte Lozano Ochoa Pardo Quintana Robles Salas Toledano Urrutia Valcárcel Zubiri Aranda Benítez Cuesta"),
        new("ITA", 13, 3, "Alessio Andrea Davide Edoardo Elia Federico Filippo Gabriele Giacomo Lorenzo Luca Matteo Mattia Nicolò Pietro Riccardo Simone Tommaso",
            "Baldini Bellini Caruso Colombo Conti Esposito Fabbri Ferrara Galli Gentile Leone Marchetti Marini Monti Pellegrini Rinaldi Rossi Sartori Villa Zanetti Bianchi Greco"),
        new("NED", 12, 3, "Bas Bram Daan Gijs Jasper Jelmer Joris Koen Luuk Mees Niek Rick Ruben Sander Sem Stan Thijs Timo",
            "Bakker Bos Brouwer DeBoer DeGroot Dekker Hendriks Jansen Kuiper Meijer Mulder Peters Postma Smit Visser Vos Willemsen Kok Schouten Verhoef Blom Kramer"),
        new("COL", 9, 3, "Andrés Brayan Camilo Cristian Diego Edwin Esteban Fabián Jhonatan Julián Kevin Mateo Nelson Santiago Sebastián Wilmar Yeison Duván",
            "Acevedo Arango Bedoya Cárdenas Castrillón Duarte Gaviria Giraldo Henao Londoño Montoya Ospina Patiño Restrepo Rincón Salazar Vargas Zapata Buitrón Cifuentes Parra Rojas"),
        new("USA", 8, 3, "Aaron Blake Brandon Caleb Carter Chase Colby Cole Dylan Ethan Hunter Logan Mason Owen Riley Spencer Travis Tyler",
            "Adams Bennett Brooks Carlson Coleman Dawson Ellis Foster Grant Hayes Howard Jensen Kramer Miller Parker Reed Sawyer Walsh Barrett Holland Norris Price"),
        new("GBR", 5, 1, "Alfie Archie Callum Connor Ewan Finlay Harry Jack Lewis Owen Rhys Toby",
            "Ashworth Barker Clarke Fletcher Gibson Harper Lambert Mason Porter Sutton Turner Whitaker"),
        new("DEN", 4, 2, "Anders Emil Frederik Kasper Magnus Mads Mikkel Rasmus Søren Tobias",
            "Andersen Christensen Jensen Kjær Larsen Lund Mortensen Nielsen Poulsen Skov"),
        new("GER", 4, 1, "Ben Felix Jannik Jonas Lukas Max Moritz Niklas Paul Tim",
            "Albrecht Brandt Fischer Hartmann Keller Krüger Schäfer Vogel Weber Winter"),
        new("AUS", 3, 1, "Angus Blake Cooper Flynn Jai Lachlan Riley Zac",
            "Ashby Coates Dalton Harrow Kerr Lawson Reid Sinclair"),
        new("SLO", 2, 3, "Aljaž Domen Gal Jaka Luka Matic Nejc Žiga",
            "Golob Kos Kranjc Mlakar Novak Vidmar Zupan Žagar"),
        new("SUI", 2, 1, "Fabian Joel Luca Marc Nils Reto Silvan Yannick",
            "Baumann Frei Huber Keiser Meier Roth Steiner Zbinden"),
        new("NOR", 2, 2, "Andreas Eirik Håkon Jonas Sindre Tord",
            "Bakke Dahl Haugen Lie Solberg Strand"),
        new("POR", 2, 0, "Afonso André Diogo Gonçalo Rafael Tiago",
            "Carvalho Figueiredo Lopes Matias Pinto Seabra"),
        new("POL", 1, 0, "Bartek Kacper Mateusz Piotr Szymon", "Kowalski Lis Mazur Nowak Wilk"),
        new("ECU", 1, 2, "Alexis Byron Darwin Jefferson Richard", "Cepeda Chalapud Guamán Quishpe Tipán"),
    ];

    private static readonly (string Nombre, string Pais)[] ProTour =
    [
        ("Montaña Azul", "ESP"), ("Ribera Roja", "ESP"), ("Meseta Verde", "ESP"), ("Norte Negro", "ESP"),
        ("Sol de Levante", "ESP"), ("Atlántico", "POR"), ("Sierra Violeta", "COL"), ("Llanura Blanca", "GER"),
        ("Nordzee Cycling", "NED"), ("Flandria Works", "BEL"), ("Lumière Vélo", "FRA"), ("Alpes Conquête", "FRA"),
        ("Squadra Aurora", "ITA"), ("Dolomiti Corse", "ITA"), ("Oranje Wind", "NED"), ("Polder Team", "BEL"),
        ("Frontier Racing", "USA"), ("Andes Cumbre", "COL"),
    ];

    private static readonly (string Nombre, string Pais)[] Continental =
    [
        ("Duero Team", "ESP"), ("Ebro Cycling", "ESP"), ("Cantábrico", "ESP"), ("Tramuntana", "ESP"),
        ("Mistral Continental", "FRA"), ("Bretagne Jeunes", "FRA"), ("Ardennes Devo", "BEL"), ("Kempen Talent", "BEL"),
        ("Veneto Giovani", "ITA"), ("Toscana Pedale", "ITA"), ("Zeeland Devo", "NED"), ("Rocky Mountain Project", "USA"),
        ("Café de Altura", "COL"), ("Antioquia Joven", "COL"), ("Fiordo Team", "NOR"), ("Baltic Wheels", "DEN"),
        ("Alpine Swiss Devo", "SUI"), ("Southern Cross", "AUS"), ("Lusitania", "POR"), ("Tatra Cycling", "POL"),
        ("Highlands Devo", "GBR"), ("Rhein Nachwuchs", "GER"),
    ];

    private static readonly string[] Colores =
        ["#1e63d6", "#d62828", "#2a9d4b", "#222222", "#f4a300", "#12a5b8", "#7b3fbf", "#e8e8e8",
         "#ff6f00", "#0b3d91", "#e83e8c", "#7a1f2b", "#8bc34a", "#ffd600", "#4fc3f7", "#6d4c41"];

    // escalador, rodador, sprint, energia, resistencia, habilidad, recuperacion, peso, altura
    private static readonly int[][] Perfiles =
    [
        [75, 70, 55, 68, 75, 68, 73, 65, 178],   // lider
        [44, 66, 80, 74, 52, 72, 55, 74, 181],   // sprinter
        [78, 52, 46, 62, 68, 58, 66, 60, 173],   // escalador
        [50, 77, 58, 60, 72, 62, 62, 75, 185],   // rodador
        [56, 74, 64, 72, 68, 72, 62, 72, 181],   // clasicomano
        [70, 58, 48, 60, 68, 60, 68, 62, 175],   // escalador
        [58, 62, 54, 56, 66, 60, 64, 68, 179],   // gregario
    ];

    public static Liga Liga(int semilla = 1)
    {
        var azar = new Random(semilla);
        var usados = new HashSet<string>();
        var equipos = new List<Equipo>();

        void Crear((string Nombre, string Pais) base_, CategoriaEquipo categoria, int plantilla, int indice)
        {
            var corredores = Enumerable.Range(0, plantilla)
                .Select(i => Ciclista(azar, usados, base_.Pais, categoria, Perfiles[i % Perfiles.Length]))
                .ToArray();
            // Los ocho primeros conservan los colores de siempre.
            string color = Colores[indice % Colores.Length];
            string color2 = Colores[(indice + 3 + indice / Colores.Length) % Colores.Length];
            equipos.Add(new Equipo(base_.Nombre, color, color2, (Maillot)azar.Next(6), categoria, base_.Pais, corredores));
        }

        for (int i = 0; i < ProTour.Length; i++) Crear(ProTour[i], CategoriaEquipo.ProTour, PlantillaProTour, i);
        for (int i = 0; i < Continental.Length; i++)
            Crear(Continental[i], CategoriaEquipo.Continental, PlantillaContinental, ProTour.Length + i);
        return new Liga(equipos.ToArray());
    }

    private static Ciclista Ciclista(Random azar, HashSet<string> usados, string paisEquipo,
        CategoriaEquipo categoria, int[] perfil)
    {
        // Algo menos de la mitad son del pais del equipo.
        var pais = azar.NextDouble() < 0.4 ? Paises.First(p => p.Codigo == paisEquipo) : AlAzar(azar);
        var nombres = pais.Nombres.Split(' ');
        var apellidos = pais.Apellidos.Split(' ');
        string nombre = "";
        for (int intento = 0; nombre == "" || !usados.Add(nombre); intento++)
        {
            nombre = $"{nombres[azar.Next(nombres.Length)]} {apellidos[azar.Next(apellidos.Length)]}";
            if (intento > 40) nombre += $" {apellidos[azar.Next(apellidos.Length)]}";   // dos apellidos
        }

        int edad = 19 + (azar.Next(19) + azar.Next(19)) / 2;
        int nivel = (categoria == CategoriaEquipo.ProTour ? 3 : -8) + pais.Calidad
            - (edad < 23 ? 4 : 0) - (edad > 34 ? 3 : 0);
        int Valor(int i) => Math.Clamp(perfil[i] + nivel + azar.Next(-7, 8), 30, 92);
        // Cuanto mas joven, mas margen de mejora.
        int potencial = edad <= 22 ? azar.Next(5, 11) : edad <= 27 ? azar.Next(3, 10) : azar.Next(1, 7);
        int altura = perfil[8] + azar.Next(-6, 7);

        return new Ciclista
        {
            Nombre = nombre,
            Nacionalidad = pais.Codigo,
            Edad = edad,
            Potencial = potencial,
            AlturaCm = altura,
            PesoKg = perfil[7] + (altura - perfil[8]) / 2 + azar.Next(-3, 4),
            Forma = azar.Next(35, 66),
            TemperaturaIdeal = azar.Next(14, 29),
            Piel = 1 + azar.Next(4),
            Pelo = 1 + azar.Next(3),
            Vello = (VelloFacial)Math.Max(0, azar.Next(7) - 3),
            Atributos = new Atributos
            {
                Escalador = Valor(0), Rodador = Valor(1), Sprint = Valor(2), Energia = Valor(3),
                Resistencia = Valor(4), Habilidad = Valor(5), Recuperacion = Valor(6),
            },
            Bicicleta = new Bicicleta
            {
                PesoKg = 7.5, Platos = [38, 54], Pinones = [10, 11, 12, 13, 14, 15, 17, 19, 21, 24, 27, 30],
            },
        };
    }

    private static Pais AlAzar(Random azar)
    {
        int n = azar.Next(Paises.Sum(p => p.Peso));
        foreach (var p in Paises)
            if ((n -= p.Peso) < 0) return p;
        return Paises[0];
    }

    public static IReadOnlyList<string> Nacionalidades => Paises.Select(p => p.Codigo).ToList();
}
