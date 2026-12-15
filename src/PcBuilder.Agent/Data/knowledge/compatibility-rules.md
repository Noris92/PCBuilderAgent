# PC compatibility and budget notes
Source: team-written notes (PC Garage listings Dec 2026, AMD/Intel/NVIDIA spec pages)
License: CC BY 4.0 (written by the project team)


AM5 socket (AMD Ryzen 7000/9000) works only with B650, B650E, X670, X670E, B850, X870 and X870E motherboards. AM5 supports DDR5 memory only; DDR4 sticks do not fit.

LGA1700 socket (Intel 12th, 13th and 14th gen) works with B660, B760, H670, Z690, Z790 motherboards. Each LGA1700 motherboard supports either DDR4 or DDR5, never both - check the board model.

Power supply sizing: add CPU TDP plus GPU board power plus about 75W for the rest of the system. Keep the total under 80% of the PSU rating for efficiency, noise and headroom for transient spikes.

GPU clearance: compare the graphics card length with the case's maximum GPU length. Keep at least 15mm of margin for power cables, especially with 12VHPWR connectors.

Form factor: an ATX case accepts ATX, mATX and ITX motherboards. An mATX case does not accept ATX motherboards.

## Budget allocation guides

Market note (December 2026, PC Garage prices): RAM is unusually expensive. A 32GB DDR5-6000 kit costs about 3,500 RON and a 16GB DDR5 kit about 1,800 RON, while 16GB DDR4-3200 costs about 800-900 RON. For tight budgets, an Intel LGA1700 platform with a DDR4 motherboard (e.g. B760 DDR4) saves 1,000-2,500 RON on memory compared to AM5, which supports DDR5 only.

Gaming at 1440p (current prices): GPU about 35-40% of the budget, RAM 20-25% (32GB DDR5 or 32GB DDR4), CPU 10-15%, motherboard 7%, SSD 5-7%, PSU 3-4%, case 3-4%. A complete 1440p build with an RTX 5070 or RX 9070 XT and 32GB DDR5 costs about 11,000-12,500 RON.

Video editing 4K: prioritise CPU cores and RAM. Roughly 30% CPU, 20% GPU (NVENC/hardware encoding helps), 15% RAM (64GB recommended), 10% fast NVMe storage.

Local LLMs: VRAM is the main constraint. A 7-8B model at 4-bit quantization needs about 6-8GB VRAM; a 13B model needs about 10-12GB; a 70B model needs 40GB or more (multiple GPUs or heavy CPU offload).

4K Ultra with path tracing in demanding games requires a top-tier GPU (RTX 5090 class, about 48,000 RON) or at least an RTX 5080 (about 11,000 RON). With current prices even the cheapest new gaming GPU (RTX 5060, about 3,100 RON) costs more than 3,000 RON, so a 3,000 RON budget cannot build a new gaming PC; a realistic entry 1080p gaming build (Core i5 12400F, B760M DDR4, 16GB DDR4, RTX 5060, 1TB SSD, 550-650W PSU, budget case) costs about 6,400 RON.

Intel Core Ultra 200 (Arrow Lake, e.g. Core Ultra 5 245K, Core Ultra 7 265K) uses socket LGA1851 and B860/Z890 motherboards with DDR5. It does NOT fit LGA1700 (B760/Z790) boards.

Coolers: K/X processors and all "Tray" processors come without a cooler. Check the cooler height against the case's maximum CPU cooler height. AIO liquid coolers need a free 240/360mm radiator mount in the case.

Budget gaming builds (December 2026, PC Garage prices): the cheapest sensible gaming PC uses a
6-core CPU with a stock cooler (Ryzen 5 8400F / 5600, Core i3-14100F, Core i5-12400F), an A620 / H610
/ B760M board, 16GB RAM, an RTX 5050 / RTX 5060 / RX 7600 / Arc B580, a 500GB-1TB NVMe SSD, an 80+
certified 500-650W PSU and a basic mATX case. Box CPUs with a stock cooler save 70-200 RON. A single
16GB DDR5 stick costs less than a 2x8GB kit but runs in single channel (about 5-10% fewer FPS).

PSU safety: only recommend 80+ certified power supplies for a PC with a dedicated GPU. Cheap
uncertified units (often under 150 RON) can fail and damage other parts.

Monitors and peripherals: for 1080p gaming a 24-25 inch 165-180Hz IPS monitor is enough (about
550-800 RON); 1440p gaming suits a 27 inch 144-165Hz QHD monitor (about 800-900 RON). A 4K 60Hz
monitor is good for editing, not for fast games. Keyboard + mouse + headset can cost 350-1,000 RON;
they count in the budget only if the user asks for them.
