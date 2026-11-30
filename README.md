<div align="center">

# 🃏 Póker de 5 Cartas

**Descarta, apuesta, farolea y vence a una IA que también sabe engañar**

![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204.7.2-512BD4?logo=dotnet&logoColor=white)
![WinForms](https://img.shields.io/badge/UI-Windows%20Forms-0078D6?logo=windows&logoColor=white)
![IA](https://img.shields.io/badge/IA-Probabilidades%20y%20faroles-22C55E)
![Licencia](https://img.shields.io/badge/Licencia-MIT-yellow)

Universidad Autónoma de Aguascalientes · Ingeniería en Computación Inteligente

</div>

---

## 📖 Descripción

Juego de **póker de descarte (5 cartas)** contra la computadora: un solo botón para avanzar, apuestas con deslizador, cartas animadas, rachas de victorias y un modo de pruebas oculto para demostrar las decisiones de la IA.

## 🎮 Cómo se juega

```mermaid
flowchart LR
    A[Ante de 50] --> B[5 cartas para cada uno]
    B --> C[Eliges qué cambiar]
    C --> D[La IA descarta]
    D --> E{Tu turno}
    E -->|Pasar, apostar o subir| F{La IA responde}
    E -->|Retirarte| G[La IA gana el pozo]
    F -->|Sube| E
    F -->|Iguala o pasa| H[Comparación de manos]
    F -->|Se retira| I[Ganas el pozo]
```

1. Cada jugador inicia con **$1000** y paga un ante de **$50** por mano.
2. Pulsa **Repartir**.
3. Marca las cartas que quieras cambiar y confirma con el mismo botón.
4. Elige tu apuesta con el **deslizador** (pasos de $25; el extremo derecho apuesta todo lo que se puede). En $0 pasas.
5. Si la IA sube, puedes **igualar**, **volver a subir** o **retirarte**. La IA sube como máximo dos veces por mano.
6. Se resalta la jugada ganadora; en empate se reparte el pozo.
7. La partida termina cuando alguien no puede pagar el ante. Pulsa **Nueva partida** para empezar otra.

### ⌨️ Controles

| Tecla | Acción |
|---|---|
| `1` – `5` o clic | Marcar o desmarcar una carta |
| `Espacio` / `Enter` | Botón principal |
| `←` `→` | Mover la apuesta |
| `Esc` | Retirarse |
| `F12` | Mostrar u ocultar el modo de pruebas |

## 🏆 Jerarquía de manos (de mayor a menor)

| # | Jugada | Ejemplo |
|:-:|---|---|
| 1 | Escalera de Color | 9♥ 10♥ J♥ Q♥ K♥ |
| 2 | Póker | 9 9 9 9 A |
| 3 | Full House | 6 6 6 Q Q |
| 4 | Color | cinco del mismo palo |
| 5 | Escalera | A 2 3 4 5 (la más baja) |
| 6 | Tercia | 7 7 7 K 2 |
| 7 | Doble Par | J J 4 4 2 |
| 8 | Par | 8 8 A 10 3 |
| 9 | Carta Alta | A 9 7 5 2 |

## 🧠 La inteligencia artificial

### Descarte
La IA solo mira **sus propias cartas** y aplica reglas por prioridad:

| Si tiene… | Cambia | Outs | Probabilidad |
|---|:-:|:-:|:-:|
| Escalera o mejor | 0 | — | — |
| Tercia | 2 | 7/47 | 14.89 % |
| Doble par | 1 | 4/47 | 8.51 % |
| 4 del mismo palo (sin par alto) | 1 | 9/47 | 19.15 % |
| Escalera abierta | 1 | 8/47 | 17.02 % |
| Un par | 3 | 2/47 | 4.26 % |
| Escalera interna | 1 | 4/47 | 8.51 % |
| Solo cartas altas | 3 o 4 | 6 o 3 /47 | 12.77 % o 6.38 % |

### Apuestas

La IA decide con probabilidades que dependen de su mano y de cuánto apuestes, así que la misma jugada no siempre provoca la misma respuesta:

| Mano de la IA | Sin apuesta: sube | Hasta $100: sube / se retira | $101 a $300: sube / se retira | Más de $300: sube / se retira |
|---|:-:|:-:|:-:|:-:|
| Carta alta | 18 % (farol) | 10 % / 25 % | 7 % / 78 % | 7 % / 90 % |
| Par de 2 a 10 | 12 % | 4 % / 10 % | 4 % / 65 % | 4 % / 85 % |
| Par de J a A | 35 % | 20 % / 0 % | 10 % / 20 % | 10 % / 40 % |
| Doble par | 40 % | 20 % / 0 % | 20 % / 0 % | 20 % / 15 % |
| Tercia o mejor | 80 % | 80 % / 0 % | 80 % / 0 % | 80 % / 0 % |

El resto de las veces iguala o pasa. Sus subidas van de **$50 a $200** y el tamaño no depende de la mano, para que un farol no se note. En la mesa solo dice frases cortas que no revelan sus cartas.

## 🧪 Modo de pruebas

Presiona **F12** para mostrarlo:

- **Cargar Escenario:** 6 manos preparadas (proyectos de color y escalera, doble par y desempates). En ellas la IA apuesta sin azar, para que la demostración siempre se repita igual.
- **Ejecutar Pruebas (IA):** valida la baraja, la jerarquía, los desempates, las reglas de la IA y simula 200 manos contra descarte aleatorio.
- Al terminar cada mano se muestra el análisis técnico de la IA (outs, probabilidades y si fue farol).

## 🚀 Cómo ejecutarlo

**Requisitos:** Windows, Visual Studio (*Desarrollo de escritorio .NET*) y .NET Framework 4.7.2.

```bash
git clone https://github.com/Victor-Nemer/poker.git
```

Abre `Poker.sln` y presiona **F5**.

## 📁 Estructura

```text
Poker/
├── Form1.cs           # Interfaz, controles y animaciones
├── Mesa.cs            # Fichas, pozo y turnos de apuesta
├── Carta.cs           # Valor y palo
├── Baraja.cs          # Mazo y barajado
├── EvaluadorManos.cs  # Reconoce y compara jugadas
├── MotorIA.cs         # Descarte y apuestas de la IA
├── PruebasPoker.cs    # Escenarios y pruebas
└── Cartas/            # Imágenes de cartas y fichas
```

## 👥 Equipo

[Victor Nemer](https://github.com/Victor-Nemer) · Aaslan Dev · Juan Pablo Castañeda Lujano · HabidRC · Kediaz-nayo · Yael Saul Martell Romero

## 📄 Licencia

MIT. Consulta [`LICENSE`](LICENSE).
