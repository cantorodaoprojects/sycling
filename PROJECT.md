# SYCLING

Videojuego y simulador de ciclismo en carretera cuyo punto fuerte es la simulación, en especial la gestión del esfuerzo del ciclista. Proyecto personal: el autor diseña y prueba; el código lo escribe Claude.

- [Cómo se trabaja](#cómo-se-trabaja) · [Tecnología](#tecnología) · [Modelo de juego](#modelo-de-juego) · [Versiones](#versiones) · [Features deseadas](#features-deseadas)

## Cómo se trabaja

- Pasos cortos y jugables, con versiones planificadas antes de empezar.
- `main` siempre compila y pasa las pruebas. Cada paso va en su rama (p. ej. `v04-paso-9-idiomas`).
- Al terminar un paso: `git merge --no-ff`, etiqueta, `push` y borrar la rama.
- Etiquetas: pasos de la 0.1 `v0.0.x`, de la 0.2 `v0.1.x`, de la 0.3 `v0.2.x`, de la 0.4 `v0.3.x`. Cada versión cierra con `vX.Y.0`.
- Regla principal: toda la simulación vive en `Sycling.Core`, sin depender de Godot, para probarla sin abrir el juego.

## Tecnología

| Área | Elección |
|---|---|
| Motor | Godot 4.8 (versión .NET) |
| Lenguaje | C# sobre .NET 10 |
| Gráficos | 2D de Godot |
| Audio | El integrado en Godot (`.ogg` en `data/musica`) |
| Datos | SQLite; `data/` solo aporta los datos de partida |
| Idiomas | `Sycling.Core/Idiomas/*.json` (es, en, fr) |
| Pruebas | xUnit |
| Sistema | Windows (ejecutable con `exportar.ps1`) |

```
Sycling.Core/    simulación: física, fisiología, pelotón, IA, cronos, textos
Sycling.Datos/   base de datos, generador de equipos y convocatorias
Sycling.Tests/   pruebas
Sycling.Cli/     consola: simular una etapa, sprint de ejemplo y ver equipos (en español)
game/            interfaz en Godot
data/            etapas, ciclista y planes de partida
```

### Idiomas
- Ningún texto visible se escribe en el código: se usa `Txt("clave")` y la clave existe en los tres ficheros (hay una prueba que lo exige).
- Para añadir un idioma: copiar `es.json`, traducirlo y sumarlo a `Textos.Disponibles`.
- Los nombres que están en la base de datos (etapas, carreras, equipos, corredores) no se traducen.

## Modelo de juego

Estado actual. Los números son de partida y se ajustarán al balancear.

### Controles
- Platos 38/54 y piñones 10-30 (10, 11, 12, 13, 14, 15, 17, 19, 21, 24, 27, 30). Metros por pedalada = plato / piñón × 2,105.
- Intensidad 1 a 10 y postura (de pie, sentado, acoplado). Tiempo x1, x5, x20 y pausa.

| Nivel | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| % del umbral | 45 | 55 | 65 | 75 | 85 | 95 | 105 | 130 | 190 | máximo |

- Cadencia cómoda: sentado 80-100 rpm, de pie 60-90, sprint 90-120. Por encima de 130 no se pedalea. Fuera del rango se pierde potencia y sube el coste.
- Cadencia y potencia cambian de forma progresiva.

### Física
```
v_aire  = v + viento · cos(dirección_viento − rumbo)
P_rueda = v × (Crr·m·g·cosθ + m·g·sinθ + ½·ρ·CdA·v_aire·|v_aire| + m·a)
P_pedal = P_rueda / 0,975
```
- CdA: sentado 0,32; acoplado 0,26; de pie 0,40. Bici de crono: resistencia del aire × 0,85.
- Crr: 0,0050 carretera pequeña, 0,0045 mediana, 0,0040 nacional. El aire pierde densidad con la altitud.
- Rebufo: ahorra 30 % tras uno, 38 % tras 2-4, 45 % tras 5-14 y 50 % tras más; entero hasta 2 m, nada a 8 m, y el viento lateral lo reduce hasta la mitad.
- Curvas (giro de 20° o más): velocidad según giro, carretera y habilidad, con frenado automático. En bajada, máximo de 60 a 100 km/h según habilidad.

### Ciclista
| Atributo (0-100) | Afecta a |
|---|---|
| Escalador / Rodador | Potencia sostenida en subida / en llano: (2 + 3,5·atributo/100) W/kg |
| Sprint | Potencia máxima |
| Energía | Tamaño de la barra de ataques |
| Resistencia | Tamaño de la barra de etapa |
| Habilidad | Curvas y descensos |
| Recuperación | Cuánto descansa entre etapas |

Además: peso, peso de la bici, forma (0-100), temperatura ideal, nacionalidad, edad, potencial (1-10) y aspecto (piel 4, pelo 3, vello facial, altura; de altura y peso salen 3 tallas y 2 complexiones).

### Energía y pulso
- **Estamina (amarilla, etapa):** solo baja. Cerca del umbral cuesta vez y media; por encima, dos veces y media. Por debajo del 40 % se pierde hasta un 25 % de potencia.
- **Energía (roja, ataques):** se gasta por encima del umbral y se recupera por debajo del 90 %. Con poca estamina no se llena del todo; casi vacía, cuesta hasta un 8 % más mantener el ritmo.
- **Avituallamiento:** agua y sales (+35 % de ataques), geles (+15 % de etapa); cada 10 minutos como mucho y nunca en los últimos 5 km. El coche va tras cada grupo.
- Pulso entre 120 y 190, con retraso de unos 30 s y deriva en esfuerzos largos.
- **Motivación:** multiplica la potencia entre 0,95 y 1,04 según la forma y la temperatura. **Cansancio** entre etapas: hasta −6 %.

### Carrera y pelotón
- Tiran unos pocos (4 o 5 de los equipos interesados, relevos de 30 s); los demás van en trenes de equipo. En los últimos 5 km suben los que se juegan el sprint. Nadie persigue a un compañero.
- Colocación: cabeza, medio o cola. Al recolocarse se calculan vatios y gasto; si no alcanza, no se llega.
- **Como ciclista:** conduces el tuyo y das órdenes (libre, tirar, proteger, avituallar). **Como equipo:** controlas a todos (automático o manual).
- IA: la dificultad cambia cuándo deciden (reacción, ataques, caza, sprint), nunca las fuerzas. Papeles: líder, sprinter, escalador, rodador, gregario.
- Niveles: 1 (18 ProTour + 2 invitados × 9 = 180), 2 (8 + 8 × 7 = 112), 3 (12 continentales × 6 = 72). Convocatoria una vez por carrera.
- Clasificaciones: etapa, general y equipos (tres mejores). Mismo tiempo si se llega a menos de 3 s. Libro `.xlsx` en `Documentos/SYCLING`, con una pestaña por etapa y por clasificación.
- Cronos: individual y por equipos (marca el cuarto), con tres puntos de control.

### Metas y puntos
- Cada etapa en línea tiene meta volante y cimas (HC, 1ª a 4ª según los metros que suben: 700, 450, 300, 150). Se sacan del perfil o se escriben en el editor.
- Montaña: puntos en las cimas. Puntos: metas volantes y llegada (no en la crono por equipos).
- La versión que muestra el menú es `config/version` de `game/project.godot`: se sube al cerrar cada versión.
- Puntos UCI al acabar la carrera: nivel 1 de varios días (ProTour), clásicas y carreras de niveles 2 y 3 (semana), con factor 100/75/50 % por nivel. La tabla se edita en el editor.

### Etapas
```json
{ "nombre": "Prueba", "tipo": "EnLinea", "temperatura": 20, "region": "León", "mes": 6,
  "viento": { "velocidad": 18, "direccion": 270 },
  "puntos": [ { "x": 0, "y": 0, "altitud": 50, "carretera": 3 } ] }
```
- `x`, `y`, `altitud` en metros. `carretera`: 1 pequeña, 2 mediana, 3 nacional, para el tramo que empieza en el punto.
- `direccion` del viento: desde dónde sopla (0 = norte; 90 = este). Constante en toda la etapa.
- `tipo`: `EnLinea`, `CronoIndividual` o `CronoEquipos`.
- En el editor se escriben como segmentos: `km; pendiente; rumbo; carretera`.

## Versiones

### Versión 0.1: terminar una etapa en solitario ✔

#### Contexto de la versión
Una etapa sin rivales, controlando desarrollo, intensidad y postura, viendo velocidad, cadencia, vatios, pulsaciones y energía, con viento desde el principio. Quedaban fuera: IA de rivales, carreras por etapas, 3D, carrera deportiva y multijugador.

Decisiones: viento incluido; avituallamiento más adelante, por estrategia e interactividad; frenado automático (manual solo si se pide); importar recorridos GPX más adelante y con poca prioridad; las etapas de prueba las genera Claude. El rebufo se probaba con un selector (solo, a rueda, en grupo).

#### Pasos de desarrollo
- [x] 0. Preparación: .NET 10, Godot 4.8 .NET, Git y estructura.
- [x] 1. Modelos, cargados desde JSON y validados.
- [x] 2. Física con paso de tiempo fijo (250 W, 78 kg: unos 37 km/h en llano y 13 km/h al 8 %).
- [x] 3. Fisiología: intensidad, cadencia, reserva, fatiga y pulso.
- [x] 4. Simulador de consola con planes (`data/planes/*.json`: órdenes por km con intensidad, postura, rebufo y, opcionalmente, marcha) y CSV.
- [x] 5. Interfaz mínima en Godot.
- [x] 6. Dibujo de la etapa.
- [x] 7. Curvas y descensos.
- [x] 8. Tres etapas, resultados y ejecutable para Windows.

### Versión 0.2: correr contra otros ✔

#### Contexto de la versión
8 equipos de 6 corredores; el jugador maneja uno. Menú con carrera por etapas, opciones y salir (la carrera profesional, desactivada). Vista 2D del pelotón.

#### Pasos de desarrollo
- [x] 1. Afinar la base: energía, transiciones, curvas y motivación.
- [x] 2. Base de datos SQLite.
- [x] 3. Menú principal y opciones (resolución, música).
- [x] 4. Pelotón y rebufo según la posición.
- [x] 5. Vista de carrera: grupos, distancias y tu corredor.
- [x] 6. IA de rivales: 6a rebufo por distancia, viento lateral, huecos al atacar y carriles; 6b decisiones, sprint y dificultad.
- [x] 7. Carrera por etapas: selección, recuperación, clasificaciones y exportación.

### Versión 0.3: interfaz, editor y calendario ✔

#### Contexto de la versión
Mandar sobre todo el equipo con una pantalla más clara: menos datos arriba, sin metros de desarrollo, transmisión dibujada, carreteras según su tipo y base de datos editable.

#### Pasos de desarrollo
- [x] 1. Pantalla despejada; perfil de la etapa y «lo que viene» uno al lado del otro.
- [x] 2. Panel del equipo y órdenes; platos, cadena y piñones.
- [x] 3. Carretera: tipos de vía, curvas y rosa de los vientos.
- [x] 4. Editor de equipos, ciclistas y etapas; la base de datos manda.
- [x] 5. Calendario y carreras; veleta e iconos; porcentajes solo en depuración (F3).

### Versión 0.4: un pelotón de verdad (en curso)

#### Contexto de la versión
40 equipos inventados, pelotones de hasta 180, comportamiento de equipo, dos energías, avituallamiento, cronos y varios idiomas.

#### Pasos de desarrollo
- [x] 1. Base de datos ampliada: 18 ProTour y 22 Continental, plantillas sin límite, dos colores y maillot; nacionalidad (más y mejores de las grandes naciones), edad, potencial y aspecto, generados por `Generador`.
- [x] 2. Niveles, convocatorias y calendario con filtro (un día, vueltas, grandes vueltas).
- [x] 3. Gran pelotón (unido al 4).
- [x] 4. Pelotón realista.
- [x] 5. Dos barras de energía.
- [x] 6. Avituallamiento y los dos modos de juego; indicadores de pulso y potencia.
- [x] 7. Interfaz de gestión: seguir a cualquier corredor, estrella en los líderes rivales, barras Estamina y Energía, pulso, vatios, cadencia, ficha e iconos.
- [x] 8. Cronos y cuatro etapas más largas, con curvas también subiendo.
- [x] 9. Idiomas (español, inglés y francés), orden de este documento y avisos de las pruebas.
- [x] 10. Metas volantes y puertos, clasificaciones de montaña y por puntos, puntos UCI editables y veleta corregida.
- [x] 10b. Tablas combinadas (etapa por tiempos con sus puntos, y generales), puntos UCI solo al final de la carrera, libro Excel con pestañas y versión en el menú. La clasificación UCI anual queda para el modo carrera. Cierra la 0.4.

## Features deseadas

### Engine y mecánicas
- En los puertos muchos llegan casi sin energía solo por seguir: revisar el balance.
- En automático, quien no tenga ritmo (sobre todo un gregario) debe descolgarse antes de vaciarse.
- Comparar las tres dificultades y ajustar la IA cuando haya muchas partidas jugadas.
- Motivación dinámica: la parte calculada de ahora más una parte aleatoria durante la etapa, para resultados inesperados.
- Longitud de las etapas: las cortas sirven para partidas rápidas; las reales (150 km) piden revisar energía, fatiga y avituallamiento.
- Carreteras con trazado curvo de verdad, no solo esquinas redondeadas.
- Frenado manual en los descensos.
- Importar recorridos (GPX).

### Interfaz
- Rediseñar el panel de órdenes (libre, tirar, proteger…).
- Las barras de un rival solo visibles si un corredor tuyo lo observa (ahora se ven siempre).

### Gráficos
- El 2D es la vista principal; el 3D no es prioridad. Referencia: Super Tour 3, mejorándolo.
- Vistas cenital, lateral y quizá isométrica. Pendiente decidir pixel-art o cartoon.
- Laterales con edificios, árboles, campos, rocas en montaña y público (junto a edificios y en subidas, no en bajadas).
- Maillots con sus dos colores y diseño.
- Ciclistas según su aspecto y talla (se dibujarán en el hueco de la ficha).
- Animación según esfuerzo y pulsaciones: enseñar los dientes, moverse más sobre la bici.

### Carrera profesional
- Calendario de temporada, carreras de un día, de varios días y las tres grandes.
- Modo carrera = modo «manager», con temporadas alineadas con los años naturales.
- Clasificación UCI anual: se suman los puntos de cada carrera (las tablas de puntos ya existen).
- Edad y proyección dinámica (1-10): mejora con buenos resultados; empeora con lesiones, dopaje o malos resultados.
- Estado de forma y cansancio acumulado en la temporada, según las etapas y la energía con la que se llega.
- Fichajes, salarios y contratos.
- Entrenamientos, algunos con dopaje: corredor «corrupto», descalificable en los controles (ganador de etapa y quizá los 10 primeros de la general).

### Datos y otros
- Generar distintas bases de datos de fantasía desde el juego.
- Multijugador.
