# Readings and supported cards

What KelVolt can show, where each reading comes from, and which devices work.

- [All readings](#all-readings)
- [Which WireViews and cards work](#which-wireviews-and-cards-work)
- [Without a WireView](#without-a-wireview)
- [Graphics card readings](#graphics-card-readings)
- [CPU Temp](#cpu-temp)
- [GPU Hotspot Temp](#gpu-hotspot-temp)

## All readings

| Category | Readings | Comes from |
|---|---|---|
| Connector readings | 12VHPWR Pins, Pin Imbalance, Max Pin Current, Total Current, Total Power, Average Voltage | a WireView, or a graphics card with pin sensors |
| WireView readings | WireView checks (its five fault checks in one), Onboard In Temp, Onboard Out Temp, Probe 1 Temp, Probe 2 Temp, WireView Fan | only a WireView |
| GPU | GPU Clock, GPU Memory Clock, GPU Temp, GPU Memory Temp, GPU Hotspot Temp, GPU Load, GPU Memory Used, GPU Power, GPU Fan | the card's driver or Windows; [GPU Hotspot Temp](#gpu-hotspot-temp) may need another tool |
| CPU and RAM | CPU Temp, CPU Clock, CPU Load, RAM Usage, RAM Clock | Windows; [CPU Temp](#cpu-temp) needs a monitoring tool |
| Game performance | FPS, Frame Time, 1% Low FPS, 0.1% Low FPS | Windows, after a one-time permission |

With a WireView in use, the list of readings has all of the first two rows together as **WireView readings**. With the card as the source, the first row is listed under the card's name. The **Connector** drop-down at the top of that list picks between them when you have both.

- **Pin colours:** blue normally, yellow above 9.5 A, red above 10 A.
- **WireView Fan** is the fan of a WireView Pro II or Noctua Edition. The Noctua Edition measures its fan, so its speed is shown in RPM; **Fan speed in** in the reading's settings switches to percent. The Pro II sends no RPM, so it shows how hard the fan is being run, 0 to 100 %. The ring, graph and limits follow the unit shown; switching carries your limits over, with 100 % as 2,000 RPM. 0 is normal when it is cool. On a WireView II it shows "—". Its limits start switched off.
- **RAM Clock** is the speed the memory is set to, in MT/s as in Task Manager. It does not change while the PC runs.
- **FPS:** until it has its permission the overlay says **Set up FPS**. Click it to start.

A reading that is not available shows "—".

## Which WireViews and cards work

KelVolt finds the pin source by itself. **Pin source**, in the **Controls** menu in Settings under **Where readings come from**, says what it found.

**WireViews connected over USB**

- WireView Pro II
- WireView Pro II Noctua Edition
- WireView II (no probes)
- WireView II Phanteks Edition (no probes)

**Graphics cards with their own pin sensors**

- ROG Astral RTX 5080: also OC, White OC and Hatsune Miku OC
- ROG Astral RTX 5090: OC, White OC, LC, 5090D OC and BTF OC
- ROG Matrix Platinum RTX 5090
- Cooler Master RTX 5090 OEM

> **Only the WireView Pro II has been tried.** The others should work, but nobody has confirmed them yet. If you have one,
> **Report on GitHub** beside Pin source opens a new issue with your card, its driver and what the sensor answered filled in. You read it and
> send it yourself. **Copy details** copies the same.

**Does not work:** the first WireView and WireView Pro. They show readings only on their own screen; a PC cannot read them.

**Both a WireView and such a card?** A list lets you choose. **Automatic** takes the pins from the WireView, and from the card while the WireView is
unplugged. The choice changes only the pins and their totals. Board temperatures, probes and checks always come from the WireView.

KelVolt never tries the pin sensor of a card that is not on the list, and it only reads.

## Without a WireView

With no WireView and no card with pin sensors, the status says **No pin source**. The same happens when a WireView is unplugged, unsupported or has its USB lock blocked. The list of readings then says what is needed: Total Power, Total Current and Average Voltage need GPU-Z, HWiNFO64 or AIDA64 running; Pins, Pin Max and Imbalance need a WireView or a card with pin sensors. The **Controls** menu in Settings has a download link for each program.

- **Total Power**, **Total Current** and **Average Voltage** then come from the graphics card's 16-pin readings, through HWiNFO64, AIDA64 or GPU-Z, whichever of them is running first in that order. Each says so, for example **via HWiNFO**.
- 12VHPWR Pins, Max Pin Current, Pin Imbalance and the WireView's temperatures show "—".
- Everything else works as usual. It switches back by itself when a WireView is found.

These figures are the card's own and can differ from a WireView's (57.9 W against 66.3 W at idle in one reading), so a limit you
set on them may trigger later. The current from GPU-Z and HWiNFO64 is worked out as power ÷ voltage. This has only been checked on an RTX 5090. A card
with no 16-pin connector shows "—".

## Graphics card readings

The overlay finds the graphics card by itself. There is nothing extra to install, except for GPU Hotspot Temp on cards that are not AMD.

| Reading | NVIDIA | AMD | Intel Arc |
|---|---|---|---|
| GPU Temp | NVIDIA driver | AMD driver or Windows | Intel driver or Windows |
| GPU Memory Temp | NVIDIA driver | AMD driver | Intel driver |
| GPU Power (the whole card) | NVIDIA driver | AMD driver | Intel driver |
| GPU Clock, GPU Memory Clock | NVIDIA driver | Windows | Windows |
| GPU Load, GPU Memory Used | NVIDIA driver | Windows | Windows |
| GPU Fan | NVIDIA driver | AMD driver | Intel driver |
| GPU Hotspot Temp | the tool you select | AMD driver, or the tool you select | the tool you select |

- **Several graphics chips:** the overlay shows the card with the most memory. Graphics built into a CPU are used when there is no card; they give load and memory, and rarely a temperature or power.
- **GPU Fan** shows the fastest fan in RPM, with its percentage under the name. If one fan stands still while the others turn, the tile says so, for example "Fan 2 stopped". 0 RPM is normal on a cool card. Its limits start switched off. NVIDIA drivers from before late 2024 give only the percentage. The AMD and Intel fan readings have not been tried on a real card yet.
- **Clocks:** the meter ranges and their yellow and red parts are for looks, not safety limits, unless you set a Warning or Critical limit.
- **GPU Memory Clock** matches GPU-Z on GDDR6X and GDDR7 cards. On plain GDDR6 cards it reads half of GPU-Z's figure. On AMD and Intel cards it is shown as Windows gives it.
- **If the app closes** while it first calls an AMD or Intel driver, it leaves that driver alone from then on and reads the card through Windows, until the driver or KelVolt is updated.

## CPU Temp

Windows has no CPU temperature to give, so the overlay reads it from a monitoring tool. There is nothing to select: it takes the first of these that is
running and sharing a value, and moves on to the next when that one stops. The tile says which, for example **via HWiNFO**.

| Order | Tool | What to turn on |
|---|---|---|
| 1 | HWiNFO64 | *Settings → Shared Memory Support*, with the sensors window running. The free edition switches it off after 12 hours |
| 2 | AIDA64 | shared memory under *Preferences → External Applications*, including **CPU Package** |
| 3 | [MSI Afterburner](https://www.msi.com/Landing/afterburner) (free) | **Settings → Monitoring**, tick **CPU temperature**, the line without a number |
| 4 | GPU-Z | just leave GPU-Z running |

It is the temperature of the whole processor package. The tile shows "—" when none of them has a value. Its limits start at 85 °C and 95 °C. The
overlay only reads what a tool shares on your PC. It has only been checked on an Intel Core i7-14700K.

## GPU Hotspot Temp

On an AMD card it comes from the card's driver. NVIDIA does not share the hot spot temperature of RTX 50 cards through its public driver interface, so on
other cards the overlay reads it from a monitoring tool. It takes the first of these that is running and sharing a value, and the tile says which:

| Order | Tool | What to turn on |
|---|---|---|
| 1 | HWiNFO64 | *Settings → Shared Memory Support*, with the sensors window running. The free edition switches it off after 12 hours |
| 2 | AIDA64 | shared memory under *Preferences → External Applications*, including the GPU Hotspot sensor |
| 3 | GPU-Z | just leave GPU-Z running |

The tile shows "—" when none of them is available. The overlay only reads what the tool shares on your PC: no driver, no admin, no network. The
way GPU-Z and HWiNFO share their readings is unofficial and may change between versions.

**Not supported:** HWMonitor, which has no documented way to read its values, and LibreHardwareMonitor, which reports no hot spot on RTX 50 cards.
