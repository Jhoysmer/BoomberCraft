# Estudio Examen - Juego POO (BomberCraft)

Este documento contiene la guía completa, estructurada y pedagógica para comprender la arquitectura, el funcionamiento de las clases, la carga de texturas, la conversión de estructuras de datos y ejercicios prácticos de Programación Orientada a Objetos (POO) sobre el proyecto desarrollado en MonoGame / C#.

---

## 1. Arquitectura General y Flujo del Juego

El juego está desarrollado sobre el framework **MonoGame** aplicando patrones de Programación Orientada a Objetos (POO).

### 1.1 Ciclo de Vida del Motor (MonoGame)
Toda aplicación MonoGame se basa en cuatro métodos esenciales contenidos en la clase principal `Game1`:
1. **`Initialize()`**: Configura variables iniciales, crea la lista de mapas y los botones del menú.
2. **`LoadContent()`**: Carga en memoria gráfica (VRAM) las texturas 2D (`Texture2D`), spritesheets y fondos de pantalla.
3. **`Update(GameTime gameTime)`**: Núcleo de lógica que corre a 60 cuadros por segundo. Gestiona la lectura del teclado/arcade, el avance de temporizadores, el movimiento de entidades, las IAs enemigas y las colisiones.
4. **`Draw(GameTime gameTime)`**: Renderizado visual. Dibuja primero el suelo, luego los muros, las bombas, las explosiones, los ítems y finalmente los personajes y la interfaz de usuario (HUD).

### 1.2 Máquina de Estados (`EstadoJuego`)
El juego utiliza una enumeración (`enum`) para controlar qué pantalla se ejecuta:
* `Menu`: Muestra el menú principal con fondo temático, título **BomberCraft**, subtítulo **Ultimo Trabajo POO** y botones interactivos.
* `Controles`: Pantalla informativa centralizada dentro del marco de la ilustración temática que explica los mandos de teclado y panel arcade.
* `Jugando`: Bucle principal de la partida activa.
* `Pausa`: Se activa en plena partida pulsando la tecla **`O`** (botón superior arcade) o **`P`**, congelando la partida y mostrando las opciones de Reanudar, Nuevo juego, Menú principal o Salir.
* `Fin`: Se activa cuando el jugador muere o cuando elimina a todos los rivales, mostrando estadísticas y opciones de revancha.

### 1.3 Sistema de Grilla y Coordenadas
* **Tamaño de Celda (`TamanoCelda = 64` px):** Cada casilla del tablero mide 64x64 píxeles.
* **Matriz Lógica (`int[,] _mapa` de 12 filas x 22 columnas):**
  * `0`: Suelo libre (transitable).
  * `1`: Muro irrompible (bloque sólido permanente).
  * `2`: Bloque rompible (se destruye con fuego y puede soltar Power-Ups).
* **Conversión de Coordenadas:**
  * **Posición en Mundo (`Vector2 Posicion`):** Coordenadas continuas en píxeles con punto flotante (ej: `X = 128.5f, Y = 64.0f`).
  * **Posición en Celda (`Point Celda`):** Coordenada discreta de matriz calculada con el centro del participante:
    $$\text{Celda.X} = \lfloor(\text{Posicion.X} + 32) / 64\rfloor, \quad \text{Celda.Y} = \lfloor(\text{Posicion.Y} + 32) / 64\rfloor$$

---

## 2. Carga y Gestión de Texturas del Mapa (¿Dónde y Cómo Sucede?)

### 2.1 Declaración de Campos en `Game1.cs`
En la cabecera de la clase `Game1`, se declaran las referencias para almacenar las imágenes en memoria de video:
```csharp
private Texture2D _TexturaPared;         // Bloque de piedra irrompible
private Texture2D _TexturaBloque;        // Bloque de ladrillo rompible
private Texture2D _TexturaSuelo;         // Césped / suelo transitable
private Texture2D _TexturaSueloQuemado;  // Suelo tras el paso de una explosión
private Texture2D _TexturaBomba;         // Sprite de la bomba
public static Texture2D PixelBlanco;     // Textura 1x1 para colores planos y respaldo
```

### 2.2 Método `LoadContent()`: Los Dos Modos de Carga
La carga física de los archivos hacia la tarjeta gráfica ocurre en el método protegido `LoadContent()` de `Game1.cs`:

#### Método A: A través del MonoGame Content Pipeline (`Content.Load<Texture2D>`)
```csharp
try { _TexturaBloque = Content.Load<Texture2D>("pared-rompible-pixel-art"); } catch { _TexturaBloque = null; }
try { _TexturaPared = Content.Load<Texture2D>("pared-irrompible-pixel-art"); } catch { _TexturaPared = null; }
try { _TexturaSuelo = Content.Load<Texture2D>("suelo-pixel-art"); } catch { _TexturaSuelo = null; }
try { _TexturaSueloQuemado = Content.Load<Texture2D>("suelo-quemado-pixel-art"); } catch { _TexturaSueloQuemado = null; }
```
* **Cómo sucede:** MonoGame precompila las imágenes a archivos binarios optimizados `.xnb`. Cuando se ejecuta `Content.Load<Texture2D>("nombre")`, el motor busca el `.xnb` en la carpeta `Content/` y lo transfiere directamente a la GPU.
* **Protección `try / catch`:** Si la textura no existe o falla, se asigna `null` para evitar que el juego se cierre abruptamente.

#### Método B: Carga Directa desde Archivos PNG / JPG (`Texture2D.FromStream`)
Para los spritesheets de los personajes y los fondos de pantalla (`fondo_menu.jpg`, `fondo_controles.jpg`), se utiliza el método auxiliar `CargarTexturaPng`:
```csharp
using var stream = File.OpenRead(rutaDelArchivo);
return Texture2D.FromStream(GraphicsDevice, stream);
```
* **Cómo sucede:** Lee el flujo de bytes directamente del disco (.png o .jpg) y el componente WIC/DirectX de Windows lo decodifica y lo sube como textura lista para dibujar.

### 2.3 Sistema de Respaldo Seguro (Fallback): `DibujarTexturaOUsuario`
Al renderizar el mapa en `DibujarPartida()`, el juego no dibuja a ciegas; utiliza un método seguro:
```csharp
private void DibujarTexturaOUsuario(Texture2D textura, Rectangle destino, Color colorFallback)
{
    if (textura != null)
        _spriteBatch.Draw(textura, destino, Color.White);
    else
        DibujarRect(destino, colorFallback);
}
```
* Si la textura existe, se muestra la imagen en píxeles reales.
* Si por algún motivo la textura es `null`, dibuja un bloque del color representativo (verde para pasto, gris para piedra, marrón para ladrillo), garantizando que el juego **nunca crashee ni se vea invisible**.

---

## 3. Estudio Profundo de la Clase Padre: `Participante`

La clase `Participante` es la **clase base** (padre) abstracta conceptual de todas las entidades móviles del juego. Tanto el `Jugador` (humano) como `EnemigoIA` (zombies, creepers, esqueletos) heredan de ella.

### 3.1 Pilares de POO aplicados en `Participante`
* **Herencia:** Define atributos y comportamientos comunes para que `Jugador` y `EnemigoIA` no dupliquen código.
* **Encapsulamiento:** Protege variables críticas como la vida (`Vida`), la velocidad (`_speed`) y el temporizador de invulnerabilidad (`_tiempoInvulnerable`) usando modificadores `protected` y `private`.
* **Polimorfismo:** Métodos declarados como `virtual` (`Update`, `Draw`, `RecibirDanio`) permiten que los hijos adapten o extiendan el comportamiento sin alterar el contrato común.

### 3.2 Atributos Principales de `Participante`
* `Vida`: Cantidad de corazones o golpes que resiste antes de morir (`EstaVivo = false`).
* `_speed`: Rapidez de desplazamiento en píxeles por segundo.
* `MaxBombas`: Límite de bombas simultáneas que puede colocar.
* `RangoExplosion`: Alcance en casillas que tendrán sus bombas.
* `_tiempoInvulnerable`: Tiempo durante el cual la entidad parpadea y no puede recibir daño consecutivo (evita muertes instantáneas por múltiples llamas).
* `DireccionActual` y `CuadroAnimacion`: Controlan qué fotograma del spritesheet se dibuja según hacia dónde mira la entidad (Abajo, Arriba, Derecha, Izquierda).

### 3.3 Mecánica de Colisión (`EsColision`)
El método `EsColision` evalúa dos cosas antes de permitir un paso:
1. **Colisión contra el Mapa:** Convierte la caja de colisión (`Rectangle`) del participante en índices de filas y columnas. Si cualquier celda ocupada contiene un `1` (muro fijo) o un `2` (bloque rompible), devuelve `true`.
2. **Colisión contra Bombas:** Si una bomba ya no es traspasable para esa entidad, se comporta como un bloque sólido. Si la entidad está adentro de la bomba recién puesta, se le permite salir pero no volver a entrar (verificando la reducción del área de intersección `Rectangle.Intersect`).

---

## 4. Estudio Profundo del Sistema de Bombas y Explosiones

El sistema de explosiones está gobernado por la clase `Bomba`, la clase `Explosion` y el procesador de daño en `Game1`.

### 4.1 Ciclo de Vida de una Bomba
1. **Creación:** Al pulsar la tecla de bomba, se instancia una `new Bomba` en la celda donde está parado el participante, guardando su referencia como `Propietario` y su `Rango`.
2. **Mecánica de Escape:** La propiedad `PuedeTraspasarPropietario = true` permite que quien la colocó pueda caminar y salir de su propia casilla. En el momento exacto en que el jugador sale del área de la bomba, `PuedeTraspasarPropietario` cambia a `false` de forma irreversible.
3. **Mecha (`TiempoMecha = 1.2s`):** Cada frame se descuenta el tiempo transcurrido (`delta`). Al llegar a 0, la bomba pasa a estado `Explotada = true`.

### 4.2 Algoritmo de Propagación de Llamas (4 Direcciones)
Cuando la bomba detona, llama a `ObtenerCeldasAfectadas`:
* Comienza en la celda de origen $(X, Y)$.
* Dispara rayos en las 4 direcciones ortogonales: Arriba $(0, -1)$, Abajo $(0, 1)$, Izquierda $(-1, 0)$ y Derecha $(1, 0)$ hasta cubrir la distancia del `Rango`.
* **Reglas de Interrupción:**
  * Si encuentra un muro irrompible (`1`): El rayo se corta de inmediato; la pared detiene la explosión.
  * Si encuentra un bloque rompible (`2`): La explosión alcanza ese bloque, lo destruye (convirtiéndolo en `0`), tiene un 35% de probabilidad de generar un `PowerUp`, y **detiene el rayo en esa dirección**.
  * Si encuentra otra bomba activa: Provoca una **reacción en cadena**, forzando la detonación inmediata de la segunda bomba.

### 4.3 Matriz de Peligro Global (`MapaPeligro`)
Para que las IAs enemigas sean inteligentes y no se suiciden, antes de que las bombas estallen se proyecta una matriz estática en memoria `MapaPeligro[12, 22]`. Si una celda tiene `1`, los enemigos saben que esa casilla va a explotar y calculan rutas de escape.

---

## 5. Cómo Pasar de un Sistema de `List<int[,] switch/collection>` a un Array (`int[][,]`)

Actualmente, las plantillas de los mapas están almacenadas en una lista genérica:
```csharp
private List<int[,]> _plantillasMapas;
```
En C#, una `List<T>` es una colección dinámica. Un **Array** (`T[]`) es una estructura de datos de tamaño fijo, con mejor rendimiento de lectura y menor sobrecarga en memoria.

### 5.1 Definición Conceptual con Identificación por Nombre (Enum o Índices)
```csharp
public enum IndiceMapa
{
    Mapa1 = 0,
    Mapa2 = 1,
    Mapa3 = 2,
    Mapa4 = 3,
    Mapa5 = 4,
    Mapa6 = 5
}
```

### 5.2 Implementación con Arrays
```csharp
private int[][,] CrearMapas()
{
    int[][,] mapas = new int[6][,];

    // TRAMO 1: Mapa1 = 0 (Mapa Clásico Base)
    mapas[(int)IndiceMapa.Mapa1] = new int[,] { ... };

    // TRAMO 2: Mapa2 = 1 (Pasillos Centrales)
    mapas[(int)IndiceMapa.Mapa2] = new int[,] { ... };

    // ... Tramos 3 al 6
    return mapas;
}
```

---

## 6. Resumen de las Nuevas Modificaciones Implementadas en el Juego

1. **Escala Global 800x600 sin Alterar Mapas ni Texturas:**
   * La ventana del juego se adaptó a `800x600` (`ResolucionAncho = 800`, `ResolucionAlto = 600`).
   * La jugabilidad completa ($1584 \times 800$ nativos con sus 22 columnas, 12 filas y celdas de 64px) se renderiza en un `RenderTarget2D` virtual y se proyecta a 800x600 con filtrado lineal (`SamplerState.LinearClamp`).
2. **Nuevos Fondos Ilustrados de Minecraft:**
   * **Pantalla de Controles:** Incorpora el fondo temático con marco de piedra. Todos los textos informativos se calcularon para centrarse horizontalmente dentro del marco con una placa translúcida de lectura.
   * **Menú Principal:** Incorpora el fondo de la segunda ilustración con el personaje de Bomberman en el mundo de bloques.
3. **Diseño y Títulos del Menú Principal:**
   * Nombre principal cambiado a **`BOMBERCRAFT`** en dorado con sombra proyectada.
   * Sector verde cambiado a **`Ultimo Trabajo POO`**.
   * Se aplicó un margen generoso de más de 100 píxeles entre los títulos y los botones.
4. **Nuevos Botones y Sistema de Pausa (Tecla 'O' / 'P'):**
   * En el menú de pausa (`_botonesPausa`), el botón "Jugar de nuevo" fue cambiado por **`"Nuevo juego? Nuevo mapa"`**.
   * Se añadió el botón **`"Menu"`** que permite regresar al menú principal en cualquier momento.
   * El botón superior del arcade (**`O`**) congela y descongela la partida, desplegando el cuadro idéntico al final con las opciones interactivas.

---

## 7. Banco de 10 Ejercicios Prácticos Escalonados (Del más básico al más avanzado)

1. **Ejercicio 1 (Nivel Muy Fácil):** Modificar el constructor de `Jugador` para iniciar con 3 vidas y velocidad `145f`.
2. **Ejercicio 2 (Nivel Fácil):** Modificar en `Bomba` la constante `TiempoMecha` de 1.2f a 2.0f segundos.
3. **Ejercicio 3 (Nivel Fácil):** Aumentar la probabilidad de aparición de Power-Ups en `ProcesarExplosiones()` de 35% a 65%.
4. **Ejercicio 4 (Nivel Medio-Fácil):** Añadir `SuperFuego` al enum `TipoPowerUp` para otorgar +3 casillas de rango de fuego.
5. **Ejercicio 5 (Nivel Medio):** Programar el botón `Y` en `EjecutarAccionBotonY(...)` para detonar todas las bombas activas del jugador.
6. **Ejercicio 6 (Nivel Medio):** Añadir una cuenta regresiva de 90 segundos que declare derrota al llegar a cero.
7. **Ejercicio 7 (Nivel Medio-Avanzado):** Diferenciar atributos de `EnemigoIA` según la personalidad (Cazador veloz, Trampero con 2 bombas, Estratega con más fuego).
8. **Ejercicio 8 (Nivel Avanzado):** Reemplazar `List<int[,] switch/collection>` por `int[][,]` utilizando la enumeración `IndiceMapa`.
9. **Ejercicio 9 (Nivel Avanzado):** Programar la mecánica de patear bombas al caminar hacia ellas cuando ya son sólidas.
10. **Ejercicio 10 (Nivel Experto):** Implementar el modo 2 Jugadores humanos en pantalla compartida (P1 Arcade, P2 Teclado).

---

## 8. Modo 2 Jugadores (Player 1 + Player 2 vs 2 IAs) y Pantalla de Selección

### 8.1 Arquitectura del Modo 2 Jugadores
Se agregó el estado `EstadoJuego.SeleccionPersonajes` y un botón `"2 JUGADORES"` en el menú principal. La partida active a 4 participantes simultáneos:
1. **Player 1 (`_jugadorPrincipal`):** Ubicado en la esquina superior izquierda $(1, 1)$.
2. **Player 2 (`_jugadorSecundario`):** Ubicado en la esquina **diametralmente opuesta** $(ColumnasMapa - 2, FilasMapa - 2)$.
3. **IA 1 (`EnemigoIA`):** Ubicado en la esquina superior derecha $(ColumnasMapa - 2, 1)$.
4. **IA 2 (`EnemigoIA`):** Ubicado en la esquina inferior izquierda $(1, FilasMapa - 2)$.

### 8.2 Regla de Selección Única (Sin Repetición)
En la pantalla de selección se presentan las 4 opciones: **Steve**, **Creeper**, **Zombi** y **Esqueleto**.
* **Fase 1 (P1):** El Jugador 1 navega **exclusivamente con Flechas** y confirma con $[J]$, $[H]$, $[F]$, $[G]$, $[Espacio]$, $[Enter]$ o clic de ratón.
* **Fase 2 (P2):** El Jugador 2 navega con $A/D$ o Flechas. El cursor salta automáticamente la opción elegida por P1 y el sistema prohíbe seleccionarla. Confirma con $[Q]$, $[Espacio]$, $[J]$, $[H]$, $[Enter]$ o clic.
* **Fase 3 (Asignación Automática a las IAs):** Los 2 personajes restantes que no fueron elegidos se asignan automáticamente a las dos IAs rivales. Ningún personaje se repite en la partida.

### 8.3 Esquema de Controles de Movimiento, Bombas y Pausa

| Jugador | Modo | Movimiento | Colocar Bombas | Pausa / Menú |
| :--- | :---: | :---: | :---: | :---: |
| **Player 1** | **PC (Teclado)** | **Solo Flechas** (sin teclas de letras) | **`J`** y **`H`** | **`E`** |
| **Player 1** | **Arcade** | Palanca Flechas | **`F`** y **`G`** | Botón Azul **`O`** |
| **Player 2** | **PC (Teclado)** | Teclas **`W`**, **`A`**, **`S`**, **`D`** | **`Q`** y **`ESPACIO`** | **`ENTER`** |
| **Player 2** | **Arcade** | Palanca **`W`**, **`A`**, **`S`**, **`D`** | **`J`** y **`H`** | Botón Azul **`ENTER`** |

---

## 9. Sistema de Power-Ups con Activación por Teclas y Texturas Exclusivas

### 9.1 Las 5 Mejoras del Juego y sus Efectos
1. **Escudo:** Concede invulnerabilidad total contra fuego y explosiones durante 8 segundos. Muestra un aura protectora cian pulsante alrededor del personaje.
2. **Velocidad:** Otorga un multiplicador $\times 2$ a la velocidad del personaje (`VelocidadActual = _speed * 2f = 250f`) durante 10 segundos con destellos dorados bajo los pies.
3. **Colocación Rápida:** Reduce la mecha de las bombas a $0.65$ segundos (casi el doble de rápido) y permite colocar $+2$ bombas simultáneas durante 12 segundos.
4. **Bomba Potenciada:** Al activarse, las bombas colocadas por el jugador utilizan la textura base de la bomba con un **tinte morado brillante** (`Color(190, 50, 255)`) e infligen **2 puntos de daño** al explotar (letal).
5. **Vida Extra (Activación Automática):** No requiere pulsar ninguna tecla; se consume instantáneamente al agarrarla sumando $+1$ corazón de vida (`Vida++`).

### 9.2 Mapeo de Activación por Teclas (PC y Arcade)

> [!IMPORTANT]
> En teclado (PC), los controles de activación de Power-Ups están invertidos ergonómicamente entre Player 1 (lado derecho, fila `U-I-O-P`) y Player 2 (lado izquierdo, fila de números `1-2-3-4`).

| Power-Up | Efecto en Juego | PC (Teclado) P1 | PC (Teclado) P2 | Arcade P1 | Arcade P2 |
| :--- | :--- | :---: | :---: | :---: | :---: |
| **Escudo** | Invulnerabilidad temporal (8s) | **`U`** | **`1`** | **`Y`** | **`B`** |
| **Velocidad** | Velocidad $\times 2$ (10s) | **`I`** | **`2`** | **`X`** | **`N`** |
| **Colocación Rápida** | Mecha rápida + 2 bombas (12s) | **`O`** | **`3`** | **`C`** | **`M`** |
| **Bomba Potenciada** | Bomba morada (2 de daño) | **`P`** | **`4`** | **`V`** | **`Espacio`** |
| **Vida Extra** | $+1$ Corazón | *Automático* | *Automático* | *Automático* | *Automático* |

### 9.3 Generación Procedural de Texturas Pixel-Art
Para garantizar independencia de archivos externos y rendimiento óptimo a 60 FPS, en `LoadContent()` se generan proceduralmente 5 texturas `Texture2D` de $32 \times 32$ píxeles:
* `_texturaPowerUpEscudo`: Escudo heráldico con borde cian brillante y cruz plateada.
* `_texturaPowerUpVelocidad`: Medallón azul con rayo zig-zag dorado y núcleo blanco.
* `_texturaPowerUpColocacionRapida`: Cronómetro verde esmeralda con pulsador superior, agujas horarias y líneas cinéticas.
* `_texturaPowerUpBombaPotenciada`: Esfera de bomba morada con mecha dorada y destellos violetas.
* `_texturaPowerUpVidaExtra`: Corazón rojo pixel art clásico con brillo blanco en el lóbulo superior izquierdo.

