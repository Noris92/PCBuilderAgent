# Arrow Lake (microprocessor)
Source: https://en.wikipedia.org/wiki/Arrow_Lake_(microprocessor)
License: CC BY-SA 4.0 (Wikipedia contributors). Retrieved 2026-12-15 via the Wikipedia API; plain-text extract, reference sections removed.

Arrow Lake is the codename for Core Ultra Series 2 processors designed by Intel, released on October 24, 2024. It follows on from Meteor Lake which saw Intel move from monolithic silicon to a disaggregated multi-chip module design. Meteor Lake was limited to a mobile release while Arrow Lake includes both socketable desktop processors and mainstream and enthusiast mobile processors. Core Ultra 200H and 200HX series mobile processors followed in early 2025. Arrow Lake desktop CPUs integrated Thunderbolt 4 and USB4 support in the CPU, which allowed it to not be limited by PCIe 3.0 speeds and use simple re-timers instead. The chipset has the same maximum five integrated USB 3.2 2×2, and is Thunderbolt 5 ready if a discrete board is used. The integrated GPU added HDMI 2.1 FRL 48 Gbit/s (also in Meteor Lake) and variable refresh rate (VRR) support. CU-DIMM DDR5 memory support was added and is needed for optimal performance.


== Background ==
The first official mention of Arrow Lake came on February 17, 2022 at Intel's Investor Meeting where it was confirmed that Arrow Lake would be the successor to Meteor Lake. Arrow Lake was confirmed to use a disaggregated construction and would be fabricated on Intel's 20A node and external nodes.
In September 2023, Intel CEO Pat Gelsinger showcased a 20A wafer at Intel's Innovation event containing Arrow Lake test dies, reiterating that Arrow Lake products were on schedule. On December 14, 2023, Meteor Lake launched in 9 W and 15 W form factors for premium notebooks, followed by 15 W Raptor Lake-U Refresh for entry-level laptops on January 9, 2024, at CES.
Also, at CES 2024, Intel stated that Arrow Lake would launch for desktop in the second half of 2024. Intel claimed that Arrow Lake would be the "world's first gaming processor with an AI accelerator" despite AMD's Ryzen 8000G desktop APUs, codenamed "Phoenix-G", with a dedicated XDNA AI engine launching first in January 2024. On May 20, 2024, Intel reaffirmed that Arrow Lake was on track for a Q4 2024 release with an update promised at Computex in the following weeks. On June 4, 2024, Intel shared details on the Lion Cove P-cores and Skymont E-core architectures that are shared between Arrow Lake and Lunar Lake.
Arrow Lake-S desktop processors were announced on October 10, 2024 with an October 24 release date.


== Architecture ==
Arrow Lake is a two-way x86 architecture designed to scale from 28W mobile form factors to 125 W enthusiast desktop segments. The architectural construction behind Arrow Lake maintains many of the direct elements from Meteor Lake. It is a disaggregated MCM design fabricated on various nodes from TSMC. Arrow Lake reuses the same SoC and I/O extender tiles from Meteor Lake while adding a new compute tile and a smaller graphics tile intended for desktop.


=== Process node ===


=== Compute tile ===
The previous generation Meteor Lake used the Intel 4 process on its compute tile with Arrow Lake originally planning to move to Intel's 20A node. In September 2024, Intel announced the cancellation of its 20A node so it could shift its focus to the development of 18A instead. Intel's 20A node planned to introduce gate-all-around (GAA) transistors, which Intel refers to as RibbonFET, and those transistors receive backside power delivery that Intel calls PowerVia. RibbonFET is Intel's first new transistor design since the introduction of FinFET in 2011. Arrow Lake's compute tile is fabricated on TSMC's N3B node instead of 20A. Similar to what the previous generation Meteor Lake did, Arrow Lake's compute tile introduces both new Lion Cove P-cores and new Skymont E-cores. Arrow Lake's Lion Cove and Skymont core architectures are also shared with Lunar Lake.


==== Lion Cove ====

Lion Cove P-cores features wider decoder and dispatch engines, a greater number of integers ALUs, larger L2 caches, and a redesigned cache hierarchy. Intel claims a 9% IPC (instructions per cycle) improvement for Arrow Lake's Lion Cove cores. Lion Cove in Arrow Lake has an increased 3 MB of L2 cache compared to 2.5 MB in Lunar Lake's Lion Cove implementation. Lion Cove's L2 cache is 50% larger over the previous generation Raptor Cove core with 2 MB of L2 cache. Lion Cove has an L2 bandwidth of 32 bytes per cycle. Lion Cove P-cores include support for AVX-512 instructions but AVX-512 has been disabled in Arrow Lake processors due to its heterogeneous architecture. The Skymont E-cores do not feature AVX-512 instructions support so AVX-512 is disabled to ensure that both core types are equal in their capabilities.
There has been a clock speed regression for Lion Cove P-cores in Arrow Lake-S desktop processors. The Core Ultra 9 285K has a peak clock speed of 5.7 GHz compared to the higher 6.2 GHz clock speed of the Raptor Lake Core i9-14900KS. One of key features introduced in Lion Cove was the ability to have 3 multiplications per cycle (assuming they are independent of course).


===== Simultaneous multithreading (SMT) =====
Simultaneous multithreading (SMT) has been removed from Arrow Lake's Lion Cove P-cores. SMT first made its debut in an Intel desktop processor with the Northwood-based Pentium 4 in November 2002. Its removal in Arrow Lake marks the second time since then that SMT has been completely removed from a new x86-64 Intel performance-oriented core architecture rather than it simply being disabled in some lower-end Celeron and Pentium SKUs. SMT, or Intel's marketing term HyperThreading, allows a single physical CPU core with two threads to execute two tasks simultaneously. In the early 2000s, SMT was a way to add more processing threads to single-core CPUs while not using too much die space. The removal of SMT allows the physical core die area to be reduced. Increasing the number of processing threads with a greater number of physical cores can compensate for the removal of SMT providing two threads per core. Many ARM-based processors, such as Apple's M series System on a chip (SoCs), do not feature SMT as it is less beneficial on processors with a short processor pipeline and including it increases the physical core area. With a longer processor pipeline, like the one used by Intel, it is more difficult to keep the CPU cores fed with useful data in a workload. Cores with longer pipelines are able to support high clock speeds but with fewer instructions per clock (IPC). Further, Intel argued SMT was not needed with the additional cores offered in Arrow Lake and related hybrid designs with greater numbers of P and E cores, and reduced power and transistor requirements.


==== Skymont ====

Skymont E-cores focus on enhanced branch prediction and instruction fetch, increased throughput for 128-bit floating-point and SIMD vector data types, and their L2 cache receiving a doubling in bandwidth. Intel claims a 32% IPC uplift in multi-threaded integer workloads compared to Gracemont and 55% in multi-threaded floating point.


==== Core layout ====

The physical layout of P-cores and E-cores has changed in Arrow Lake with a cluster of four E-cores placed between two P-cores. In contrast, Alder Lake, Raptor Lake, and Meteor Lake placed all P-cores together in one group and all E-cores together in another which reduces core-to-core latency when moving instructions or data between the P-cores and E-cores. The previous approach required data to travel a longer distance along the ring bus between both core types. The new approach also helps to alleviate some of thermal issues of Raptor Lake, as the heat from the high-powered P-cores is more spread out, allowing for easier cooling.


=== Graphics tile ===
Arrow Lake's graphics tile remains largely unchanged architecturally from Meteor Lake. Just like Meteor Lake, the graphics tile in Arrow Lake is fabricated on TSMC's N5P node. Arrow Lake-S desktop processors feature 4 Xe-LPG cores based on the Alchemist graphics architecture. However, Arrow Lake mobile processors feature up to 8 slightly modified Xe-LPG+ (Gen12.74) cores which add support for Dot Product Accumulate Systolic (DPAS) instructions. DPAS instructions were included in Xe-HPG cores for discrete Arc graphics but were disabled in the lower power Xe-LPG variant. DPAS instructions allow FP16, BF16 and INT4 data types to be multiplied, giving the GPU the ability to perform more operations per cycle.


=== SoC tile ===
Arrow Lake reuses the same SoC tile design from Meteor Lake, fabricated on TSMC's N6 node. The SoC tile used for Arrow Lake-S desktop processors was originally designed for cancelled Meteor Lake-S processors for desktop. It does not contain any low power E-cores. Mobile variants of Arrow Lake reuse Meteor Lake's SoC tile that includes two Crestmont low-power E-cores, which are different to the Skymont E-cores in the CPU compute tile. The Crestmont low-power E-cores do not have an L3 cache like the Skymont E-cores do in the CPU tile.


== NPU ==
Arrow Lake uses the same Neural Processing Unit (NPU) as found in Meteor Lake that provides 13 TOPS of INT8 rather than the 45 TOPS NPU 4 found in Lunar Lake. For comparison, Ryzen 8000G desktop APUs have an XDNA-based NPU capable of 16 TOPS. Across the NPU, CPU and integrated GPU, Intel advertises Core Ultra 200S CPUs to hit 36 overall TOPS, while AMD's Ryzen 8000G desktop APUs are capable of delivering a theoretical 39 TOPS of AI performance.


=== Memory controller ===
Arrow Lake is Intel's first desktop architecture to feature DDR5 memory support exclusively with support for DDR4 being removed. Alder Lake and Raptor Lake supported both DDR4 and DDR5 memory. Arrow Lake-S desktop processors support the same DDR5-5600 UDIMM speeds as Raptor Lake but Arrow Lake has added support for Clock Unbuffered DIMM (CUDIMM) and Clock Small Outline DIMM (CSODIMM) memory. CUDIMMs add a clock driver to traditional unbuffered DIMMs that is able to regenerate the clock signal locally on the DIMM for better stability at high memory speeds. With CUDIMMs and motherboard support, Arrow Lake is able to run overclocked DDR5-10000. At Computex in June 2024, ASRock showed a LGA 1851 socket motherboard with CAMM2 memory slots.


== List of Arrow Lake processors ==
Each Xe core on the integrated GPU contains 16 vector engines (VEs) and one ray-tracing unit.


=== Desktop ===


==== Arrow Lake-S ====
CPUs underlined support Intel vPro with the Q870 (enterprise) and W880 (entry-level workstation) chipsets, and ECC memory only on the W880 chipset.


=== Mobile ===


==== Arrow Lake-U ====
Arrow Lake-U uses refreshed Meteor Lake silicon fabricated on the Intel 3 node, and as such still supports HyperThreading while the rest of the Arrow Lake product line does not.


==== Arrow Lake-H ====
CPUs underlined support Intel vPro.


==== Arrow Lake-HX ====
CPUs underlined support Intel vPro, and UDIMM ECC memory with the WM880 chipset, intended for desktop replacement-class mobile workstations.


== List of Arrow Lake Refresh processors ==


=== Desktop ===


==== Arrow Lake-S ====
CPUs underlined support Intel vPro with the Q870 (enterprise) and W880 (entry-level workstation) chipsets, and ECC memory only on the W880 chipset.


=== Mobile ===


==== Arrow Lake-HX ====


== Reception ==

Arrow Lake-S desktop processors received mixed reviews at launch due to its lack of generational performance uplift or even performance regression in some cases. Paul Alcorn's review for Tom's Hardware gave the Core Ultra 9 285K three out of five stars. Alcorn concluded that it is "hard to recommend the Core Ultra 9 285K over competing processors" due to struggling to "keep up with their prior generation counterparts in gaming". On average, the 285K loses to AMD's Zen 5-based Ryzen 7 9700X while the Core Ultra 5 245K is outperformed by the Zen 3-based Ryzen 7 5700X3D, whereas the 5700X3D in itself is in turn of what's essentially a lower-clocked variant of the 5800X3D being released in April 2022 (which has been virtually held back since in favor of the 5800X3D itself) – A by then already 2-year old CPU at the time of the release and following test of Arrow Lake itself.
Steven Walton's three star review for TechSpot found similarly lacking gaming performance with the 285K particularly struggling in Cyberpunk 2077: Phantom Liberty, falling behind the 14900K by 20%, and in A Plague Tale: Requiem where it was outperformed by the 14900K by 17%. Some titles saw less of a regression such as Hitman 3 where it was 2% slower than the 14900K with Walton calling it "14700K-like performance". In productivity, TechSpot found the 285K to be weaker than the 14700K and 14900K in Adobe Premiere Pro 2024 and was bested by the 12600K in Photoshop 2025. Another concern for Arrow Lake was its higher pricing compared to the similarly performing 14900K's street pricing. This is in addition to requiring a new motherboard due to the new LGA 1851 socket.
Arrow Lake was commended for advances in power efficiency compared to Raptor Lake. TechSpot observed that, in gaming, Arrow Lake's power consumption is "much improved over the 14900K" but "the results still fall short when compared to Ryzen processors". PCWorld found a 17% (65 watts) decrease in power consumption during a HandBrake AV1 encode and a 16% (22 watts) decrease during Cinebench 2024's single-core benchmark. The Skymont E-cores in Arrow Lake were praised by Nick Evanson in PC Gamer. Evanson found that newer, more multithreaded games like Cyberpunk 2077 and Baldur's Gate 3 could utilize E-cores alongside the P-cores for increased performance rather than being limited to the 8 threads provided by the more powerful P-cores. Games having to increasingly rely on E-cores may be due to the removal of SMT from the P-cores, providing 8 fewer P-core threads compared to Raptor Lake.


=== Sales ===
In the United States and Japan, the Core Ultra 9 285K sold out at major retailers, though supply to retailers was reported to be limited at launch due to enthusiasts.


=== Response from Intel ===
In November 2024, Robert Hallock, vice president and general manager of client AI and technical marketing at Intel, acknowledged that Arrow Lake's launch "didn't go as planned" as gaming performance regression was observed in reviews. Hallock claimed that Arrow Lake processors suffer from a "series of issues" at both the operating system and BIOS levels. Third-party reviews did not reflect Intel's own internal testing according to Hallock. One reviewer recorded Arrow Lake memory latency as high as 180 ns, over twice the 70–80 ns expected memory latency. Hallock promised updates and fixes for Arrow Lake to come by early December 2024. Intel subsequently released a report addressing the poor gaming performance. The ostensibly "untapped performance" was never restored and subsequent benchmarking by independent reviewers didn't reveal any serious performance uplift vs. the initial released firmware, and the lineup continued to underperform vs. even the previous generation AMD Zen 4 chips. Intel later admitted that they had "fumbled" the Arrow Lake architecture and they were hopeful for the future.