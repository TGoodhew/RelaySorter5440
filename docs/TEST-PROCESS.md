# Fluke 5440 relay test process

How to test every relay from the 5440B and the donor 5440 out of circuit, rank them, and pick one working set for
the 5440B. This document covers the bench work. The app (`RelaySorter5440`) drives the instruments, tells you
where each lead goes, and records everything.

The jig is described in [JIG-BOM.md](JIG-BOM.md). The app's options are covered in the [README](../README.md).

---

## 1. What is measured, and why

Each contact is measured the way the 5440B uses it: at **dry-circuit** level, **4-wire**, and with **resistance and
thermal EMF separated**.

| Quantity | How | Why it matters in a 5440B |
|---|---|---|
| Contact resistance | Keithley 2401 forces +1 mA, then −1 mA. The 3458A reads the voltage across the contact. R = (V₊ − V₋) / (I₊ − I₋) | Most 5440B contacts carry sense or divider currents of microamps to milliamps, so a contact film shows up as offset or noise |
| Thermal EMF | (V₊ + V₋) / 2, minus the lead zero, with the coil hot | A few µV at a contact is a few ppm on the 1 V range |
| Repeatability | 20 fresh closures per contact; the worst one counts | A filmed contact is usually fine most of the time and bad occasionally |
| Pull-in / drop-out | Coil voltage ramped in 50 mV steps | A weak spring or magnet pulls in late |

The 2401's compliance is 20 mV, so a contact never sees more than 20 mV open-circuit or 1 mA closed. That level
won't punch through a film the way the 3458A's own ohms ranges would. **That's why the as-found readings must come
before anything else touches the relay.**

---

## 2. Safety and handling

- **The 5440B has lethal voltages inside.** The service manual warns that up to 1100 V DC can be present on the
  Output PCA (A4C13) regardless of the programmed output (Service Manual §4-22, p. 4-28). Switch off, unplug, and
  give the high-voltage capacitors time to discharge before you pull boards. Measure A4C13 before handling A4.
- The bench side is low voltage: 4.5 V on the coil, 20 mV and 1 mA on the contacts.
- **Handle relays by the cover only.** Don't press the armature or the contact springs, and don't wipe the pins:
  that changes the as-found state you're trying to measure.
- **Keep every relay identified.** Each relay is tracked as *unit : designator*, e.g. `5440B:A6K3` or
  `Donor:A6K3`. Use a labelled tray or bags, one relay per slot, and put each relay back in its slot after testing.
  A relay that loses its label has to be retested under a new name.
- The A6, A7 and A9 relays sit under oven covers. Note how each cover and its insulation come off so they go back
  the same way.

---

## 3. Equipment

| Item | Setting / address | Notes |
|---|---|---|
| HP 3458A | GPIB 22 (setting) | DCV 100 mV. Doesn't need to be calibrated: the ranking is relative. The app never sends cal commands |
| Keithley 2401 | GPIB 24 (setting) | Current source, front terminals, remote sense off |
| Rigol DP832 | TCPIP0::192.168.1.137::INSTR, CH1 (setting) | Coil supply, 0.25 A limit, OVP 6 V |
| NI GPIB-ENET/1000 | GPIB0 | |
| Test jig | | 6-pole board (R10, AZ431) and 2-pole board (AZ420), with ZERO bar. See [JIG-BOM.md](JIG-BOM.md) |
| Leads | | Red and black (2401 force), yellow and blue (3458A sense), two green (coil) |
| PC | | `RelaySorter5440` built from this repo (`dotnet run --project src/RelaySorter5440`) |

Warm up the 3458A and 2401 for at least an hour, and run 3458A ACAL if its temperature has moved more than 1 °C
since its last ACAL. Keep the jig out of drafts.

---

## 4. Hookup

### 4.1 Bench overview

![Bench overview](hookups/01-bench-overview.png)

- The 2401 force leads go to the 2401 **front** HI/LO terminals: red to HI, black to LO.
- The 3458A sense leads go to the 3458A **front** HI/LO input: yellow to HI, blue to LO. Set the front/rear switch to front.
- The green coil leads go to DP832 CH1: one marked + to the + terminal, the other to −.
- Twist the force pair together and the sense pair together. Don't connect any LO to chassis or earth at the jig.

### 4.2 Contact hookup (one contact at a time)

![Contact hookup](hookups/02-contact-hookup.png)

Two lead pairs:

| Pair | Leads | Goes on |
|---|---|---|
| **RED pair** | red (2401 HI, force) → **F** post, yellow (3458A HI, sense) → **S** post | the pole's **COM** posts |
| **BLACK pair** | black (2401 LO, force) → **F** post, blue (3458A LO, sense) → **S** post | the **NC** or **NO** posts being measured |

The RED pair stays on COM for the whole pole. Moving between NC and NO is a BLACK-pair move only. The app always
says exactly which pair moves and where, and whether the coil is on.

### 4.3 Jig and lead zero

![Jig and lead zero](hookups/03-jig-and-zero.png)

---

## 5. Before testing any relays

1. **Build and check the jig** ([JIG-BOM.md](JIG-BOM.md) §4). Confirm every post with Probe mode (step 5 below).
2. **Start the app** and check the start-up screen: addresses, DP832 resource, coil channel, test current (1 mA),
   compliance (20 mV), and the unit labels (`5440B` and `Donor`). The app checks each instrument's identity and
   warns if one doesn't match.
3. **Lead zero.** Clip the four leads to the ZERO posts: red (F), yellow (S), blue (S), black (F). Wait two minutes,
   then run *Lead zero*. Expect an offset under 2 µV and a bar reading of a few µΩ. Over 1 mΩ means a clip is on the
   wrong post or loose.
4. **Qualify the jig socket** (once, and again if results look odd). Take any relay you don't mind exercising, such
   as a donor relay that has already had its Full test. Run *Quick* on it, remove and reseat it, and run *Quick* again.
   The cycle medians should agree within about 1 mΩ. If they don't, the socket contact is adding variation: clean
   or replace the socket before carrying on.
5. **Probe mode** shows OPEN/CLOSED live, and SPACE toggles the coil. Use it on a sacrificial relay to confirm
   which posts are NC and NO for each pole. If you add the pin numbers to `relays.json`, they appear in every prompt.

---

## 6. Testing a relay: Full plan

Use Full for every relay the first time it is tested. A 6 Form C relay takes about 30 lead moves and 15–20 minutes.

| Step | You do | The app does |
|---|---|---|
| 1 | *Test a relay — Full*, choose the unit and designator | Picks the relay type from the designator (R10-6C, AZ431-4C, AZ420-2C, Reed-1A) |
| 2 | Plug the relay into the right socket (6-pole or 2-pole board), fit the hold-down spring, connect the green coil leads | Coil supply stays off |
| 3 | **As-found NC**: for each pole, RED pair on COM, BLACK pair on NC | Measures every NC contact before the coil has ever been energised |
| 4 | **As-found NO**: BLACK pair to NO, working back through the poles | Energises the coil once (first closure), reads coil V and I, then measures every NO contact |
| 5 | Wait | Counts down until the coil has been on for 3 minutes. Press Enter to cut it short |
| 6 | **Hot EMF**: walk the NO posts again | Reads each NO contact's thermal EMF and R at NPLC 100 with the coil hot |
| 7 | Nothing (leads can stay where they are) | **Exercise**: 200 on/off cycles with no current through the contacts |
| 8 | Nothing | **Pull-in / drop-out**: ramps the coil until the NO contact makes, then down until it breaks |
| 9 | **Repeatability**: follow the prompts through every contact | 20 fresh closures per contact, NC and NO. Prints median, min, max and any OPENs |
| 10 | Remove the relay, put it back in its labelled slot | Prints the relay's table and PASS/FAIL, and writes it to the results folder |

At any hookup prompt: **Enter** = done, **s** = skip the rest of this relay (what was measured is kept),
**q** = back to the menu. Ctrl+C switches the coil supply and the 2401 output off.

**Reading the relay table**

- **As-found** is shown for information. A high as-found value that comes down after exercise is a filmed contact
  that cleaned up, which is the question behind the rebuild plan.
- **Max** and **Spread** come from the 20 closures. Either over its limit is a fail.
- **Hot EMF** over the limit is a fail.
- **OPEN on n/20 closures** means the contact failed to make at least once. That's a fail regardless of the other numbers.
- A pull-in above 75 % of the rated coil voltage (3.4 V) is a fail.

The default limits are starting points: 100 mΩ, 20 mΩ spread and 5 µV. Once you've seen a dozen relays, set
them from the population in the settings file.

## 7. Quick plan

*Test a relay — Quick* runs steps 7–10 only (exercise, pull-in, repeatability). Use it to retest a relay after
cleaning or reseating, or for the jig qualification. It doesn't replace the as-found or hot-EMF data from a Full run.
The ranking uses each relay's most recent complete run, so a Quick retest replaces that relay's Full result in the
ranking, though both stay in the results.

## 8. Order of work

1. Lead zero, jig qualification, pin check.
2. Full test every relay from the 5440B, board by board: A6 (9 relays), A7 (5), A9 (2), then A4 (9 socketed, plus
   the reed relay).
3. Full test every relay from the donor in the same order.
4. Redo the lead zero every couple of hours, and whenever the app asks.
5. *Ranking and best set*.

The A4 reed relay (K11, Fluke 424408) has no socket listed in the A4 parts list, so it may be soldered in. Test it
only if it comes out. It can be measured with the same leads clipped directly to its pins.

## 9. Ranking and best set

*Ranking and best set* (or `--rank` from the command line) reads every session in `results\` and:

- evaluates each relay from its most recent complete run;
- ranks the relays of each type across both units (worst closure, spread and EMF, each divided by its limit);
- fills the 5440B positions with passing relays, critical positions first. The critical positions are the A6 Sample
  String, A7 Preamp and A9 Ref/DAC boards: low-level paths inside an oven;
- writes `results\ranking.csv` and `results\best-set.md`.

`best-set.md` lists every 5440B position with the relay to fit there and **keep** or **move**. Positions with no
passing relay are listed as well. Those are the ones that need a replacement: the TX2 carrier rebuild, or a NOS
relay.

## 10. Results files

Each session gets its own folder, `results\yyyyMMdd-HHmmss\`, containing:

| File | Contents |
|---|---|
| `session.log` | Every instrument command and reply, every prompt and answer |
| `measurements.csv` | One row per contact reading: relay, pole, side, phase, cycle, coil state, I₊, I₋, V₊, V₋, R, EMF, OPEN |
| `relays.csv` | One row per relay run: plan, status, coil V/A/Ω, pull-in, drop-out, lead offset |
| `settings.json` | The settings used |

Nothing is overwritten. Rows are written as they're measured, so quitting or a crash loses nothing that was already measured.

## 11. Troubleshooting

| Symptom | Likely cause |
|---|---|
| Every contact reads OPEN | The BLACK or RED pair isn't on the posts it was asked for, or the coil state is wrong for that side (NC needs the coil off). Check with Probe mode |
| Every EMF is several µV | The lead zero is stale, or the clips were handled just before reading. Redo the zero and wait two minutes |
| Lead zero bar reads > 1 mΩ | A force and sense lead are swapped, or a clip is loose |
| "Coil current is under 2 mA" | Open coil or a coil lead off its post |
| "2401 set its compliance to …" | The 2401 didn't accept 20 mV. Check its firmware and the voltage range, or raise `ComplianceV` slightly |
| An instrument "doesn't look like" what's expected | Wrong address. The bus extender makes every address answer, so the app checks IDs |
| Resistance jumps when the relay is touched | Socket contact. Reseat the relay, check the hold-down spring, and rerun the jig qualification (§5.4) |

## 12. After sorting

1. Fit the chosen relays to the 5440B as listed in `best-set.md`. Keep the oven covers and insulation as they were.
2. Run the 5440B digital, analog and high-voltage self-tests.
3. Run the 5440B internal calibration (zero, then external calibration against the 732A).
4. Check linearity with the 720A KVD, or have Fluke verify the unit.
