# RelaySorter5440 relay jig PCB (rev A)

The KiCad 10 design for the test jig's custom PCB (item 3 in [JIG-BOM.md](../../docs/JIG-BOM.md)): one 6-pole
TE 27E630 socket that takes all three relay types, a force (F) and a sense (S) test point for every socket contact,
the coil test points, the ZERO bar and the two SENSE posts. The board is also the lid of a Hammond 1590D box.
It was laid out from the specification in JIG-BOM.md §2. The changes made since are listed below, and where they
differ from §2, this design wins.

![RelaySorter5440 relay jig PCB, top view (copper on both layers, silkscreen and outline)](images/board-top.png)

*Top view: top copper, bottom copper, silkscreen and outline drawn together. The S traces run on the top layer and
the F traces on the bottom, along the same paths.*

## Files

| File | What it is |
|---|---|
| `RelaySorterJig.kicad_pro` | The project. Open it in KiCad 10 |
| `RelaySorterJig.kicad_sch` | Schematic (A3): socket J1, 36 contact test points, coil test points, ZERO bar, SENSE posts, holes |
| `RelaySorterJig.kicad_pcb` | Board: 187.75 × 119.50 mm, 2 layers, 2.0 mm, 1590D lid outline |
| `RelaySorterJig.kicad_dru` | Custom design rule for the socket's sense tabs (see *DRC*) |
| `RelaySorterJig.kicad_sym`, `RelaySorterJig.pretty/` | Project symbol and footprint libraries (`${KIPRJMOD}`) |
| `images/board-top.png` | The picture above |

Fabrication files (Gerbers, drill, IPC-356, PDFs for PCBWay) aren't generated yet.

## Layout

All positions are in inches from the board's bottom-left corner, Y up, as in JIG-BOM §2.

| Item | Position |
|---|---|
| Socket J1 (contact row 1, middle column) | X 3.696, Y 2.692. The socket body's centre lines up with the P2/P5 row |
| Relay stud holes H7, H8 | X 3.519 and 3.873, Y 2.413 |
| Test point rows | P1 and P4 at Y 1.900, P2 and P5 at 2.697, P3 and P6 at 3.494 (0.797 in, 20.24 mm, apart) |
| Test point columns, P1–P3 | COM S X 2.652, COM F 2.352, NC S 2.052, NC F 1.752, NO S 1.452, NO F 1.152 |
| Test point columns, P4–P6 | Mirrored about X 3.696: COM S 4.740 … NO F 6.240 |
| Coil test points TPC1 (COIL +), TPC4 (COIL −) | X 3.471 and 3.921, Y 1.692 |
| SENSE HI (J2), SENSE LO (J3) | X 5.073 and 5.823, Y 0.591: 15 mm up from the bottom edge, centred between H2 and H3, 0.75 in apart (dual-banana spacing) |
| ZERO bar ZB1 | ZF1, ZS1, ZS2, ZF2 at X 1.494, 1.794, 2.094, 2.394, Y 0.591: centred between H1 and H2 |
| Box screw holes H1–H6 | As §2.4 |

Each trace leaves the socket, runs to its own riser in the 0.75 in channel between the socket and the inner test
point columns, then along a lane beside its row: NC just below the row, COM on the row (S) or 0.1 in above (F), NO
0.16 in above. COM leaves the socket between its pole's NC and NO pins. Contact traces are 0.3 mm, coil traces
0.5 mm. The tightest clearance is 0.294 mm against a 0.2 mm rule.

## Changes from JIG-BOM §2

| Change | Why |
|---|---|
| Socket centred, then moved so its body centre is on the P2/P5 row | Layout review |
| Test point columns 10 mm further from the socket; rows 20.24 mm apart instead of 15.24 mm | Layout review: more room around the clips. Wider column spacing as well wouldn't fit the 1590D lid |
| SENSE posts moved to the bottom right, ZERO bar to the bottom left, board name to the top left | Layout review |
| Routing as described above, not §2.5's paths | The new socket position puts the P2/P5 pins above their own row |
| ZERO bar is one net-tie footprint (copper on both layers, solder-masked) instead of four test points and a pour; no stitching vias | KiCad can't tie four nets through a board pour. The four plated test point holes join the two layers where the clips go, and the lead zero needs only a sub-milliohm bar |
| Sense tabs are 0.8 × 0.5 mm ovals centred 1.15 mm from their pin, and the S traces start 1.30 mm out | Keeps the trace ends clear of the drilled holes |
| Test point references are `TP<socket pin><S or F>` (TP6S, TP6F …), so the socket pin number is beside each test point | §2.7's pin numbers |
| "AZ420: bottom rows" sits right of the socket, with a `]<--` arrow to the two contact rows at the coil end | Layout review |

## DRC

KiCad 10's DRC on rev A: **0 errors, 0 unconnected items**, and the three warnings below.

- `RelaySorterJig.kicad_dru` lets the socket's sense tabs touch their own pin's annular ring. That's the net tie,
  and the 0.22 mm ring can't also keep the 0.25 mm hole clearance. KiCad's DRC reads the rule. The KiCad MCP
  server's file-based DRC doesn't, and reports those 18 tabs as hole-clearance errors.
- *NPTH inside courtyard* is off for this project: the relay stud holes are meant to be under the relay.
- Expect two library-mismatch warnings (J1 and ZB1; *Update Footprints from Library* clears them) and one
  silkscreen-overlap warning where the AZ420 arrow crosses the socket outline.
- Leave *Test for parity between PCB and schematic* off. The contact test points are named after their socket pin
  (TP6S, TP6F …), and KiCad counts a reference that doesn't end in a number as unannotated, so the parity test
  stops and offers to annotate. Don't: annotating would renumber the 36 test points and lose the pin numbers.

## Check with real parts before ordering

- Which 27E630 tail is which pin, against the TE drawing the footprint was drawn from (JIG-BOM §5).
- That an AZ420 seats at the coil end with its pins 8, 9 and 10 on socket positions 14, 15 and 16.
- That the 3770 SENSE posts and the ZERO bar's solder joints clear the 1590D's walls and bosses.
