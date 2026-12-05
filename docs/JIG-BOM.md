# Relay test jig: design, assembly and bill of materials

The jig holds one relay at a time and brings every relay pin out to a pair of posts: **F** (force) and **S** (sense).
Each pair is joined only at the socket pin's pad, so the 3458A measures the contact and the socket pin, and nothing
of the clips or wiring. It also carries the coil posts and a copper **ZERO** bar for the lead zero.

One custom PCB, with one 6-pole socket (TE 27E630), tests all three relay types. The board is also the lid of a
Hammond 1590D die-cast aluminium box (item 18): it screws on in place of the box's own lid. **The PCB is designed**
(item 3): the KiCad 10 files are in [hardware/RelaySorterJig](../hardware/RelaySorterJig/README.md). It was laid
out from the specification in §2 (fabrication, placement, netlist, footprints, routing, silkscreen and the fit to
the box). Its README lists where the layout has since moved away from §2, and for those points the KiCad files win.

![The jig PCB, top view](../hardware/RelaySorterJig/images/board-top.png)

| Relay | Poles | Board poles used | 5440B positions |
|---|---|---|---|
| P&B R10-E-5874-1 | 6 Form C | P1–P6 | 16 |
| Zettler AZ431-E-5551-2 | 4 Form C on a 6-pole frame | 4 of P1–P6 | 5 |
| Zettler AZ-420-12-203 | 2 Form C | P1 and P4 (see below) | 4 |

The AZ431 fits the same 6-pole socket as the R10: the 5440B fits both in the same 6-pole socket (P&B 27E348,
Fluke 281253), and the two makers use the same mounting geometry. Both datasheets number the 6-pole terminals the
same way (§3.5), but the AZ431-E-5551-2 has only 4 of the 6 poles fitted. The app's *Check pin map* finds which
ones on the first relay.

**The AZ420 in the 6-pole socket.** The drawings say a 2-pole relay plugs into the coil end of the 27E630:

- TE's socket drawing (§2.4) has one footprint for every pole count: the coil tails and the first contact row are
  0.550 in apart whatever the size, with the relay's mounting stud and nib between them, and the extra poles are
  added at the far end. The bodies
  bear this out: the 6-pole socket is 0.412 in longer than the 2-pole (1.390 against 0.978 in), and its contact
  block is 0.413 in longer (0.725 against 0.312 in). Everything from the coil end to the first contact row is the
  same.
- The AZ420-series footprint matches the R10's to within the ±0.010 in tolerance: contact rows at 0, 0.106, 0.212,
  0.320, 0.424 and 0.531 in, against TE's 0, 0.110, 0.210, 0.320, 0.420 and 0.530 in. The coil-to-first-row distance
  is 0.543 in, against TE's 0.550. Fluke fits the AZ420 in a P&B R10 socket (27E501) and the AZ431 in another
  (27E348).
- The top of the socket is flat, so a shorter relay sits on the coil end and leaves the far four rows empty.

The catch is the pin numbers. The R10 and AZ420 6-pole relays put **P1 (pins 5–7) and P4 (pins 14–16)** in the two
rows nearest the coil, and P2 (pins 8–10) in rows 3 and 4. The 2-pole relay puts pins 8–10 in rows 1 and 2, where
the 6-pole has 14–16. So in the jig the AZ420's second pole is on the posts for socket pins 14 (NC), 15 (COM)
and 16 (NO), and `relays.json` lists it that way. The prompts give socket pin numbers, which the silkscreen shows
beside every post, so they lead to the right posts whichever row a pole is on.
Confirm all this with a real AZ420 in a 27E630 when the parts arrive (§5); *Check pin map* does it in one pass.

The 20C251 hold-down spring is **optional**. It's sized for a 6-pole relay and won't hold a 2-pole one, and the
socket's contacts grip the relay well enough on a bench jig. Fit it if relays work loose while the leads are moved.

See [TEST-PROCESS.md](TEST-PROCESS.md) for how the jig is used, and `hookups/03-jig-and-zero.png` for a sketch of the layout
(not to scale; §2.2 has the dimensions).

![Jig and lead zero](hookups/03-jig-and-zero.png)

---

## 1. Design notes

- **Kelvin posts.** Every contact pin of the socket (pins 5–22) goes to two Keystone 5000-series test points, one
  for S and one for F, each on its own PCB trace from the pin's pad. The coil pins (1 and 4) get one post each;
  pins 2 and 3 aren't used. The two traces meet only at the pad, so current in the F trace doesn't
  flow in the S trace.
- **Colour by function.** COM posts are red, NC yellow, NO white, coil + orange, coil − black. The ZERO posts are
  white, the same type as the contact posts, so the lead zero sees the same metal junctions as a real reading.
- **Same metals in each pair.** Both posts of a pair, and both traces, are identical, so their junctions cancel when
  the board is isothermal. Keep the board away from airflow, and don't hold it while measuring.
- **Socket.** The R10 sockets have tin-plated spring-brass contacts. That's a known weak point at dry-circuit
  level, and it's inside the measured loop. It's the same R10 socket family the 5440B uses, and the jig qualification step
  (TEST-PROCESS §5.4) checks that it isn't adding variation. If a qualification fails, replace the socket. The
  27E630 (item 1) is obsolete, so DigiKey sells only what it has left, and the BOM includes a spare.
- **Clips.** Pomona 3782 minigrabbers have gold-plated beryllium-copper contacts. The banana ends are nickel-plated
  brass. The force leads plug straight into the 2401, where small voltages don't matter.
- **Sense path to the 3458A.** The 3458A's input terminals are gold-plated tellurium copper. Pomona 5295 low-thermal
  patch cords (gold-plated tellurium-copper banana at the meter, gold-plated copper spade lug at the other end, 12 AWG
  bare copper) run from the 3458A to two Pomona 3770 binding posts on the jig (gold-plated tellurium copper), so
  the meter end is copper to copper. The yellow and blue sense leads plug into the 3770s. Their nickel-plated
  bananas then sit side by side on the jig as a matched HI/LO pair, so their junctions cancel when the board is
  isothermal, and the lead zero captures what's left.
- **Coil.** The coil isn't in the measurement path. Use plain posts and leads, and keep the coil traces away from
  the sense traces.
- **Enclosure.** The PCB is the faceplate of a Hammond 1590D box. The box keeps air off the underside, where the
  solder joints and the 3770 studs are, adds thermal mass so the board warms and cools slowly, and makes the jig a
  solid object that doesn't move when leads are clipped on. The posts and socket stay on top, open to the operator.
  The box connects to nothing.

## 2. Custom PCB specification

Everything needed to lay out the jig board, by hand or with a tool. Dimensions are in inches (mm in brackets).
Coordinates are in inches, looking at the component side, with the origin at the bottom-left corner and the top
edge facing the 3458A. The board replaces the lid of a Hammond 1590D box (item 18), so its outline and screw holes
match the box's rim (§2.4, *Enclosure*). §2.9 lists the files a layout should produce.

The layout made from this section is in [hardware/RelaySorterJig](../hardware/RelaySorterJig/README.md). After a
layout review, the socket, test point rows and columns, SENSE posts, ZERO bar and routing moved from the positions
below; that README gives the positions as built and the reasons.

### 2.1 Fabrication

| Parameter | Value |
|---|---|
| Size | 7.392 × 4.705 in (187.75 × 119.50 mm), the outline of the 1590D's rim, corners rounded to 0.236 in (6.0 mm) radius like the box's (§2.4, *Enclosure*) |
| Layers | 2, FR-4 (Tg 130 °C or better) |
| Thickness | **2.0 mm (0.079 in)**. Not 1.6 mm: the 3770 needs at least 0.070 in (§2.4). Keystone rates the test points for 0.062–0.093 in boards |
| Copper | 1 oz (35 µm) on both layers |
| Finish | ENIG (HASL is acceptable). Every part is soldered, so bare copper isn't needed |
| Solder mask | Both sides, any colour |
| Silkscreen | White, component side (§2.7) |
| Minimum trace / space | 0.008 / 0.008 in (0.2 / 0.2 mm); use 0.012 / 0.012 in where there's room |
| Holes | Listed in §2.4; all plated except the 3770 cut-outs, the six box screw holes and the two relay stud holes |
| Vias | 0.012 in (0.3 mm) drill, 0.024 in (0.6 mm) pad, tented (covered by solder mask) |
| Quantity | 1 is fitted; order the fab's minimum (usually 3–5) |

There is no ground net and no copper pour, apart from the ZERO bar (§2.6). Remove all other unused copper.

### 2.2 Placement

Each pole has its own row of six test points on one side of the socket: P1–P3 on the left and P4–P6 on the right.
P1 and P4 are the rows nearest the coil end, then P2 and P5, then P3 and P6, so each row sits beside its own socket
pins. Working outwards from the socket, every row is COM S, COM F, NC S, NC F, NO S, NO F. To measure the next
pole, the operator moves both lead pairs along to the next row.

| Part | Ref | Position (X, Y) |
|---|---|---|
| Socket, TE 27E630 | J1 | Contact column for the COM pins at X = 3.696 (the board's centre line). Coil tail row at Y = 1.200, contact rows 1–6 at Y = 1.750, 1.860, 1.960, 2.070, 2.170, 2.280 (§2.4 gives every pin). The coil end faces the bottom edge |
| Pole rows of test points | — | P1 and P4 at Y = 1.500, P2 and P5 at 2.100, P3 and P6 at 2.700 |
| Test point columns, P1–P3 (left) | — | COM S X = 3.046, COM F 2.746, NC S 2.446, NC F 2.146, NO S 1.846, NO F 1.546 |
| Test point columns, P4–P6 (right) | — | COM S X = 4.346, COM F 4.646, NC S 4.946, NC F 5.246, NO S 5.546, NO F 5.846 |
| Coil + test point (orange) | TP COIL+ | 3.471, 0.750 (below socket pin 1) |
| Coil − test point (black) | TP COIL− | 3.921, 0.750 (below socket pin 4) |
| ZERO test points (white), F S S F | TP ZF1, ZS1, ZS2, ZF2 | 5.600, 5.900, 6.200, 6.500, all at Y = 0.800 |
| Sense post, red 3770-2 (SENSE HI) | J2 | 1.000, 3.700 |
| Sense post, black 3770-0 (SENSE LO) | J3 | 1.750, 3.700 |
| Box screw holes | H1–H6 | 0.192, 0.187 / 3.696, 0.187 / 7.200, 0.187 / 0.192, 4.518 / 3.696, 4.518 / 7.200, 4.518 |
| Relay stud holes (under the socket) | H7, H8 | 3.519, 1.471 / 3.873, 1.471 |

- The socket body is 1.390 × 0.750 in, centred on the COM column, with its coil end 0.150 in below the coil tail
  row: X 3.321–4.071, Y 1.050–2.440 (TE's drawing: the coil tails are centred in the 0.235 in coil block, behind a
  0.032 in lip).
- Keep test points and other parts out of the socket area, X 3.196–4.196, Y 0.950–2.600: the body plus room for the
  optional hold-down spring.
- Test points are at least 0.300 in apart centre to centre, so two minigrabbers fit side by side. The layout above
  keeps to that; keep to it if anything moves.
- Everything keeps out of the box's rim and screw bosses (§2.4, *Enclosure*). The nearest parts to a screw hole are
  the coil test points, 0.61 in from H2, and the ZERO pour, 0.66 in from H3.
- The AZ420 uses the bottom row on each side: P1 (its pins 5–7) and P4 (its pins 8–10, on socket pins 14–16).

### 2.3 Netlist

Pin numbers are the 27E630 positions, which follow the R10 6-pole terminal numbering (§3.5). Each contact pin has
two test points, S (sense) and F (force), joined only at that pin's pad (§2.5).

| Socket pin | Signal | S test point | F test point | Colour |
|---|---|---|---|---|
| 6 | P1 COM | COM1-S | COM1-F | red (5010) |
| 5 | P1 NC | NC1-S | NC1-F | yellow (5014) |
| 7 | P1 NO | NO1-S | NO1-F | white (5012) |
| 9 / 8 / 10 | P2 COM / NC / NO | COM2-S / NC2-S / NO2-S | COM2-F / NC2-F / NO2-F | red / yellow / white |
| 12 / 11 / 13 | P3 COM / NC / NO | COM3-S / NC3-S / NO3-S | COM3-F / NC3-F / NO3-F | red / yellow / white |
| 15 / 14 / 16 | P4 COM / NC / NO (also the AZ420's pins 9 / 8 / 10) | COM4-S / NC4-S / NO4-S | COM4-F / NC4-F / NO4-F | red / yellow / white |
| 18 / 17 / 19 | P5 COM / NC / NO | COM5-S / NC5-S / NO5-S | COM5-F / NC5-F / NO5-F | red / yellow / white |
| 21 / 20 / 22 | P6 COM / NC / NO | COM6-S / NC6-S / NO6-S | COM6-F / NC6-F / NO6-F | red / yellow / white |
| 1 | Coil + | COIL+ (one test point) | — | orange (5013) |
| 4 | Coil − | COIL− (one test point) | — | black (5011) |
| 2, 3 | Not used | Pads only, no connection | — | — |
| — | ZERO bar | ZS1, ZS2 | ZF1, ZF2 | white (5012), joined by the ZERO pour (§2.6) |
| — | Sense posts | J2, J3: not connected to anything on the board | — | 3770 red / black |

That's 42 test points: 12 red, 12 yellow, 16 white, 1 orange and 1 black. Coil polarity isn't marked on the relays;
"+" is only a label for the DP832's positive lead.

### 2.4 Footprints and holes

**Socket J1, TE 27E630** (TE "Sockets & Accessories, R10 Relays", 10-2012, p. 162, PC socket with in-line terminals):

- 22 plated holes, 0.058 in (1.47 mm) finished, from TE's 0.056 +0.004 / −0.000 in. Round pads 0.075 in (1.9 mm).
  The tails are 0.180 in long, so they come through a 2.0 mm board.
- Contact tails in three columns 0.200 in apart, in six rows at 0, 0.110, 0.210, 0.320, 0.420 and 0.530 in from row
  1 (not a 0.1 in grid). Coil tails in a row of four at 0.150 in pitch, 0.550 in below row 1.
- Pin positions, component side, as offsets from the COM column (X) and from contact row 1 (Y):

  | Row | Y offset | X −0.200 | X 0 | X +0.200 |
  |---|---|---|---|---|
  | 6 | +0.530 | 13 | 12 | 22 |
  | 5 | +0.420 | 11 | 21 | 20 |
  | 4 | +0.320 | 10 | 9 | 19 |
  | 3 | +0.210 | 8 | 18 | 17 |
  | 2 | +0.110 | 7 | 6 | 16 |
  | 1 | 0 | 5 | 15 | 14 |
  | Coil | −0.550 | 1 at −0.225, 2 at −0.075 | | 3 at +0.075, 4 at +0.225 |

  This is the R10 and AZ420 terminal drawings (bottom views, §3.5) mirrored for the component side. TE's socket
  drawing doesn't number its tails, so confirm the numbering against a real 27E630 before ordering boards (§5).
  *Check pin map* checks the finished board.
- **Relay stud holes H7 and H8:** non-plated, 0.125 in (3.2 mm), 0.271 in above the coil row and 0.177 in either
  side of the COM column (§2.2). On its terminal face an R10 has a 0.091 in locating nib on one side and, on
  stud-mount versions (TE "Type E1"), a 3-48 threaded stud on the other, 0.406 in from the coil end; the coil
  terminals are 0.135 in from that end (TE R10 datasheet p. 4). The socket has an opening under each: a 0.120 in hole
  for the nib and a square clearance hole "for relay mounting stud & ground spring" (TE socket drawing). The stud's
  length isn't published, so both holes are drilled whether or not it reaches the board: the relay seats either
  way. No copper within 0.050 in of either hole, on both layers.

**Test points, Keystone 5010–5014** (Keystone catalogue p. 62, "Multipurpose"):

- One plated hole, 0.063 in (1.6 mm) finished; round pad 0.110 in (2.8 mm). The split terminal snaps into the
  hole and is soldered.
- Nylon body 0.125 in (3.2 mm) diameter × 0.120 in high; the loop's top is 0.320 in (8.1 mm) above the board and
  the legs reach about 0.125 in below it.

**Sense posts J2 and J3, Pomona 3770** (Pomona "Model 3750, 3760 & 3770 Standard Binding Post", rev. 101):

- A non-plated D-shaped cut-out: a 0.375 in (9.53 mm) circle with one flat, 0.350 in (8.89 mm) from the flat to
  the far side of the circle. The flat is parallel to the top edge, on the side nearer it, 0.1625 in (4.13 mm) from
  the post's centre. The flat stops the post turning when its nut is tightened on a spade lug.
- No copper within 0.100 in of the cut-out. The post connects to nothing on the board.
- Panel thickness 0.070–0.250 in (1.78–6.35 mm), hence the 2.0 mm board. Held by a ¼ in #8-32 hex nut and
  lockwasher underneath. The thumb nut is 0.44 in (11.2 mm) across; the 0.750 in spacing leaves room for a hand to
  tighten a spade lug.
- The stud reaches 0.80 in (20.3 mm) below the mounting face, about 0.72 in below the board. The box is 2.0 in deep
  inside, so it clears easily.

**Enclosure: Hammond 1590D, item 18.** The board takes the place of the box's lid. Dimensions are from Hammond's
1590D drawing and its STEP model (hammfg.com, `1590D.stp`), measured on the box's top face, where the board sits:

- Outline: the box rim's, 187.75 × 119.50 mm (7.392 × 4.705 in) with 6.0 mm (0.236 in) corner radii, so the board
  is flush with the box all round. Hammond's own lid is 0.25 mm shorter (187.50 mm); either fits.
- The board sits flat on the rim and on the tops of the six screw bosses, which are all at the same height. It has
  no lip: the screws locate it.
- Screw holes H1–H6 (§2.2): non-plated, 0.157 in (4.0 mm). From the board's centre they're at ±89.00 mm in X and
  ±55.00 mm in Y, plus two at X = 0, Y ±55.00 mm: a 178.00 × 110.00 mm (7.008 × 4.331 in) pattern, four at the
  corners and two at the middle of the long edges.
- **Screws: six 6-32 UNC × 3/8 in pan-head (item 19), not the box's own.** Hammond's cover screws are 6-32 × ½ in
  flat-head, made for the lid's 4.0 mm flange and its countersunk holes; a 2.0 mm board can't take the countersink.
  Each boss has a plain Ø4.0 mm counterbore 3.0 mm deep, then the 6-32 thread. A 3/8 in screw through the 2.0 mm
  board engages about 4.5 mm of thread (5–6 turns). That's within the depth Hammond's own screw reaches (8.7 mm
  below the rim); a ½ in screw would go 2 mm past it and could bottom out. Tighten to no more than Hammond's
  50–55 cN·m (about 4.5 lbf·in).
- Bottom side, rim: the rim is 2.25 mm (0.089 in) wide, from 187.75 × 119.50 mm outside to 183.25 × 115.00 mm
  inside. No copper (tracks, pads or pour) and no protruding parts within 0.200 in (5.1 mm) of the board edge: the
  rim plus margin. Bare copper or solder must never touch the aluminium.
- Bottom side, bosses: at the rim, each boss is a half-round lobe of 3.25 mm (0.128 in) radius around its screw
  hole, standing in from the wall. The walls and bosses have a 2° draft, so 20 mm down a boss reaches about
  0.7 mm further. No copper and no parts within 0.300 in (7.6 mm) of each hole's centre.
- Top side: no parts within 0.250 in (6.4 mm) of a hole's centre, so the pan heads (0.27 in across) and a
  screwdriver have room. Silkscreen may run up to the holes.
- Nothing under the board comes near the floor: the socket tails reach 0.18 in, the test point legs about 0.125 in
  and the 3770 studs and nuts 0.72 in, against 51.0 mm (2.008 in) inside depth.
- The box isn't connected to any net and needs no hole, gland or earth stud.

### 2.5 Routing

- **Kelvin connections.** From every contact pin's pad, run one trace to its S test point and a separate trace to
  its F test point. The two traces share nothing but that pad: no shared track, via or copper anywhere else, so the
  force current never flows in the sense trace.
- In a layout tool, give each S and F trace its own net (COM1-S, COM1-F and so on, as in §2.3) and join each pair
  only at its socket pad, with a net tie or the tool's equivalent. Otherwise the tool treats S and F as one net and
  may merge them. The same applies to the ZERO bar: ZS1, ZS2, ZF1 and ZF2 join only through the pour.
- No length matching is needed: everything between the socket pad and the test point is copper, so trace length
  adds no thermal EMF. The junctions that matter are at the socket tail and test point solder joints, and they
  cancel when the board is at an even temperature.
- Trace widths: 0.012 in (0.3 mm) or more for the contact traces (they carry at most 1 mA); 0.020 in (0.5 mm) for
  the two coil traces (about 90 mA).
- Keep the coil traces at least 0.100 in (2.5 mm) from any S trace. Where they must cross, cross at right angles on
  opposite layers.
- Vias are allowed in contact traces (they're copper too), but keep them out of the ZERO pour except for its
  stitching vias.
- **Inside the socket's pin field.** Pads in the same column are only 0.025–0.035 in apart (rows 0.100–0.110 in
  apart, 0.075 in pads), so no trace passes between them. Between columns there's a 0.125 in channel, enough for
  four traces at 0.012 / 0.012 in on each layer.
  - The outer columns (NC and NO pins) face their own pole rows: their traces run straight out sideways.
  - The middle column (COM pins) goes to the nearest side: P1–P3 COM (pins 6, 9, 12) to the left, P4–P6 COM (pins
    15, 18, 21) to the right. Each COM trace runs along its channel and leaves the pin field at the end: P3 and P6
    COM (pins 12 and 21, row 6 and row 5) upwards, past row 6; P1, P2, P4 and P5 COM downwards, past row 1, then
    out to their rows between row 1 and the coil row, clear of the stud holes. That's at most four traces in any
    channel.
  - Pins 2 and 3 get pads but no traces.

### 2.6 ZERO bar

The ZERO bar is copper on the board, not a separate wire:

- The four white ZERO test points in a straight row, in the order F, S, S, F, with the two S posts 0.300 in apart
  (§2.2 places them).
- Joined by a solid copper pour 0.500 in wide, from 0.150 in beyond ZF1 to 0.150 in beyond ZF2 (X 5.450–6.650,
  Y 0.550–1.050), on both layers, stitched with vias every 0.100 in or so. The test point pads join the pour
  solidly, with no thermal reliefs.
- It connects to nothing else, and sits towards the bottom-right corner, away from the coil test points and anything
  that warms up, and clear of the box rim and the H3 boss.
- With 1 oz copper on both layers, the pour between the S posts reads about 0.15 mΩ. The bar's resistance doesn't
  affect the offset the lead zero measures: the ±1 mA reading only checks that the clips are on the right posts, and
  the app warns over 1 mΩ.

### 2.7 Silkscreen

- Each pole row's name (P1…P6) at its outer end. "COM", "NC" and "NO" over each pair, and "S" / "F" over each
  test point, above the top rows (P3 and P6) on each side.
- Each test point's socket pin number beside it (the app's prompts give pin numbers, and an AZ431's poles 1–4
  aren't on rows P1–P4).
- "AZ420 8 / 9 / 10" under the P4 NC / COM / NO test points (pins 14 / 15 / 16), and "AZ420: bottom rows" with an
  arrow at the coil end of the socket.
- The socket outline (X 3.321–4.071, Y 1.050–2.440) with pin 1 marked; "COIL +" and "COIL −"; "ZERO" and "F S S F" at the bar;
  "SENSE HI" and "SENSE LO" by J2 and J3, with "to 3458A HI / LO".
- Board name and revision, e.g. "RelaySorter5440 relay jig rev A", in a clear area such as the bottom-left
  (clear of H1).

### 2.8 Assembly notes for the board

- Wash off all flux after soldering. Flux residue causes leakage and thermal EMF at these levels.
- Seat a relay in the socket while soldering its tails: they float in the socket body (TE's caution on PC sockets).

### 2.9 Files to produce

- Gerber files (RS-274X or X2): top and bottom copper, top and bottom solder mask, top silkscreen, and the board
  outline (including the 3770 D cut-outs).
- Excellon drill files, with the plated holes (socket tails, test points, vias) and the non-plated holes (H1–H8)
  in separate files, and a drill table giving each finished size.
- An IPC-D-356 netlist so the fab can test for opens and shorts.
- A PDF of each layer and an assembly drawing showing where each test point colour goes (§2.3), for checking the
  layout against this section.

## 3. Bill of materials

Prices are DigiKey's, read from its product pages on 2026-12-05, in USD before tax and shipping. "Unit price" is
the price at the quantity listed (DigiKey's price breaks start at 10 for the test points), and §3.6 adds them up.
"Status" is **OK** when a current DigiKey listing was found, or **TBD** for the custom PCB, which is laid out but
not yet ordered. §5 lists what's still to do.

### 3.1 Sockets and hold-downs

| # | Qty | Part | Description | Where | Unit price | Line total | Status |
|---|---|---|---|---|---|---|---|
| 1 | 2 | TE / P&B **27E630** | R10 6-pole PCB socket, in-line, 0.180 in pins (1 fitted + 1 spare) | [DigiKey PB812-ND](https://www.digikey.com/en/products/detail/te-connectivity-potter-brumfield-relays/27E630/1095153). **Obsolete**: 349 in stock, not restocked | $8.77 | $17.54 | OK: buy while stocked |
| 2 | 1 | TE / P&B **20C251** | Hold-down spring, 6-pole R10. **Optional**: holds the R10 and AZ431, not the AZ420 | [DigiKey PB789-ND](https://www.digikey.com/en/products/detail/te-connectivity-potter-brumfield-relays/20C251/1015436). **Obsolete**: 188 in stock, not restocked | $1.27 | $1.27 | OK: optional |

### 3.2 Boards and posts

Post counts: the board has 12 red, 12 yellow, 16 white (12 NO + 4 ZERO), 1 orange and 1 black test points, plus
one red and one black 3770 sense post. The quantities below include a few spare test points.

| # | Qty | Part | Description | Where | Unit price | Line total | Status |
|---|---|---|---|---|---|---|---|
| 3 | 1 | Custom PCB | 6-pole jig board and faceplate of the 1590D box (item 18), 7.392 × 4.705 in, 2 layers, 2.0 mm, to the specification in §2. Tests all three relay types. One is fitted; most fabs make 3–5 minimum, so the rest are spares | PCB fab (PCBWay assumed); design in [hardware/RelaySorterJig](../hardware/RelaySorterJig/README.md) | — | — | **TBD** |
| 4 | 15 | Keystone **5010** | PC test point, multipurpose, **red** (COM) | [DigiKey 36-5010-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5010/255332) | $0.215 | $3.23 | OK |
| 5 | 15 | Keystone **5014** | PC test point, multipurpose, **yellow** (NC) | [DigiKey 36-5014-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5014/255336) | $0.263 | $3.95 | OK |
| 6 | 20 | Keystone **5012** | PC test point, multipurpose, **white** (NO, ZERO) | [DigiKey 36-5012-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5012/255334) | $0.263 | $5.26 | OK |
| 7 | 2 | Keystone **5013** | PC test point, multipurpose, **orange** (coil +) | [DigiKey 36-5013-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5013/255335) | $0.35 | $0.70 | OK |
| 8 | 2 | Keystone **5011** | PC test point, multipurpose, **black** (coil −) | [DigiKey 36-5011-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5011/255333) | $0.28 | $0.56 | OK |
| 9 | 1 | Pomona **3770-2** | Low-thermal binding post, gold-plated tellurium copper, **red**: SENSE HI | [DigiKey 501-1699-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3770-2/736561) | $16.37 | $16.37 | OK |
| 10 | 1 | Pomona **3770-0** | Low-thermal binding post, gold-plated tellurium copper, **black**: SENSE LO | [DigiKey 501-1612-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3770-0/736559) | $16.37 | $16.37 | OK |

Keystone 5000-series test points: phosphor-bronze loop, silver plated, 0.063 in (1.6 mm) mounting hole.

### 3.3 Leads

| # | Qty | Part | Description | Where | Unit price | Line total | Status |
|---|---|---|---|---|---|---|---|
| 11 | 1 | Pomona **3782-36-2** | Minigrabber to stacking banana, 36 in, **red**: 2401 HI (force) | [DigiKey 501-1059-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3782-36-2/603367) | $12.14 | $12.14 | OK |
| 12 | 1 | Pomona **3782-36-0** | Same, **black**: 2401 LO (force) | [DigiKey 501-1058-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3782-36-0/603366) | $12.14 | $12.14 | OK |
| 13 | 1 | Pomona **3782-36-4** | Same, **yellow**: sense HI, from the red 3770 post to the S posts | [DigiKey 501-1397-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3782-36-4/686069) | $12.14 | $12.14 | OK |
| 14 | 1 | Pomona **3782-36-6** | Same, **blue**: sense LO, from the black 3770 post to the S posts | [DigiKey 501-1436-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3782-36-6/686071) | $12.14 | $12.14 | OK |
| 15 | 2 | Pomona **3782-36-5** | Same, **green**: DP832 to coil (mark one +) | [DigiKey 501-1398-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3782-36-5/686070) | $12.14 | $24.28 | OK |
| 16 | 1 | Pomona **5295-36-2** | Low-thermal patch cord, gold-plated tellurium-copper banana to gold-plated copper spade lug, 12 AWG copper, 36 in, **red**: 3458A HI to the red 3770 post | [DigiKey 501-2142-ND](https://www.digikey.com/en/products/detail/pomona-electronics/5295-36-2/737244) | $33.98 | $33.98 | OK |
| 17 | 1 | Pomona **5295-36-0** | Same, **black**: 3458A LO to the black 3770 post | [DigiKey 501-2141-ND](https://www.digikey.com/en/products/detail/pomona-electronics/5295-36-0/737243) | $33.98 | $33.98 | OK |

Items 16 and 17 connect the 3458A to the jig: the banana end goes in the meter's HI or LO terminal, and the spade
lug clamps under the 3770 post's nut (§1, *Sense path to the 3458A*).

Alternative to items 11–14: the Keithley 5806 Kelvin clip lead set (one clip carries force and sense) is about $550.
It would halve the number of clips moved, but its ½ in jaws are large for 0.3 in post spacing. Not recommended
for this jig.

### 3.4 Mechanical

| # | Qty | Part | Description | Where | Unit price | Line total | Status |
|---|---|---|---|---|---|---|---|
| 18 | 1 | Hammond **1590D** | Die-cast aluminium box, 7.39 × 4.70 × 2.20 in, natural finish. The PCB (item 3) replaces its lid. Its own flat-head cover screws suit only its lid; the board uses item 19 (§2.4). The black 1590DBK ($34.14 at DigiKey) fits the same way | [DigiKey HM154-ND](https://www.digikey.com/en/products/detail/hammond-manufacturing/1590D/131021) | $28.19 | $28.19 | OK |
| 19 | 10 | Keystone **9904** | 6-32 × 3/8 in pan-head Phillips machine screw, stainless: holds the board on the box (6 used, 4 spare) | [DigiKey 36-9904-ND](https://www.digikey.com/en/products/detail/keystone-electronics/9904/317325) | $0.164 | $1.64 | OK |

### 3.5 Relay pin-outs

From the terminal drawings in the TE R10 datasheet (rev. 02-2017, p. 4) and the American Zettler AZ420-series
datasheet (1/28/14, p. 7). Both drawings are viewed toward the terminals (bottom view) and number the terminals the
same way. The pole numbers P1…P6 are this jig's labels, not the makers'.

| Pole | COM | NC | NO |
|---|---|---|---|
| P1 | 6 | 5 | 7 |
| P2 | 9 | 8 | 10 |
| P3 | 12 | 11 | 13 |
| P4 | 15 | 14 | 16 |
| P5 | 18 | 17 | 19 |
| P6 | 21 | 20 | 22 |

- **Coil:** pins 1 and 4. Pins 2 and 3 are not connected on DC-coil parts. Neither datasheet marks coil polarity,
  but a Fluke special part could have a suppression diode, so check for one with the DMM's diode test before
  applying power.
- **R10-E-5874-1 (6 Form C):** P1–P6.
- **AZ-420-12-203 (2 Form C):** pins 1, 4 and 5–10; its two poles are on the jig's P1 and P4 rows. Physically the 2-pole layout is the first two rows
  of the 6-pole one, but numbered differently: row 1 is 8, 9, 5 and row 2 is 10, 6, 7, where the 6-pole has 14,
  15, 5 and 16, 6, 7. In the jig's 6-pole socket the AZ420's pins 8, 9 and 10 are therefore on socket positions 14,
  15 and 16.
- **AZ431-E-5551-2 (4 Form C):** Zettler's AZ431 is the 6-pole frame, and Fluke's part number says 4 Form C, so two
  positions are empty. Which two isn't published. The 5440B schematic doesn't say either: it names K1's poles A–D,
  not its pins (Fig. 7-5a sheet 1). `relays.json` lists all six positions as `framePins`, and the app's *Check pin
  map* finds the four fitted ones on the first relay and saves them.
- NC is the contact the blade rests on in the drawing (coil off). *Check pin map* confirms this, and the coil pins,
  on a real relay of each type (TEST-PROCESS §5.5).

### 3.6 Cost

DigiKey prices on 2026-12-05 for the quantities above, before tax and shipping:

| Group | Items | Total |
|---|---|---|
| Sockets (1 fitted + 1 spare) and hold-down spring | 1, 2 | $18.81 |
| Board posts: test points and 3770 sense posts | 4–10 | $46.44 |
| Leads and patch cords | 11–17 | $140.80 |
| Enclosure (Hammond 1590D) and its screws | 18, 19 | $29.83 |
| **DigiKey order** | | **$235.88** |

This is everything needed from scratch, apart from the custom PCB (item 3) and the instruments themselves. Without the optional spring the order is $1.27 less.

## 4. Assembly

This assumes the custom PCB (item 3, [hardware/RelaySorterJig](../hardware/RelaySorterJig/README.md)).

1. **Fit the socket** flat to the board. The tails float, so seat a relay in the socket while soldering, then
   remove it (TE's caution on PC sockets).
2. **Fit the posts** in their colours (§1) and solder them. Fit the two 3770 sense posts, with their nuts and
   lockwashers underneath, while the underside is still open.
3. **Clean** the flux off with isopropyl alcohol and let the board dry fully. Flux residue causes leakage and
   thermal EMF.
4. **Fit the board to the box.** Put the 1590D's own lid and its flat-head screws aside, set the board on the box
   component side up, and fit six 6-32 × 3/8 in pan-head screws (item 19). Snug them; don't overtighten into the
   FR-4.
5. **Check the jig**, in this order:
    1. *Check pin map* with a sacrificial relay of each type (TEST-PROCESS §5.5): every pole OK, and the coil found on
       its pins.
    2. Lead zero: offset under 2 µV, bar reading about 0.15 mΩ (well under the app's 1 mΩ warning).
    3. Jig qualification (TEST-PROCESS §5.4): two Quick runs with a reseat in between agree within about 1 mΩ.

## 5. Still to do

1. **Custom PCB** (item 3): the layout is done ([hardware/RelaySorterJig](../hardware/RelaySorterJig/README.md)). Run
   DRC in KiCad, generate the fabrication files and order it. Before ordering, check on a real 27E630 which tail is which pin, and plug a real AZ420 into it: it should
   seat at the coil end, with its pins 8, 9 and 10 on socket positions 14, 15 and 16. If it doesn't fit, add a
   27E342 2-pole socket to the board for the AZ420. (The relay's mounting stud needs no check: the board has holes
   for it either way, §2.4.)

## 6. DigiKey BOM

Every part in §3 that DigiKey sells, ready to upload to a DigiKey list
([digikey.com/en/mylists](https://www.digikey.com/en/mylists/)). The same list is in
**[digikey-bom.csv](digikey-bom.csv)**: download it and upload it as it is. This table and the file are kept identical;
`python tools/check_digikey_bom.py` checks that they match.

Not included: the custom PCB (item 3).
Every row has its DigiKey part number, checked on DigiKey's product pages on 2026-12-05; the cost is in §3.6.
Item 2, the hold-down spring, is optional (§3.1): remove it from the list after uploading if you don't want it.

| Customer Reference | Quantity | Digi-Key Part Number | Manufacturer Part Number | Manufacturer | Description |
|---|---|---|---|---|---|
| Item 1 | 2 | PB812-ND | 27E630 | TE Connectivity Potter & Brumfield Relays | R10 6-pole PCB socket, in-line (1 fitted + 1 spare) |
| Item 2 | 1 | PB789-ND | 20C251 | TE Connectivity Potter & Brumfield Relays | Hold-down spring, 6-pole R10 (optional) |
| Item 4 | 15 | 36-5010-ND | 5010 | Keystone Electronics | Test point, red (COM) |
| Item 5 | 15 | 36-5014-ND | 5014 | Keystone Electronics | Test point, yellow (NC) |
| Item 6 | 20 | 36-5012-ND | 5012 | Keystone Electronics | Test point, white (NO, ZERO) |
| Item 7 | 2 | 36-5013-ND | 5013 | Keystone Electronics | Test point, orange (coil +) |
| Item 8 | 2 | 36-5011-ND | 5011 | Keystone Electronics | Test point, black (coil -) |
| Item 9 | 1 | 501-1699-ND | 3770-2 | Pomona Electronics | Binding post, low thermal EMF, gold-plated tellurium copper, red (SENSE HI) |
| Item 10 | 1 | 501-1612-ND | 3770-0 | Pomona Electronics | Binding post, low thermal EMF, gold-plated tellurium copper, black (SENSE LO) |
| Item 11 | 1 | 501-1059-ND | 3782-36-2 | Pomona Electronics | Minigrabber to banana lead, 36 in, red (2401 HI force) |
| Item 12 | 1 | 501-1058-ND | 3782-36-0 | Pomona Electronics | Minigrabber to banana lead, 36 in, black (2401 LO force) |
| Item 13 | 1 | 501-1397-ND | 3782-36-4 | Pomona Electronics | Minigrabber to banana lead, 36 in, yellow (sense HI) |
| Item 14 | 1 | 501-1436-ND | 3782-36-6 | Pomona Electronics | Minigrabber to banana lead, 36 in, blue (sense LO) |
| Item 15 | 2 | 501-1398-ND | 3782-36-5 | Pomona Electronics | Minigrabber to banana lead, 36 in, green (coil) |
| Item 16 | 1 | 501-2142-ND | 5295-36-2 | Pomona Electronics | Low thermal EMF patch cord, banana to spade lug, 36 in, red (3458A HI) |
| Item 17 | 1 | 501-2141-ND | 5295-36-0 | Pomona Electronics | Low thermal EMF patch cord, banana to spade lug, 36 in, black (3458A LO) |
| Item 18 | 1 | HM154-ND | 1590D | Hammond Manufacturing | Die-cast aluminium box, 7.4 x 4.7 x 2.2 in; the jig PCB is its lid |
| Item 19 | 10 | 36-9904-ND | 9904 | Keystone Electronics | Screw, 6-32 x 3/8 in, pan head Phillips, stainless (board to box; 6 used) |
