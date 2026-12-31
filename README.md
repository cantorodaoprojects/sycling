# SYCLING

Videojuego y simulador de ciclismo en carretera, centrado en **cómo gestiona el esfuerzo cada ciclista**: desarrollo, intensidad, postura, rebufo, viento y energía.

Está en desarrollo (versión 0.4), en español, inglés y francés. Es un proyecto personal, hecho por gusto.

## Reconocimiento

SYCLING admira el trabajo de **Pro Cycling Manager**, la saga de Cyanide Studio que nació en 2001 como *Cycling Manager*. Son más de dos décadas de edición tras edición, levantadas por su equipo desde mucho antes de que existiera la programación asistida por IA, y con una maestría en la gestión de equipos que es una referencia para cualquiera que se acerque a este género.

Lo que SYCLING intenta aportar es una mirada ligeramente distinta: poner el foco en la gestión del esfuerzo del ciclista dentro de la carrera.

SYCLING es independiente: no está afiliado a Cyanide Studio ni a sus editores, y no usa sus nombres, datos ni materiales en el juego. Todos sus equipos y corredores son inventados.

## Cómo se ha hecho

La idea, el diseño y las pruebas son del autor. El código se ha escrito con ayuda de una IA (Claude, de Anthropic).

## Requisitos

- Windows
- .NET 10 SDK
- Godot 4.8 (versión .NET)

## Jugar

```powershell
dotnet test
dotnet build game\Sycling.Game.csproj
godot --path game
```

## Estructura

| Carpeta | Contenido |
|---|---|
| `Sycling.Core` | Simulación: física, fisiología, pelotón, IA |
| `Sycling.Datos` | Base de datos SQLite y generador de equipos |
| `Sycling.Tests` | Pruebas |
| `Sycling.Cli` | Herramientas de consola |
| `game` | Interfaz en Godot |
| `data` | Etapas de partida |

El plan de desarrollo está en [PROJECT.md](PROJECT.md).
