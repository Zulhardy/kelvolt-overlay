# Box designs by size, live graphs and pin layouts

Approved from mockups on 2026-12-21. Custom layouts only. Size class from the box width: S = under 6 columns, M = 6 to 11, L = 12.

| Box | S | M: default / ⇄ | L: default / ⇄ |
|---|---|---|---|
| Temperatures, current, power, voltage | as before | highest and lowest / graph (Hot Spot: gap over GPU Core) | graph / VU meter |
| GPU and memory clock | shift lights / VU | the same with highest | the same with graph |
| Pins | tall boxes / compact bars | tall boxes / two columns | tall boxes / with volts |

- Graphs: red and blue axes, grid, scale numbers, dashed highest (red) and lowest (blue) lines, label "name: value (min - max)", last 1 minute, live. Small boxes hide the grid and scale numbers.
- Highest and lowest count from start-up; double-click the box to reset (a single click still drags the window).
- One design choice per box, saved in the layout.
- While the overlay is hidden it records history but does not redraw.
- Fixed scales, widened if data goes outside: GPU temps 20-100 °C, Hot Spot 20-110, onboard/external 20-80, current 0-50 A, power 0-600 W, voltage 11.6-12.2 V (VU meter 11.4-12.6), clocks 0-3500 / 0-2000 MHz.
- Non-goals: alerts, saving history to disk.
