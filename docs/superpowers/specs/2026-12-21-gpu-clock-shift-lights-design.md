# GPU clock and memory clock boxes (shift-light dials)

## Intent
Let users add the GPU core clock and memory clock to a Custom layout, drawn like a race-dash rev counter.

## Goals
- Two new tick boxes in Edit layout: "GPU Core clock" and "GPU Memory clock", in the NVIDIA driver group, with the usual S / M / L widths, drag to reorder and per-box opacity.
- Each box: a title, a 240 degree arc of 24 segments that light up with the clock, a large number and "MHz".
- Readings come from the NVIDIA driver, so no external tool has to run.

## Non-goals
- No clock boxes in the Basic, Power or All layouts. Not in the default Custom layout.
- No overclocking, limits, alerts or peak hold.

## Approaches
1. **NVIDIA driver (picked, approved with mockup B).** Nothing else has to run; core and memory temps already come from the driver.
2. GPU-Z / HWiNFO / AIDA64 shared memory, as hot spot does. Rejected: needs a tool running for a value the driver already gives.

## Decisions
- Added 2026-12-21: each clock box can instead be a horizontal VU meter (22 bars, same colour rules), switched by a ⇄ button in edit mode and saved per layout. Shift lights stay the default.
- Look: mockup style B (shift lights), approved 2026-12-21.
- Memory clock is shown in GPU-Z's convention (about 1750 MHz at full speed on an RTX 5090). The plan must confirm the divisor against the chosen driver call.
- Scales: core 0 to 3500 MHz, memory 0 to 2000 MHz. Segments turn yellow above 72% of the scale and red above 3100 (core) or 1800 (memory). These are looks, not safety limits.
- Lit colour: teal for core, purple for memory, matching the temperature boxes.
- When the reading is unavailable: number shows "—" and no segments are lit.

## Left to the builder
Driver call (NVML or NVAPI), how the arc is drawn in WPF, tests, and sizing inside the row height.
