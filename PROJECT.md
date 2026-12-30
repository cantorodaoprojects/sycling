# SYCLING

Videojuego de ciclismo cuyo punto fuerte es la simulación.

## 1. Objetivo de la versión 0.1

Terminar una etapa en solitario, sin rivales, controlando desarrollo, intensidad y postura, y viendo velocidad, cadencia, vatios, pulsaciones y energía, con viento desde el principio.

**Fuera de la 0.1:** IA de rivales, carreras por etapas, gráficos 3D, carrera deportiva, multijugador.

## 2. Tecnología

| Área | Elección |
|---|---|
| Motor | Godot 4.8 (versión .NET) |
| Lenguaje | C# sobre .NET 10 |
| Gráficos | 2D de Godot: perfil de altimetría y vista lateral |
| Audio | El integrado en Godot |
| Datos | Ficheros JSON; SQLite cuando haya carreras y temporadas |
| Pruebas | xUnit |
| Control de versiones | Git |
| Sistema | Windows |

### Estructura

```
sycling/
  Sycling.Core/    simulación en C# puro, sin depender de Godot
  Sycling.Tests/   pruebas de la física y la fisiología
  Sycling.Cli/     simula una etapa en consola y exporta CSV
  game/            proyecto Godot (solo interfaz y dibujo)
  data/            etapas y ciclistas en JSON
```

Regla principal: toda la simulación vive en `Core`. Así se puede probar y ajustar sin abrir el juego.

## 3. Modelo de juego

### 3.1 Controles
- **Platos:** 38 / 54.
- **Piñones (12v, 10-30):** 10, 11, 12, 13, 14, 15, 17, 19, 21, 24, 27, 30.
- **Intensidad:** 1 a 10.
- **Postura:** de pie, sentado, acoplado.
- **Modo de prueba de rebufo:** solo/tirando, a rueda de uno, en grupo (sin rivales reales).
- **Tiempo:** x1, x5, x20 y pausa.

### 3.2 Intensidad (valores iniciales, a ajustar)

La intensidad es el esfuerzo pedido, como % de la potencia umbral (FTP) del ciclista.

| Nivel | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| % FTP | 45 | 55 | 65 | 75 | 85 | 95 | 105 | 130 | 190 | máximo |

La potencia real puede ser menor que la pedida por fatiga, energía agotada o cadencia inadecuada.

### 3.3 Desarrollo y cadencia
- Metros por pedalada = plato / piñón × 2,105 m (rueda).
- Cadencia = velocidad / metros por pedalada.
- Rango cómodo sentado: 80-100 rpm. De pie: 60-90 rpm. En nivel 10 (sprint): 90-120 rpm. Por encima de 130 rpm no se puede pedalear (rueda libre).
- Fuera del rango se pierde potencia y sube el coste. Esto es lo que da sentido a cambiar de marcha.

### 3.4 Postura

| Postura | CdA inicial (m²) | Efecto |
|---|---|---|
| Sentado | 0,32 | Referencia |
| Acoplado | 0,26 | Más aerodinámico, algo menos de potencia |
| De pie | 0,40 | Más potencia máxima, más gasto |

### 3.5 Física

```
v_aire  = v + viento · cos(dirección_viento − rumbo_del_tramo)
P_rueda = v × (Crr·m·g·cosθ + m·g·sinθ + ½·ρ·CdA·v_aire·|v_aire| + m·a)
P_pedal = P_rueda / 0,975
```

Rebufo (reducción de la resistencia del aire, valores iniciales): a rueda de uno 30 %, en grupo 45 %, tirando 0 %.

El viento de cara frena, el de cola ayuda y depende del rumbo de cada tramo. El efecto del viento lateral (abanicos) se deja para cuando haya rivales.

La rodadura (Crr) depende de la carretera: 0,0050 pequeña, 0,0045 mediana, 0,0040 nacional. El aire pierde densidad con la altitud.

En los descensos se puede dejar de pedalear. La velocidad en curva la limitan el radio y la habilidad.

### 3.6 Atributos del ciclista (0-100)

| Atributo | Afecta a |
|---|---|
| Escalador | Potencia sostenida en pendiente |
| Rodador | Potencia sostenida en llano |
| Sprint | Potencia máxima |
| Energía | Tamaño de la reserva anaeróbica (W') |
| Resistencia | Cuánto baja la FTP con las horas |
| Habilidad | Velocidad en curvas y descensos |
| Recuperación | Recarga entre etapas (sin uso en 0.1) |

Además hacen falta **peso del ciclista** y **peso de la bici**, imprescindibles para la física.

### 3.7 Energía
Por encima de la FTP se gasta la reserva W'; por debajo se recarga poco a poco. Con la reserva a cero no se puede superar la FTP.

### 3.8 Pulsaciones
Rango unificado de 120 a 190. Suben y bajan con retraso respecto a la potencia (unos 30 segundos) y tienden a subir en esfuerzos largos.

### 3.9 Etapas

```json
{
  "nombre": "Prueba 1",
  "viento": { "velocidad": 18, "direccion": 270 },
  "puntos": [
    { "x": 0,    "y": 0,   "altitud": 50,  "carretera": 3 },
    { "x": 2000, "y": 0,   "altitud": 55,  "carretera": 3 },
    { "x": 3500, "y": 800, "altitud": 160, "carretera": 1 }
  ]
}
```

- `x`, `y` y `altitud` en metros.
- `carretera`: 1 pequeña, 2 mediana, 3 nacional. El tipo de un punto se aplica al tramo que empieza en él.
- `viento`: velocidad en km/h y dirección **desde** la que sopla, en grados (0 = norte, eje +y; 90 = este, eje +x). En la 0.1 es constante durante toda la etapa.
- Las etapas de prueba las genera Claude.
- De cada par de puntos salen la distancia, la pendiente y el giro respecto al tramo anterior.

### 3.10 Planes de carrera (simulador de consola)

`data/planes/*.json`: lista de órdenes, cada una válida desde su `desdeKm`, con `intensidad`, `postura`, `rebufo` y, si se quiere, `plato` y `pinon`. Sin ellos, el simulador elige la marcha para mantener la cadencia (solo en el simulador, no en el juego).

### 3.11 Curvas y descensos

Hay curva donde dos tramos se unen con un giro de 20° o más. La velocidad de paso depende del giro, de la carretera y de la habilidad, y el frenado es automático. En bajada, la habilidad limita también la velocidad máxima (de 60 a 100 km/h).

## 4. Pasos de desarrollo

- [x] **0. Preparación.** Instalar .NET 10, Godot 4.8 .NET y Git; crear la estructura (`game/` se crea en el paso 5).
  *Hecho cuando:* compila y pasa una prueba vacía.
- [x] **1. Modelos.** Ciclista, bicicleta, etapa, tramo, controles y estado.
  *Hecho cuando:* se cargan desde JSON y se rechazan datos erróneos.
- [x] **2. Física.** Velocidad a partir de potencia, pendiente y postura, con paso de tiempo fijo.
  *Hecho cuando:* con 250 W, 78 kg totales y sentado salen unos 37 km/h en llano y 13 km/h al 8 % sin viento, y el viento de cara y de cola cambian el resultado según el rumbo.
- [x] **3. Fisiología.** Intensidad, cadencia, W', fatiga y pulsaciones.
  *Hecho cuando:* un sprint vacía la reserva y después se recupera.
- [x] **4. Simulador de consola.** Recorrer una etapa con órdenes fijas y exportar CSV.
  *Hecho cuando:* los tiempos y las gráficas resultan creíbles.
- [x] **5. Interfaz mínima.** Controles, datos en pantalla y atajos de teclado.
  *Hecho cuando:* se puede pedalear y cambiar de marcha en tiempo real.
- [x] **6. Dibujo de la etapa.** Perfil, posición, pendiente actual y próxima.
- [x] **7. Curvas y descensos.** Límite de velocidad según radio y habilidad.
- [x] **8. Ajuste y cierre.** Tres etapas (llana, media montaña, montaña), pantalla de resultados y ejecutable para Windows.

## 5. Decisiones

- **Viento:** incluido en la 0.1.
- **Avituallamiento:** más adelante, para añadir estrategia e interactividad.
- **Frenos:** frenado automático en la 0.1; manual solo si se pide más adelante.
- **Importar recorridos (GPX):** más adelante, poco prioritario.

## 6. Flujo de Git

- `main` siempre compila y pasa las pruebas.
- Cada paso en su rama (`paso-2-fisica`), con commits pequeños.
- Al terminar: `git merge --no-ff`, etiqueta (`v0.0.2`, `v0.0.3`...) y borrar la rama. `v0.1.0` cuando se pueda terminar una etapa en el juego.

## 7. Versión 0.2: correr contra otros

8 equipos de 6 corredores; el jugador maneja uno. Etiquetas `v0.1.x` por paso y `v0.2.0` al cerrar.

- [x] **1. Afinar la base:** energía, transiciones, curvas y motivación.
- [x] **2. Base de datos (SQLite):** equipos, ciclistas, etapas y carreras; importar los JSON.
- [x] **3. Menú principal:** carrera por etapas, opciones (resolución, música) y salir. Carrera profesional, desactivada.
- [x] **4. Pelotón:** corredores en carretera y rebufo según la posición.
- [x] **5. Vista de carrera (2D):** pelotón, grupos, distancias y tu corredor.
- [ ] **6. IA de rivales:** ritmo, relevos, ataques, sprint y ahorro.
  - [x] 6a. Rebufo según la distancia, viento lateral, huecos al atacar y carriles.
  - [x] 6b. Decisiones de la IA, sprint final y dificultad (fácil, normal, difícil). Los rivales usan la misma física que el jugador: cambia su inteligencia, no sus fuerzas.
- [x] **7. Carrera por etapas:** selección, recuperación, clasificaciones y exportación.

### Colocación en el grupo (paso 4)

- El jugador elige cabeza, medio o cola, y si da relevos o va a rueda.
- Mientras cambia de sitio se ignoran su intensidad y desarrollo: el juego usa lo necesario, calcula vatios y gasta energía. Si no le alcanza, no llega.
- A rueda se sigue el ritmo automáticamente; si va demasiado exigido, se descuelga. Dando relevos manda su intensidad.

### Motivación

Multiplica la potencia entre 0,95 y 1,04 según la forma del ciclista y la diferencia entre la temperatura de la etapa y su temperatura ideal.

## 8. Para la 0.3 y después

- **Motivación dinámica:** durante la etapa, una parte calculada (la actual) más una parte aleatoria, para producir resultados inesperados.
- Editor completo de la base de datos, calendario, órdenes de equipo, mejores gráficos o 3D y carrera profesional.

### Interfaz (primeros pasos de la 0.3)

- Seleccionar cualquier corredor del equipo en el panel lateral y ver sus datos.
- Bajo su ficha: modo manual o automático y postura. Marcha e intensidad en un panel activo solo en manual, con dibujo de platos, cadena y piñones. Sin los metros de desarrollo.
- Resultados con todo el pelotón, clasificación por etapa y general.
- Diferencias visuales y de colocación según el tipo de carretera.

## 9. Visión (anotado para más adelante)

### Pantalla de carrera (0.3)
- Menos espacio arriba y letra más pequeña. Marcha, posición, intensidad, pulsaciones y cadencia pasan al lateral (abajo o bajo la ficha del ciclista).
- Un solo perfil (unos 2/3 del alto actual de los dos): la etapa entera y, superpuesto a la derecha, "lo que viene", con la siguiente pendiente y curva. En el final de etapa se mueve a la izquierda para no tapar los grupos.

### Vista 2D (sin prioridad para el 3D)
- Carreteras distintas según su tipo y curvas visibles.
- Laterales con edificios, árboles, campos, rocas en montaña y público (junto a edificios y en subidas, no en bajadas).
- Rosa de los vientos, que sustituye a los datos de viento y ayuda a ver cuánto sirve el rebufo.
- Elegir entre vista cenital, lateral y quizá isométrica. Pendiente: pixel-art o cartoon.
- Aspecto de los ciclistas: color de equipo, 3 tamaños según peso, 3 tonos de piel y de pelo, barba.

### Energía y avituallamiento
- Energía de etapa y energía de ataques; los ataques gastan también la de etapa.
- Avituallamiento de agua/sales y geles, que recupera cada una de forma distinta.
- El ciclista baja al coche (un coche tras cada grupo) y reparte a sus compañeros al remontar.

### Carrera profesional (manager)
- Estado de forma, calendario y cansancio acumulado en la temporada.
- Fichajes, salarios y contratos.
- Entrenamientos, algunos con dopaje: corredor "corrupto" y descalificable en los controles (ganador de etapa y quizá los 10 primeros de la general).

### Balance (cuando haya muchas partidas jugadas)
- Comparar las tres dificultades y ajustar la IA.
- Decidir la longitud de las etapas: las cortas van bien para partidas rápidas; para etapas largas habrá que revisar energía, fatiga y avituallamiento.

## 10. Versión 0.3: interfaz, editor y calendario

Etiquetas `v0.2.x` por paso y `v0.3.0` al cerrar.

- [x] **1. Pantalla despejada:** datos arriba reducidos, tus datos en el lateral y un solo perfil con "lo que viene" superpuesto.
- [x] **2. Panel del equipo:** órdenes a los seis (manual o automático, postura, marcha e intensidad) y dibujo de platos, cadena y piñones. Las teclas actúan sobre el seleccionado.
- [x] **3. Carretera:** tipos de vía, curvas visibles y rosa de los vientos.
- [x] **4. Editor:** equipos, ciclistas y etapas. La base de datos pasa a mandar sobre los ficheros de `data`.
- [x] **5. Carreras y calendario:** carreras de uno o varios días con fecha; crear y borrar. Rosa de los vientos con veleta e iconos; motivación sin porcentajes (F3 los muestra).

### Ideas de futuro (carrera profesional)

- Edad de los ciclistas y proyección (1-10) dinámica: mejora con buenos resultados; empeora con lesiones, dopaje o malos resultados UCI.
- Clasificación UCI de temporada, con puntos por etapas y generales.
- Carreras de un día, de varios días y las tres grandes.
- Clasificaciones de la montaña y por puntos en las etapas.
- Energía en dos barras bajo cada corredor: etapa (amarilla) y ataques (roja), en lugar del porcentaje.
- Movimientos del pelotón: que tiren unos pocos y el resto vaya a rueda; ahora se mueven como un rebaño.
- Cronos individuales y por equipos.

## 11. Versión 0.4

Etiquetas `v0.3.x` por paso y `v0.4.0` al cerrar.

- [x] **1. Base de datos ampliada:** 18 equipos ProTour y 22 Continental, plantillas sin límite, dos colores y diseño de maillot; corredores con nacionalidad, edad, potencial y aspecto. Datos generados (`Generador`).
- [x] **2. Niveles y convocatorias:** nivel 1 (18 ProTour + 2 invitados, 9 por equipo), nivel 2 (8 + 8, 7) y nivel 3 (12 continentales, 6). Convocatoria una vez por carrera. Calendario con filtro por tipo.
- [x] **3. Gran pelotón:** fluidez con 180 corredores (unido al paso 4).
- [x] **4. Pelotón realista:** tiran pocos, trenes de equipo, el resto a rueda.
- [x] **5. Dos barras de energía:** etapa (amarilla), que solo baja y con poca quita potencia; y ataques (roja), que se recupera rodando suave. Atacar gasta de las dos. La IA la tiene en cuenta.
- [x] **6. Avituallamiento:** agua y sales (barra de ataques), geles (barra de etapa), coche tras cada grupo y reparto al remontar. Dos modos: como ciclista (órdenes al equipo) o como equipo (control de todos). Indicadores de pulso y potencia.
- [x] **7. Interfaz de gestión en carrera:** seguir a cualquier corredor (teclas o clic), líderes rivales con estrella, barras Estamina y Energía, indicadores de pulso, vatios y cadencia, ficha enmarcada e iconos.
- [x] **8. Cronos** individuales y por equipos, con tres puntos de control. Cuatro etapas nuevas, más largas y con curvas también subiendo.
- [ ] **9. Puntos UCI y clasificaciones** (montaña, puntos) y ajuste final.

Los maillots y el aspecto se guardan, pero se dibujarán cuando lleguen los gráficos. A futuro: generar bases de fantasía desde el juego.

Idea de futuro (gráficos): la animación del ciclista cambia con el esfuerzo y las pulsaciones (enseña los dientes, se mueve más sobre la bici...).

Referencia para los gráficos futuros: estilo Super Tour 3, intentando mejorarlo.

Pendiente para más adelante: las barras de un rival solo se verán si un corredor tuyo lo está observando (ahora se ven siempre).

### Para revisar la IA y el balance (requiere análisis y pasos propios)
- Energía: en los puertos muchos llegan casi vacíos solo por seguir.
- En automático, quien no tenga ritmo (sobre todo un gregario) debe descolgarse antes de vaciarse.
- Carreteras con trazado curvo de verdad, no solo esquinas redondeadas.
