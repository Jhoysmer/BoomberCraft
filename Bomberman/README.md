# 💣 Bomberman POO — Minecraft Edition

![C#](https://img.shields.io/badge/Lenguaje-C%23-239120?style=flat-square&logo=csharp)
![.NET 9](https://img.shields.io/badge/Plataforma-.NET%209-512BD4?style=flat-square&logo=dotnet)
![MonoGame](https://img.shields.io/badge/Engine-MonoGame%203.8-E73C00?style=flat-square)
![Arquitectura](https://img.shields.io/badge/Paradigma-POO-blue?style=flat-square)

Una reimplementación del clásico juego **Bomberman**, de **Programación Orientada a Objetos (POO)**, ambientado con personajes y texturas inspiradas en el universo de **Minecraft**.

---

## 📌 ¿De qué trata?

Controlás a **Steve** en una arena cerrada de combate contra 3 enemigos controlados por una IA basica (**Creeper**, **Zombi** y **Esqueleto**). El objetivo es sobrevivir, destruir bloques rompibles, recolectar mejoras y eliminar a los rivales mediante bombas estratégicas antes de que te atrapen.

---

## 🎮 Controles

| Acción | Teclas |
| :--- | :--- |
| **Moverse** | <kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> / <kbd>↑</kbd> <kbd>←</kbd> <kbd>↓</kbd> <kbd>→</kbd> |
| **Colocar Bomba** | <kbd>Espacio</kbd> / <kbd>Q</kbd> |
| **Pausa / Salir** | <kbd>Esc</kbd> |

> 💡 **Corner Sliding**: El jugador cuenta con asistencia de esquinas clásica: si doblás cerca de un vértice, el personaje se alinea automáticamente para no trabarse en los pasillos.

---

## 👥 Personajes y Personalidades

Cada participante hereda de la clase base `Participante` y cuenta con sprites transparentes animados en 4 direcciones:

| Personaje | Rol | Comportamiento |
| :--- | :--- | :--- |
| **Steve** *(Jugador)* | Protagonista | Control directo del usuario con animaciones de caminata. |
| **Creeper** *(IA1)* | Cazador | Agresivo: busca acorralar al rival y provocar encierros mortales. |
| **Zombi** *(IA2)* | Trampero | Coloca bombas en intersecciones clave y pasajes estrechos. |
| **Esqueleto** *(IA3)* | Estratega | Prioriza recolectar power-ups y calcular rutas de escape seguras. |

---

## ⚡ Power-Ups

Al destruir bloques rompibles con fuego, pueden aparecer potenciadores:

* **`[B]` Bomba Extra**: Permite colocar una bomba simultánea adicional.
* **`[F]` Fuego**: Aumenta el rango de alcance de la explosión en cruz.
* **`[V]` Velocidad**: Incrementa la rapidez de movimiento del personaje.
* **`[+]` Corazón**: Otorga un punto de vida extra.

*(¡Cuidado! Las explosiones también pueden quemar y destruir los power-ups expuestos).*

---

## 🗺️ Arenas y Mapas

El juego incluye **6 mapas clásicos** de **12×12 celdas**:
* Se elige una plantilla **al azar** en cada partida nueva (`M1` a `M6`), visible en el panel lateral.
* El mapa se clona en memoria limpia en cada reinicio para conservar la integridad de los bloques.
* Los 4 participantes inician en esquinas seguras protegidas contra detonaciones tempranas.

---

## 🧠 Arquitectura y Rendimiento (POO)

El proyecto está diseñado priorizando las buenas prácticas de la Programación Orientada a Objetos y la eficiencia en tiempo de ejecución:

```
Bomberman-POO/
├── Program.cs          # Punto de entrada de la aplicación
├── Game1.cs            # Ciclo de vida (Initialize, LoadContent, Update, Draw)
├── Content/            # Texturas, spritesheets y assets del juego
│   ├── steve_sheet.png
│   ├── creeper_sheet.png
│   ├── zombie_sheet.png
│   └── skeleton_sheet.png
└── README.md           # Documentación del proyecto
```

* **Herencia y Polimorfismo**: `Participante` centraliza vida, colisiones, temporizadores y renderizado; `Jugador` y `EnemigoIA` extienden su comportamiento con entradas y lógica de decisión respectivamente.
* **Búsqueda de Caminos (Pathfinding)**: Algoritmos **BFS** (para escape rápido y power-ups) y **Dijkstra** (para navegación a través de bloques).
* **Zero GC (Memoria Eficiente)**: Uso de buffers estáticos reutilizables (`PathBuffer`, `MapaPeligro`) para evitar recolección de basura durante el bucle de juego a 60 FPS.
* **Fuente Pixel Embebida**: Sistema de texto pixelado ligero que no depende de fuentes externas compiladas.

---

## 🛠️ Tecnologías y Dependencias (`Bomberman-POO.csproj`)

| Componente | Detalle técnico |
| :--- | :--- |
| **Framework Base** | `.NET 9.0 (net9.0-windows)` |
| **Motor de Renderizado** | `MonoGame.Framework.WindowsDX 3.8.*` (DirectX / Direct3D 11) |
| **Herramienta de Contenido** | `MonoGame.Content.Builder.Task` |
| **Despliegue de Assets** | `CopyToOutputDirectory: PreserveNewest` para spritesheets PNG |

---

## 🚀 Cómo Ejecutar

1. Abrir la solución `Bomberman-POO.sln` en **Visual Studio 2022**.
2. Verificar que la configuración esté en `Debug` o `Release` (`Any CPU` / `x64`).
3. Presionar <kbd>F5</kbd> o <kbd>Ctrl</kbd> + <kbd>F5</kbd> para compilar y jugar.
