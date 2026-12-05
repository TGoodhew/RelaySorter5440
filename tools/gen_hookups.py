"""Generates the RelaySorter5440 hookup diagrams as SVG (rendered to PNG with rsvg-convert)."""
import os, subprocess, sys

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)

FONT = "DejaVu Sans, Segoe UI, Arial, sans-serif"
RED, RED_S = "#d62828", "#e76f51"
BLK, BLK_S = "#1d1d1d", "#5c5c5c"
ORG, BLU = "#f28c28", "#1f6fd1"
GPIB, LAN = "#7a7a7a", "#2a9d8f"
INK, MUTED = "#222", "#666"


def svg(w, h, body):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" '
            f'font-family="{FONT}">\n<rect width="{w}" height="{h}" fill="#ffffff"/>\n{body}\n</svg>\n')


def text(x, y, s, size=15, weight="normal", fill=INK, anchor="start", italic=False):
    st = ' font-style="italic"' if italic else ""
    out = []
    for i, line in enumerate(s.split("\n")):
        line = line.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
        out.append(f'<text x="{x}" y="{y + i * (size + 5)}" font-size="{size}" font-weight="{weight}" '
                   f'fill="{fill}" text-anchor="{anchor}"{st}>{line}</text>')
    return "\n".join(out)


def box(x, y, w, h, title, sub="", fill="#f4f6f8", stroke="#40484f", r=8, tsize=16):
    s = f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="{stroke}" stroke-width="2"/>'
    s += text(x + 12, y + 24, title, tsize, "bold")
    if sub:
        s += text(x + 12, y + 46, sub, 13, fill=MUTED)
    return s


def path(d, color, width, dash=None, cap="round"):
    da = f' stroke-dasharray="{dash}"' if dash else ""
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linecap="{cap}" stroke-linejoin="round"{da}/>'


def dot(x, y, color, r=6, stroke="#fff"):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{color}" stroke="{stroke}" stroke-width="1.5"/>'


def clip(x, y, color, label):
    """A small 'clip' marker on a pin."""
    return (f'<rect x="{x - 6}" y="{y - 9}" width="12" height="18" rx="3" fill="{color}" stroke="#fff" stroke-width="1.5"/>'
            + text(x, y - 14, label, 11, "bold", color, "middle"))


def terminal(x, y, color, label, side="right"):
    lx = x - 10 if side == "right" else x + 10
    anchor = "end" if side == "right" else "start"
    return dot(x, y, color, 7) + text(lx, y + 5, label, 13, "bold", color, anchor)


# ---------------------------------------------------------------------------------------------- 1. contact hookup
def contact_panel(x0, closed, title):
    s = []
    s.append(text(x0 + 20, 80, title, 20, "bold"))
    # instruments
    s.append(box(x0 + 20, 105, 175, 125, "Keithley 2401", "force: ±1 mA\ncompliance 20 mV\n2-wire (RSEN OFF)"))
    s.append(terminal(x0 + 195, 150, RED, "HI"))
    s.append(terminal(x0 + 195, 200, BLK, "LO"))
    s.append(box(x0 + 20, 455, 175, 125, "HP 3458A", "sense: DCV 100 mV\nNPLC 10 / 100\nfront terminals"))
    s.append(terminal(x0 + 195, 500, RED_S, "HI"))
    s.append(terminal(x0 + 195, 550, BLK_S, "LO"))
    # relay body and one pole
    rx, ry, rw, rh = x0 + 330, 290, 230, 200
    s.append(f'<rect x="{rx}" y="{ry}" width="{rw}" height="{rh}" rx="10" fill="#eef3f8" stroke="#40484f" stroke-width="2"/>')
    s.append(text(rx + rw / 2, ry + 22, "relay — one pole (n)", 13, "bold", MUTED, "middle"))
    comy, ncy, noy = 390, 330, 450
    # pins (stubs)
    s.append(path(f"M {rx} {comy} H {rx - 52}", "#b08d57", 7, cap="butt"))
    s.append(path(f"M {rx + rw} {ncy} H {rx + rw + 52}", "#b08d57", 7, cap="butt"))
    s.append(path(f"M {rx + rw} {noy} H {rx + rw + 52}", "#b08d57", 7, cap="butt"))
    s.append(text(rx - 30, comy - 22, "COM", 13, "bold", INK, "middle"))
    s.append(text(rx + rw + 30, ncy - 22, "NC", 13, "bold", INK, "middle"))
    s.append(text(rx + rw + 30, noy + 34, "NO", 13, "bold", INK, "middle"))
    # internal contacts
    piv = (rx + 22, comy)
    s.append(path(f"M {rx} {comy} H {piv[0]}", INK, 2.5))
    s.append(dot(*piv, INK, 4, INK))
    s.append(path(f"M {rx + rw - 30} {ncy} H {rx + rw}", INK, 2.5))
    s.append(path(f"M {rx + rw - 30} {noy} H {rx + rw}", INK, 2.5))
    s.append(path(f"M {rx + rw - 30} {ncy - 8} V {ncy + 8}", INK, 4))
    s.append(path(f"M {rx + rw - 30} {noy - 8} V {noy + 8}", INK, 4))
    tip_y = noy - 9 if closed == "NO" else ncy + 9
    s.append(path(f"M {piv[0]} {piv[1]} L {rx + rw - 34} {tip_y}", INK, 3.5))
    # coil + mechanical link
    cx, cy = rx + 55, 530
    s.append(f'<rect x="{cx}" y="{cy}" width="120" height="40" rx="6" fill="#fff4e6" stroke="{ORG}" stroke-width="2"/>')
    s.append(text(cx + 60, cy + 26, "coil", 14, "bold", ORG, "middle"))
    midx = (piv[0] + rx + rw - 34) / 2
    midy = (piv[1] + tip_y) / 2
    s.append(path(f"M {cx + 60} {cy} L {cx + 60} {ry + rh} ", ORG, 2, "5 5"))
    s.append(path(f"M {cx + 60} {ry + rh} L {midx} {midy + 3}", ORG, 2, "5 5"))
    # DP832
    volts = "4.5 V (coil ON)" if closed == "NO" else "0 V (coil off)"
    s.append(box(rx - 30, 640, 300, 80, f"DP832 CH1: {volts}", "steps 0 V ↔ 4.5 V · 0.25 A limit · OVP 6 V",
                 fill="#fff4e6" if closed == "NO" else "#f4f6f8"))
    s.append(path(f"M {cx + 25} {cy + 40} V 640", ORG, 4))
    s.append(path(f"M {cx + 95} {cy + 40} V 640", BLU, 4))
    s.append(text(cx + 18, 612, "+", 18, "bold", ORG, "end"))
    s.append(text(cx + 103, 612, "−", 18, "bold", BLU))

    farY = noy if closed == "NO" else ncy
    pin_tip = rx + rw + 50
    pin_in = rx + rw + 18
    com_tip, com_in = rx - 50, rx - 18
    # RED pair on COM: force at tip, sense nearer the body
    s.append(path(f"M {x0 + 195} 150 H {x0 + 245} V {comy} H {com_tip}", RED, 5))
    s.append(path(f"M {x0 + 195} 500 H {com_in} V {comy + 4}", RED_S, 2.5))
    s.append(clip(com_tip, comy, RED, "F"))
    s.append(clip(com_in, comy, RED_S, "S"))
    # BLACK pair on the far pin
    s.append(path(f"M {x0 + 195} 200 H {x0 + 228} V 250 H {pin_tip + 40} V {farY} H {pin_tip}", BLK, 5))
    sense_route = farY + 20 if closed == "NO" else farY + 18
    s.append(path(f"M {x0 + 195} 550 H {x0 + 212} V 270 H {pin_tip + 22} V {sense_route} H {pin_in} V {farY + 4}", BLK_S, 2.5))
    s.append(clip(pin_tip, farY, BLK, "F"))
    s.append(clip(pin_in, farY, BLK_S, "S"))
    return "\n".join(s)


def contact_diagram():
    w, h = 1480, 960
    b = [text(40, 42, "Contact hookup — 4-wire, dry circuit, one contact at a time", 26, "bold")]
    b.append(contact_panel(20, "NC", "1  NC contact: coil OFF"))
    b.append(f'<line x1="740" y1="70" x2="740" y2="740" stroke="#ccc" stroke-width="2" stroke-dasharray="6 6"/>')
    b.append(contact_panel(745, "NO", "2  NO contact: coil ON"))
    # legend
    ly = 790
    items = [(RED, 5, "2401 HI — force"), (RED_S, 2.5, "3458A HI — sense"), (BLK, 5, "2401 LO — force"),
             (BLK_S, 2.5, "3458A LO — sense"), (ORG, 4, "DP832 + to coil"), (BLU, 4, "DP832 − to coil")]
    for i, (c, wdt, lab) in enumerate(items):
        x = 40 + i * 240
        b.append(path(f"M {x} {ly} H {x + 46}", c, wdt))
        b.append(text(x + 56, ly + 5, lab, 14))
    notes = ("RED pair (2401 HI + 3458A HI) stays on the pole's COM pin. Only the BLACK pair moves between NC and NO.\n"
             "Each sense clip (S) goes between its force clip (F) and the relay body, so the 3458A sees only the contact, not the clip resistance.\n"
             "Resistance  R = (V₊ − V₋) / (I₊ − I₋): the thermal EMF cancels.\n"
             "Thermal EMF = (V₊ + V₋) / 2 − lead zero: the resistive drop cancels.\n"
             "Open contact: the 2401 hits its 20 mV compliance and the app records OPEN. The contact never sees more than 20 mV or 1 mA (dry circuit).")
    b.append(text(40, 840, notes, 15))
    return svg(w, h, "\n".join(b))


# ---------------------------------------------------------------------------------------------- 2. bench overview
def overview_diagram():
    w, h = 1480, 860
    b = [text(40, 42, "Bench overview — RelaySorter5440", 26, "bold")]
    b.append(box(40, 330, 220, 110, "Bench PC", "RelaySorter5440.exe\nNI-VISA (.NET)"))
    b.append(box(360, 170, 230, 80, "NI GPIB-ENET/1000", "LAN → GPIB0"))
    b.append(box(360, 560, 230, 100, "Rigol DP832", "TCPIP0::192.168.1.137::INSTR\nCH1 = relay coil"))
    b.append(box(700, 70, 280, 100, "HP 3458A   GPIB 22", "voltmeter across the contact\nDCV 100 mV range, high-Z"))
    b.append(box(700, 250, 280, 100, "Keithley 2401   GPIB 24", "current source through the contact\n±1 mA, 20 mV compliance"))
    # LAN
    b.append(path("M 260 385 H 310 V 210 H 360", LAN, 4))
    b.append(path("M 310 385 V 610 H 360", LAN, 4))
    b.append(text(276, 300, "LAN", 14, "bold", LAN))
    # GPIB
    b.append(path("M 590 210 H 645 V 120 H 700", GPIB, 7))
    b.append(path("M 645 210 V 300 H 700", GPIB, 7))
    b.append(text(600, 196, "GPIB", 14, "bold", GPIB))
    # jig
    jx, jy = 1110, 230
    b.append(f'<rect x="{jx}" y="{jy}" width="320" height="380" rx="12" fill="#f7f1e6" stroke="#8a6d3b" stroke-width="2.5"/>')
    b.append(text(jx + 16, jy + 30, "Relay test jig", 18, "bold"))
    b.append(text(jx + 16, jy + 52, "socket + labelled pin posts\n+ copper ZERO bar", 13, fill=MUTED))
    b.append(f'<rect x="{jx + 90}" y="{jy + 110}" width="140" height="170" rx="8" fill="#eef3f8" stroke="#40484f" stroke-width="2"/>')
    b.append(text(jx + 160, jy + 200, "relay\nunder test", 15, "bold", INK, "middle"))
    b.append(f'<rect x="{jx + 205}" y="{jy + 315}" width="95" height="18" rx="3" fill="#c87533" stroke="#8a4b16"/>')
    b.append(text(jx + 252, jy + 355, "ZERO bar", 13, "bold", "#8a4b16", "middle"))
    # leads to jig
    b.append(path(f"M 980 280 H 1040 V {jy + 150} H {jx + 90}", RED, 5))
    b.append(path(f"M 980 320 H 1025 V {jy + 245} H {jx + 90}", BLK, 5))
    b.append(path(f"M 980 100 H 1060 V {jy + 165} H {jx + 90}", RED_S, 2.5))
    b.append(path(f"M 980 140 H 1075 V {jy + 230} H {jx + 90}", BLK_S, 2.5))
    b.append(text(990, 268, "force HI", 12, "bold", RED))
    b.append(text(1048, 430, "force LO", 12, "bold", BLK))
    b.append(text(990, 92, "sense HI", 12, "bold", RED_S))
    b.append(text(990, 158, "sense LO", 12, "bold", BLK_S))
    b.append(path(f"M 590 595 H {jx + 140} V {jy + 280}", ORG, 4))
    b.append(path(f"M 590 625 H {jx + 180} V {jy + 280}", BLU, 4))
    b.append(text(640, 585, "coil +", 13, "bold", ORG))
    b.append(text(640, 645, "coil −", 13, "bold", BLU))
    notes = ("• Two separate twisted pairs to the jig: 2401 force (HI/LO) and 3458A sense (HI/LO). Copper leads and clips; keep brass\n"
             "  and nickel-plated adapters out of the sense path. Let the clips settle a minute or two after handling them.\n"
             "• 2401 is used 2-wire (remote sense off) on its FRONT terminals; the 3458A does the 4-wire sensing at the pins.\n"
             "• The DP832 output stays on during a relay's test and the coil is switched by stepping the setpoint 0 V ↔ 4.5 V.\n"
             "• All three instruments float; don't tie any LO to chassis or earth at the jig.\n"
             "• Addresses and the DP832 IP are settings in the app (start-up screen).")
    b.append(text(40, 715, notes, 15))
    return svg(w, h, "\n".join(b))


# ---------------------------------------------------------------------------------------------- 3. jig and zero
def jig_diagram():
    w, h = 1480, 930
    b = [text(40, 42, "Test jig and lead zero", 26, "bold")]
    # jig drawing
    jx, jy = 40, 80
    b.append(f'<rect x="{jx}" y="{jy}" width="820" height="600" rx="14" fill="#f7f1e6" stroke="#8a6d3b" stroke-width="2.5"/>')
    b.append(text(jx + 20, jy + 32, "Suggested jig (one per relay family, or one with several sockets)", 17, "bold"))
    # socket
    sx, sy = jx + 300, jy + 80
    b.append(f'<rect x="{sx}" y="{sy}" width="220" height="330" rx="10" fill="#dfe6ee" stroke="#40484f" stroke-width="2"/>')
    b.append(text(sx + 110, sy + 22, "relay socket", 14, "bold", INK, "middle"))
    b.append(text(sx + 110, sy + 40, "(spare 5440 socket or the gold receptacles)", 11, fill=MUTED, anchor="middle"))
    poles = 6
    for p in range(poles):
        y = sy + 70 + p * 42
        for k, (lab, dx) in enumerate((("COM", -1), ("NC", 1), ("NO", 1))):
            if lab == "COM":
                px = sx - 150
                b.append(path(f"M {sx + 40} {y} H {px + 20}", "#b08d57", 3))
                b.append(dot(sx + 40, y, "#555", 5))
                b.append(f'<circle cx="{px}" cy="{y}" r="12" fill="#c87533" stroke="#8a4b16" stroke-width="2"/>')
                b.append(text(px - 20, y + 5, f"P{p + 1} COM", 13, "bold", INK, "end"))
            else:
                off = 0 if lab == "NC" else 1
                px = sx + 290 + off * 110
                yy = y - 8 + off * 16
                b.append(path(f"M {sx + 180} {yy} H {px - 14}", "#b08d57", 3))
                b.append(dot(sx + 180, yy, "#555", 5))
                b.append(f'<circle cx="{px}" cy="{yy}" r="12" fill="#c87533" stroke="#8a4b16" stroke-width="2"/>')
                b.append(text(px + 18, yy + 5, f"P{p + 1} {lab}", 13, "bold"))
    # coil posts
    cy = sy + 360
    b.append(path(f"M {sx + 80} {sy + 330} V {cy + 30} H {sx + 30}", ORG, 3))
    b.append(path(f"M {sx + 140} {sy + 330} V {cy + 30} H {sx + 190}", BLU, 3))
    b.append(f'<circle cx="{sx + 30}" cy="{cy + 30}" r="12" fill="{ORG}"/>')
    b.append(f'<circle cx="{sx + 190}" cy="{cy + 30}" r="12" fill="{BLU}"/>')
    b.append(text(sx + 12, cy + 64, "coil +", 13, "bold", ORG))
    b.append(text(sx + 172, cy + 64, "coil −", 13, "bold", BLU))
    # zero bar
    zx, zy = jx + 40, jy + 470
    b.append(f'<rect x="{zx}" y="{zy}" width="200" height="22" rx="3" fill="#c87533" stroke="#8a4b16" stroke-width="2"/>')
    b.append(text(zx, zy + 50, "copper ZERO bar", 14, "bold", "#8a4b16"))
    jig_notes = ("Pin posts: copper (or gold) so the BLACK and RED pairs clip on cleanly.\n"
                 "Wire each socket pin to a post labelled by pole, from the relay's datasheet\n"
                 "pinout; the app's Probe mode will confirm which post is NC and NO.\n"
                 "Short, same-metal wires; mount the board on standoffs, away from airflow.")
    b.append(text(jx + 300, jy + 520, jig_notes, 12, fill=MUTED))

    # zero hookup
    zx0 = 900
    b.append(text(zx0, 110, "Lead zero (menu: Lead zero)", 20, "bold"))
    bx, by = zx0 + 40, 300
    b.append(f'<rect x="{bx}" y="{by}" width="440" height="30" rx="4" fill="#c87533" stroke="#8a4b16" stroke-width="2"/>')
    b.append(text(bx + 220, by + 62, "copper ZERO bar", 14, "bold", "#8a4b16", "middle"))
    xs = [bx + 40, bx + 150, bx + 290, bx + 400]
    cols = [(RED, "F", "2401 HI"), (RED_S, "S", "3458A HI"), (BLK_S, "S", "3458A LO"), (BLK, "F", "2401 LO")]
    for x, (c, l, name) in zip(xs, cols):
        wdt = 5 if l == "F" else 2.5
        b.append(path(f"M {x} {by - 130} V {by + 2}", c, wdt))
        b.append(clip(x, by + 15, c, ""))
        b.append(text(x, by - 140, name, 13, "bold", c, "middle"))
    znotes = ("All four clips on the bar, sense clips between the force clips.\n"
              "Wait a minute or two after handling them, then run Lead zero:\n"
              "  • 2401 at 0 A: the 3458A reads the leads' own thermal offset\n"
              "    (NPLC 100). This is subtracted from every EMF reading.\n"
              "  • ±1 mA reversal: the bar should read a few µΩ. Over 1 mΩ\n"
              "    means a sense and force clip are swapped or loose.\n"
              "Redo it every couple of hours, or if the room temperature moves;\n"
              "the app asks before a Full test if it is over 2 hours old.")
    b.append(text(zx0, 420, znotes, 15))
    b.append(text(40, 735, "Order of the phases (Full plan) — and why", 20, "bold"))
    phases = ("1  As-found NC, all poles: before the coil has ever been energised, so a contact film is measured before anything breaks it.\n"
              "2  First closure, as-found NO, all poles: the coil stays on from here.\n"
              "3  Hot thermal EMF, NO contacts: after 3 minutes of coil heating (the condition inside the 5440B).\n"
              "4  Exercise: 200 on/off cycles with no current in the contacts.   5  Pull-in / drop-out on one NO contact.\n"
              "6  Repeatability: 20 fresh closures per contact (NC and NO). The worst closure, not the average, decides pass/fail.")
    b.append(text(40, 770, phases, 15))
    return svg(w, h, "\n".join(b))


for name, fn in (("01-bench-overview", overview_diagram), ("02-contact-hookup", contact_diagram), ("03-jig-and-zero", jig_diagram)):
    p = os.path.join(OUT, name + ".svg")
    with open(p, "w", encoding="utf-8") as f:
        f.write(fn())
    subprocess.run(["rsvg-convert", "-z", "1.5", "-o", os.path.join(OUT, name + ".png"), p], check=True)
    print("wrote", p)
