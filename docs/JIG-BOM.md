# Relay test jig: design, assembly and bill of materials

The jig holds one relay at a time and brings every relay pin out to a pair of posts: **F** (force) and **S** (sense).
Each pair is joined only at the socket pin's pad, so the 3458A measures the contact and the socket pin, and nothing
of the clips or wiring. It also carries the coil posts and a copper **ZERO** bar for the lead zero.

Two boards cover the socketed relays:

| Board | Socket | Relays tested | 5440B positions |
|---|---|---|---|
| 6-pole | TE 27E630 + 20C251 hold-down | P&B R10-E-5874-1 (6 Form C), Zettler AZ431-E-5551-2 | 16 + 5 |
| 2-pole | TE 27E342 + 20C249 hold-down | Zettler AZ-420-12-203 (2 Form C) | 4 |

The AZ431 fits the same 6-pole socket as the R10: Fluke fits both in the same 27E348 6-pole socket, and the two
makers use the same mounting geometry. **Their terminal numbering differs**, so check the pole mapping for each type
with Probe mode before trusting a prompt.

See [TEST-PROCESS.md](TEST-PROCESS.md) for how the jig is used, and `hookups/03-jig-and-zero.png` for the layout.

![Jig and lead zero](hookups/03-jig-and-zero.png)

---

## 1. Design notes

- **Kelvin posts.** Every socket pin goes to two Keystone 5000-series test points, one for S and one for F, each
  with its own short link soldered to the pin's pad. Current through the F link doesn't flow in the S link.
- **Colour by function.** COM posts are red, NC yellow, NO white, coil + orange, coil − black. The ZERO posts are
  white, the same type as the contact posts, so the lead zero sees the same metal junctions as a real reading.
- **Same metals in each pair.** Both posts of a pair, and both links, are identical, so their junctions cancel when the
  board is isothermal. Use bare copper links, keep the board away from airflow, and don't hold the board while
  measuring.
- **Socket.** The R10 sockets have tin-plated spring-brass contacts. That's a known weak point at dry-circuit
  level, and it's inside the measured loop. It's the same socket type the 5440B uses, and the jig qualification step
  (TEST-PROCESS §5.4) checks that it isn't adding variation. Fit a fresh socket when a qualification fails.
- **Clips.** Pomona 3782 minigrabbers have gold-plated beryllium-copper contacts. The banana ends are nickel-plated
  brass; that junction sits at the instrument terminals and is captured by the lead zero.
- **Coil.** The coil isn't in the measurement path. Use plain posts and leads, and keep the coil wiring away from the
  sense links.

## 2. Board layout (6-pole; the 2-pole is the same with two poles)

- Socket in the middle of a 4 × 5 in board.
- COM posts on the left, one row per pole: S nearer the socket, F outside it.
- NC and NO posts on the right, one row per pole: NC S, NC F, then NO S, NO F.
- Post pitch at least 0.3 in, so two minigrabbers fit side by side.
- Coil posts under the socket. ZERO bar in a corner, away from the coil posts.
- Label each row (P1…P6) and each column (S, F).

## 3. Bill of materials

Prices are single-unit prices seen when this was written and are only a guide. "Status" is **OK** when a current
distributor listing was found, or **TBC** when the part still needs sourcing or a decision. Every TBC item is listed
again in §5.

### 3.1 Sockets and hold-downs

| # | Qty | Part | Description | Where | Approx. | Status |
|---|---|---|---|---|---|---|
| 1 | 2 | TE / P&B **27E630** | R10 6-pole PCB socket, in-line, 0.180 in pins (1 fitted + 1 spare) | [DigiKey PB812-ND](https://www.digikey.com/en/products/detail/te-connectivity-potter-brumfield-relays/27E630/1095153) (listed obsolete); Mouser 655-27E630 (16 in stock when checked) | $8.68 | **OK, but last-time stock**: buy now |
| 2 | 2 | TE / P&B **27E342** | R10 2-pole PCB socket, in-line, 0.180 in pins (1 fitted + 1 spare) | [DigiKey PB809-ND](https://www.digikey.com/product-detail/en/te-connectivity-potter-brumfield-relays/27E342/PB809-ND/1095150), [Newark 94F1893](https://www.newark.com/potter-brumfield-te-connectivity/27e342/relay-socket/dp/94F1893) | ~$2.60 | OK |
| 3 | 2 | TE / P&B **20C251** | Hold-down spring, 6-pole R10 | Newark 57F3408 ([R10 hold-down list](https://www.newark.com/c/switches-relays/relays/relay-accessories/relay-socket-hold-down-clips?for-use-with=te-connectivity-r10-series-relays)); also listed by DigiKey | ~$1.30 | OK |
| 4 | 2 | TE / P&B **20C249** | Hold-down spring, 2-pole R10 | [Newark 57F3406](https://www.newark.com/potter-brumfield-te-connectivity/20c249/relay-socket-hold-down-clip/dp/57F3406), DigiKey PB136-ND, Mouser 655-20C249 | ~$0.90 | OK |

### 3.2 Boards and posts

Post counts: the 6-pole board has 12 red, 12 yellow, 16 white (12 NO + 4 ZERO), 1 orange and 1 black. The 2-pole
board has 4 red, 4 yellow, 4 white, 1 orange and 1 black. The quantities below include spares.

| # | Qty | Part | Description | Where | Approx. | Status |
|---|---|---|---|---|---|---|
| 5 | 2 | Twin Industries **8000-45-LF** | 4 × 5 in FR4 prototype board, 0.1 in grid, plated through, gold over copper | [DigiKey 438-1051-ND](https://www.digikey.com/en/products/detail/twin-industries/8000-45-LF/726160) | ~$12 | OK |
| 6 | 20 | Keystone **5010** | PC test point, multipurpose, **red** (COM) | [DigiKey 36-5010-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5010/255332), [Newark 62W5144](https://www.newark.com/keystone/5010/test-point-pcb-through-hole/dp/62W5144) | $0.35 | OK |
| 7 | 20 | Keystone **5014** | PC test point, multipurpose, **yellow** (NC) | [Newark 62W5146](https://www.newark.com/keystone/5014/test-point-pcb-through-hole/dp/62W5146), DigiKey 36-5014-ND | $0.35 | OK |
| 8 | 25 | Keystone **5012** | PC test point, multipurpose, **white** (NO, ZERO) | [DigiKey 5012](https://www.digikey.com/en/products/detail/keystone-electronics/5012/255334) | $0.35 | OK |
| 9 | 4 | Keystone **5013** | PC test point, multipurpose, **orange** (coil +) | [Newark 62W5145](https://www.newark.com/keystone/5013/test-point-pcb-through-hole/dp/62W5145), Mouser 534-5013 | $0.35 | OK |
| 10 | 4 | Keystone **5011** | PC test point, multipurpose, **black** (coil −) | [DigiKey 36-5011-ND](https://www.digikey.com/en/products/detail/keystone-electronics/5011/255333) | $0.35 | OK |

Keystone 5000-series test points: phosphor-bronze loop, silver plated, 0.063 in (1.6 mm) mounting hole.

### 3.3 Wire and ZERO bar

| # | Qty | Part | Description | Where | Approx. | Status |
|---|---|---|---|---|---|---|
| 11 | 1 | Remington **22BCW25** | 22 AWG solid bare annealed copper, 25 ft: pad-to-post links | [DigiKey 2328-22BCW25-ND](https://www.digikey.com/en/products/detail/remington-industries/22BCW25/11615215) | — | OK |
| 12 | 1 | Remington **14BCW25** | 14 AWG solid bare annealed copper, 25 ft: ZERO bar | [DigiKey 2328-14BCW25-ND](https://www.digikey.com/en/products/detail/remington-industries/14BCW25/11611786) | — | OK |
| 13 | 1 | Remington **22PTFESTRWHI25** | 22 AWG PTFE hook-up wire, silver-plated copper, 25 ft: any link that must cross another, and the coil wiring | [DigiKey 2328-22PTFESTRWHI25-ND](https://www.digikey.com/en/products/detail/remington-industries/22PTFESTRWHI25/11614904) | — | OK |

### 3.4 Leads

| # | Qty | Part | Description | Where | Approx. | Status |
|---|---|---|---|---|---|---|
| 14 | 1 | Pomona **3782-36-2** | Minigrabber to stacking banana, 36 in, **red**: 2401 HI (force) | [Mouser 565-3782-36-2](https://www.mouser.com/ProductDetail/Pomona-Electronics/3782-36-2/?qs=eHVsXR0a3Ol%252bSSLoDfH80w%3D%3D) | ~$11 | OK |
| 15 | 1 | Pomona **3782-36-0** | Same, **black**: 2401 LO (force) | [Newark 10M4286](https://www.newark.com/pomona/3782-36-0/test-lead-black-914-4mm-60v-5a/dp/10M4286) | ~$11 | OK |
| 16 | 1 | Pomona **3782-36-4** | Same, **yellow**: 3458A HI (sense) | [DigiKey 501-1397-ND](https://www.digikey.com/en/products/detail/pomona-electronics/3782-36-4/686069) | ~$11 | OK |
| 17 | 1 | Pomona **3782-36-6** | Same, **blue**: 3458A LO (sense) | [Mouser 565-3782-36-6](https://www.mouser.com/ProductDetail/Pomona-Electronics/3782-36-6?qs=eHVsXR0a3OmCsPLD0j5YMw%3D%3D) | ~$11 | OK |
| 18 | 2 | Pomona **3782-36-5** | Same, **green**: DP832 to coil (mark one +) | Newark 10M4289 ([Pomona grabber-to-banana list](https://www.newark.com/c/test-measurement/test-leads-test-probes/grabber-to-banana-plug-test-leads/prl/results)) | ~$11 | OK |

Alternative to items 14–17: the Keithley 5806 Kelvin clip lead set (one clip carries force and sense) is about $550
([Mouser 795-5806](https://www.mouser.com/ProductDetail/Keithley-Instruments-Inc/5806?qs=VvKc6yKZW1tbYttJoikLyQ%3D%3D)).
It would halve the number of clips moved, but its ½ in jaws are large for 0.3 in post spacing. Not recommended
for this jig.

### 3.5 Mechanical

| # | Qty | Part | Description | Where | Approx. | Status |
|---|---|---|---|---|---|---|
| 19 | 8 | Keystone **2203** | Hex standoff, #4-40, aluminium, ½ in, female-female (4 per board) | [DigiKey 36-2203-ND](https://digikey.com/product-detail/en/2203/2203K-ND/82512) | ~$0.50 | OK |
| 20 | 8 | Keystone **9900** | #4-40 × ¼ in pan-head Phillips machine screw, stainless | [DigiKey 36-9900-ND](https://www.digikey.com/en/products/detail/keystone-electronics/9900/317321) | $0.11 | OK |
| 21 | 1 | — | 1/16 in (1.6 mm) drill bit for the test-point holes, plus whatever size the socket pins need | Local / tool supplier | — | **TBC** |
| 22 | 2 | — | Post labels: row (P1…P6) and column (S, F) for each board | Label tape, or a 3D-printed overlay | — | **TBC** |
| 23 | 1 | — | Base plate or enclosure lid to keep air off the board (optional) | — | — | **TBC** |

### 3.6 Information still needed

| # | Item | Why | Status |
|---|---|---|---|
| 24 | Pin-out of each relay type (R10-E-5874-1, AZ431-E-5551-2, AZ-420-12-203): which socket pins are COM/NC/NO per pole, and the coil | To wire and label the posts. Fill in `relays.json` so the prompts show pin numbers. The R10 and AZ numbering differ | **TBC** |
| 25 | 27E630 / 27E342 PC-tail size and hole pattern | The board's 0.037 in holes are probably too small for the socket tails; the holes need drilling to suit | **TBC** |
| 26 | A4 K11 reed relay (Fluke 424408) fixture | No socket is listed for it in the A4 parts list, so it may be soldered in. Test it only if it comes out, with clips directly on its pins | **TBC** |
| 27 | Copper spade lugs for the 3458A sense leads (optional) | Replaces the nickel-plated banana at the 3458A terminals with a copper-to-copper joint. The lead zero already captures that offset | **TBC (optional)** |

## 4. Assembly

1. **Confirm the pin-out** for each relay type (item 24) and draw the post map for each board.
2. **Drill.** Open the socket-tail holes to suit the tails (item 25). Open the test-point holes to 1/16 in. Space
   the posts at least 0.3 in apart.
3. **Fit the socket** flat to the board and solder the tails.
4. **Fit the posts** and solder them.
5. **Kelvin links.** For each socket tail, run one 22 AWG bare-copper link from the tail's pad to its **S** post and
   a separate link from the same pad to its **F** post. Join them only at the pad. Keep the links short and equal
   in length, and use PTFE wire wherever a link has to cross another.
6. **Coil.** Wire the coil tails to the orange (+) and black (−) posts with PTFE wire, routed away from the contact links.
7. **ZERO bar.** Form a straight length of 14 AWG bare copper and solder it across the pads of the four white ZERO posts.
8. **Clean** the flux off with isopropyl alcohol and let the board dry fully. Flux residue causes leakage and
   thermal EMF.
9. **Fit the standoffs** and the labels.
10. **Check the jig**, in this order:
    1. Probe mode on every pole of a sacrificial relay: each COM–NC pair reads CLOSED with the coil off and OPEN
       with it on, and each COM–NO pair the opposite way.
    2. Lead zero: offset under 2 µV, bar reading a few µΩ.
    3. Jig qualification (TEST-PROCESS §5.4): two Quick runs with a reseat in between agree within about 1 mΩ.

## 5. TBC list: items still to source or decide

1. **Drill bits** (item 21): 1/16 in (1.6 mm) for the test points, and a size to suit the 27E630 / 27E342 tails
   once item 25 is known.
2. **Post labels** (item 22): label tape or a printed overlay with P1…P6 rows and S/F columns, for both boards.
3. **Base plate or enclosure** (item 23, optional): something to keep air movement off the board.
4. **Relay pin-outs** (item 24): COM/NC/NO per pole and the coil pins, for R10-E-5874-1, AZ431-E-5551-2 and
   AZ-420-12-203. Take them from the datasheets or by continuity, then add them to `relays.json`.
5. **Socket tail size and hole pattern** (item 25) for the 27E630 and 27E342, from TE's drawing or by measuring
   the parts when they arrive.
6. **A4 K11 reed relay** (item 26): check whether it's socketed or soldered, and decide whether to test it.
7. **Copper spade lugs for the 3458A sense leads** (item 27, optional).
8. **27E630 stock:** DigiKey lists it as obsolete and Mouser had 16 when checked. Buy both sockets now. If they're
   gone, the alternatives are another R10 6-pole PCB socket from TE's list (27E271 staggered, 27E340/27E635 with
   ground strip; not checked for stock), or a spare socket salvaged from the donor 5440.
