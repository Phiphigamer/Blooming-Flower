"""HopeBloom - parametric flower lamp, all dimensions in mm.
Builds every printable part, exports one STEP per part plus a full
assembly STEP (closed bud and open bloom) ready to import into Onshape.
"""
import math
import cadquery as cq

OUT = "/home/claude/hopebloom/out/"

# ---------------- parameters ----------------
BASE_D, BASE_H, WALL, TOP_FILLET = 110.0, 38.0, 2.5, 10.0
RING_R_IN, RING_R_OUT, RING_DEPTH = 30.0, 36.0, 1.2      # copper-tape touch ring groove
STEM_OD, STEM_ID, STEM_L = 8.0, 5.0, 200.0
FIT = 0.2                                               # print clearance
STEM_SOCKET_DEPTH = 15.0
LID_T = 3.0
SCREW_R, SCREW_ANGLES = 48.0, (90, 210, 330)

HUB_OD, HUB_ID, HUB_H, HUB_FLOOR = 36.0, 26.0, 22.0, 3.0
N_PETALS = 5
PIN_D = 1.9            # 1.75 mm filament works as hinge pin
KNUCKLE_D, KNUCKLE_W = 4.0, 3.0
KNUCKLE_R = 16.3       # radius of hinge axis from flower axis
LUG_T = 2.0
PETAL_T = 1.4
PETAL_GAP_DEG = 2.0
OPEN_ANGLE = 55.0      # bloom angle used in the "open" assembly

# z positions in the assembly
STEM_Z0 = BASE_H - WALL - STEM_SOCKET_DEPTH            # stem bottom
STEM_Z1 = STEM_Z0 + STEM_L                              # stem top
HUB_Z0 = STEM_Z1                                        # hub floor bottom
HUB_TOP = HUB_Z0 + HUB_H
KNUCKLE_Z = HUB_TOP + 2.5                                # hinge axis height


# ---------------- base ----------------
def make_base():
    b = cq.Workplane("XY").circle(BASE_D / 2).extrude(BASE_H)
    b = b.faces(">Z").edges().fillet(TOP_FILLET)
    b = b.faces("<Z").shell(-WALL)
    # touch-ring groove (lay copper tape or a printed conductive ring in it)
    groove = (cq.Workplane("XY").workplane(offset=BASE_H - RING_DEPTH)
              .circle(RING_R_OUT).circle(RING_R_IN).extrude(RING_DEPTH + 1))
    b = b.cut(groove)
    # wire hole from groove to inside
    b = b.cut(cq.Workplane("XY").center(RING_R_IN + 3, 0).circle(1.5)
              .extrude(BASE_H + 1))
    # stem socket boss hanging under the top skin
    boss = (cq.Workplane("XY").workplane(offset=STEM_Z0)
            .circle(STEM_OD / 2 + 3).extrude(BASE_H - STEM_Z0 - 1))
    b = b.union(boss)
    b = b.cut(cq.Workplane("XY").workplane(offset=STEM_Z0)
              .circle(STEM_OD / 2 + FIT).extrude(BASE_H))
    # lid screw bosses (M2.5 self-tapping)
    for a in SCREW_ANGLES:
        x, y = SCREW_R * math.cos(math.radians(a)), SCREW_R * math.sin(math.radians(a))
        post = (cq.Workplane("XY").workplane(offset=LID_T).center(x, y)
                .circle(3.2).extrude(BASE_H - LID_T - 3))
        b = b.union(post)
        b = b.cut(cq.Workplane("XY").workplane(offset=LID_T).center(x, y)
                  .circle(1.1).extrude(BASE_H - LID_T - 5))
    # USB-C opening on the side (+X)
    usb = (cq.Workplane("YZ").workplane(offset=BASE_D / 2 - 6)
           .center(0, LID_T + 7).slot2D(10, 4.5).extrude(10))
    b = b.cut(usb)
    return b


def make_lid():
    lid = cq.Workplane("XY").circle(BASE_D / 2 - WALL - FIT).extrude(LID_T)
    for a in SCREW_ANGLES:
        x, y = SCREW_R * math.cos(math.radians(a)), SCREW_R * math.sin(math.radians(a))
        lid = lid.cut(cq.Workplane("XY").center(x, y).circle(1.4).extrude(LID_T))
        lid = lid.cut(cq.Workplane("XY").center(x, y).circle(2.8).extrude(1.5))
    # rubber-foot recesses on the underside
    for a in (45, 135, 225, 315):
        x, y = 38 * math.cos(math.radians(a)), 38 * math.sin(math.radians(a))
        lid = lid.cut(cq.Workplane("XY").center(x, y).circle(5.2).extrude(1.0))
    # SG90 servo cradle (servo lies on its side, horn lifts the push-rod)
    cx, cy = -6.0, 0.0
    cradle = (cq.Workplane("XY").workplane(offset=LID_T).center(cx, cy)
              .rect(23.2 + 4, 23.0 + 4).extrude(10)
              .faces(">Z").workplane().center(0, 0).rect(23.2, 23.0).cutBlind(-10))
    cradle = cradle.cut(cq.Workplane("XY").workplane(offset=LID_T + 4)
                        .center(cx, cy + 12).rect(12, 6).extrude(10))  # cable/horn side slot
    lid = lid.union(cradle)
    # PCB standoffs for a 50 x 30 board (ESP32-C3 + driver) on +X side
    for x in (21.0, 45.0):
        for y in (-12.0, 12.0):
            p = (cq.Workplane("XY").workplane(offset=LID_T).center(x, y)
                 .circle(2.6).extrude(5).faces(">Z").workplane().hole(2.2, 5))
            lid = lid.union(p)
    return lid


# ---------------- stem & leaf ----------------
def make_stem():
    return (cq.Workplane("XY").circle(STEM_OD / 2).circle(STEM_ID / 2)
            .extrude(STEM_L).translate((0, 0, STEM_Z0)))


def make_leaf():
    clip = (cq.Workplane("XY").circle(STEM_OD / 2 + 2.2).circle(STEM_OD / 2 + FIT)
            .extrude(6))
    clip = clip.cut(cq.Workplane("XY").center(-(STEM_OD / 2 + 1), 0)
                    .rect(4, 5.5).extrude(6))                 # snap opening
    blade = (cq.Workplane("XZ")
             .spline([(0, 0), (8, 6), (22, 14), (38, 20)], includeCurrent=False)
             .spline([(26, 8), (12, 1), (0, 0)], includeCurrent=True)
             .close().extrude(0.8, both=True))
    blade = blade.rotate((0, 0, 0), (1, 0, 0), 0).translate((STEM_OD / 2 + 1.5, 0, 1))
    return clip.union(blade).translate((0, 0, 95))


# ---------------- flower head ----------------
def make_hub():
    hub = cq.Workplane("XY").circle(HUB_OD / 2).extrude(HUB_H)
    hub = hub.cut(cq.Workplane("XY").workplane(offset=HUB_FLOOR)
                  .circle(HUB_ID / 2).extrude(HUB_H))
    # stem socket boss under the floor
    hub = hub.union(cq.Workplane("XY").workplane(offset=-10)
                    .circle(STEM_OD / 2 + 2.5).extrude(10))
    hub = hub.cut(cq.Workplane("XY").workplane(offset=-10)
                  .circle(STEM_OD / 2 + FIT).extrude(10))
    hub = hub.cut(cq.Workplane("XY").circle(STEM_ID / 2).extrude(HUB_FLOOR))
    # hinge lug pairs
    zc = KNUCKLE_Z - HUB_Z0
    for i in range(N_PETALS):
        ang = i * 360 / N_PETALS
        lugs = None
        for s in (-1, 1):
            y = s * (KNUCKLE_W / 2 + FIT + LUG_T / 2)
            lug = (cq.Workplane("XZ").workplane(offset=-y - LUG_T / 2)
                   .center(KNUCKLE_R, HUB_H - 1)
                   .rect(6, 2, centered=(True, False)).extrude(LUG_T))
            lug = lug.union(cq.Workplane("XZ").workplane(offset=-y - LUG_T / 2)
                            .center(KNUCKLE_R, zc).circle(KNUCKLE_D / 2 + 0.6)
                            .extrude(LUG_T))
            lugs = lug if lugs is None else lugs.union(lug)
        pin = (cq.Workplane("XZ").workplane(offset=-10).center(KNUCKLE_R, zc)
               .circle(PIN_D / 2).extrude(20))
        lugs = lugs.cut(pin)
        hub = hub.union(lugs.rotate((0, 0, 0), (0, 0, 1), ang))
    return hub.translate((0, 0, HUB_Z0))


def _petal_local():
    """One petal pointing along +X, hinge axis along Y at (KNUCKLE_R, 0, 0)."""
    outer = [(17.0, 0), (21.5, 13), (18.5, 27), (9.0, 37), (0.0, 41)]
    inner = [(r - PETAL_T, z) if r > 0 else (0.0, z - PETAL_T) for r, z in outer]
    def rev(pts, zbot):
        w = cq.Workplane("XZ").moveTo(0, zbot).lineTo(pts[0][0], zbot)
        if zbot != pts[0][1]:
            w = w.lineTo(*pts[0])
        w = w.spline(pts[1:], includeCurrent=True).close()
        return w.revolve(360, (0, 0, 0), (0, 1, 0))
    shell = rev(outer, 0).cut(rev(inner, -1))
    half = 360 / N_PETALS / 2 - PETAL_GAP_DEG / 2
    L = 60
    wedge = (cq.Workplane("XY").workplane(offset=-1)
             .polyline([(0, 0), (L * math.cos(math.radians(half)), L * math.sin(math.radians(half))),
                        (L * math.cos(math.radians(-half)), L * math.sin(math.radians(-half)))])
             .close().extrude(50))
    blade = shell.intersect(wedge)
    zk = -1.5  # knuckle sits just under the shell
    knuckle = (cq.Workplane("XZ").workplane(offset=-KNUCKLE_W / 2)
               .center(KNUCKLE_R, zk).circle(KNUCKLE_D / 2).extrude(KNUCKLE_W))
    web = (cq.Workplane("XY").workplane(offset=zk).center(KNUCKLE_R + 0.5, 0)
           .rect(3, KNUCKLE_W).extrude(-zk + 0.5))
    tab = (cq.Workplane("XY").workplane(offset=zk - 1.0)
           .center((KNUCKLE_R + 10.5) / 2, 0).rect(KNUCKLE_R - 10.5, KNUCKLE_W).extrude(2.0))
    p = blade.union(knuckle).union(web).union(tab)
    p = p.cut(cq.Workplane("XZ").workplane(offset=-5).center(KNUCKLE_R, zk)
              .circle(PIN_D / 2 + 0.1).extrude(10))
    return p.translate((0, 0, -zk))  # hinge axis at z=0


def place_petal(i, opened):
    p = _petal_local()
    if opened:
        # rotate about hinge axis (parallel to Y through x=KNUCKLE_R) outward
        p = p.rotate((KNUCKLE_R, 0, 0), (KNUCKLE_R, 1, 0), OPEN_ANGLE)
    return (p.rotate((0, 0, 0), (0, 0, 1), i * 360 / N_PETALS)
            .translate((0, 0, KNUCKLE_Z)))


def make_slider():
    s = cq.Workplane("XY").circle(HUB_ID / 2 - 0.4).extrude(4)
    s = s.cut(cq.Workplane("XY").circle(1.1).extrude(4))          # 2 mm push rod
    for a in (0, 180):                                           # LED wire holes
        s = s.cut(cq.Workplane("XY").center(4 * math.cos(math.radians(a)),
                                            4 * math.sin(math.radians(a))).circle(0.9).extrude(4))
    s = s.union(cq.Workplane("XY").workplane(offset=4).circle(6.5).extrude(3)
                .faces(">Z").workplane().hole(8.5, 3))           # seat for 8 mm LED / WS2812 disc
    return s


def make_core():
    """Translucent diffuser dome that rides on the slider (print in clear PETG)."""
    d = cq.Workplane("XY").sphere(8).intersect(
        cq.Workplane("XY").rect(30, 30).extrude(10))
    d = d.cut(cq.Workplane("XY").sphere(6.8).intersect(
        cq.Workplane("XY").rect(30, 30).extrude(10)))
    d = d.union(cq.Workplane("XY").circle(8).circle(5.8).extrude(-3))
    return d.translate((0, 0, 3))


def slider_z(opened):
    # slider top sits 0.5 mm under the petal tabs when closed, rises ~4 mm to bloom
    return HUB_TOP - 3.0 + (4.0 if opened else 0.0)


if __name__ == "__main__":
    parts = {
        "base": make_base(),
        "base_lid": make_lid(),
        "stem": make_stem(),
        "leaf": make_leaf(),
        "hub": make_hub(),
        "petal": _petal_local(),
        "slider": make_slider(),
        "core_diffuser": make_core(),
    }
    for name, wp in parts.items():
        cq.exporters.export(wp, OUT + f"HopeBloom_{name}.step")
        cq.exporters.export(wp, OUT + f"stl/HopeBloom_{name}.stl", tolerance=0.05)

    colors = {"base": (0.92, 0.92, 0.9), "base_lid": (0.7, 0.7, 0.7),
              "stem": (0.55, 0.65, 0.5), "leaf": (0.5, 0.7, 0.45),
              "hub": (0.92, 0.92, 0.9), "petal": (0.98, 0.96, 0.94),
              "slider": (0.4, 0.4, 0.4), "core": (1.0, 0.75, 0.3)}
    for state in ("closed", "open"):
        opened = state == "open"
        asm = cq.Assembly(name=f"HopeBloom_{state}")
        asm.add(parts["base"], name="base", color=cq.Color(*colors["base"]))
        asm.add(parts["base_lid"], name="base_lid", color=cq.Color(*colors["base_lid"]))
        asm.add(parts["stem"], name="stem", color=cq.Color(*colors["stem"]))
        asm.add(parts["leaf"], name="leaf", color=cq.Color(*colors["leaf"]))
        asm.add(parts["hub"], name="hub", color=cq.Color(*colors["hub"]))
        z = slider_z(opened)
        asm.add(parts["slider"].translate((0, 0, z)), name="slider",
                color=cq.Color(*colors["slider"]))
        asm.add(parts["core_diffuser"].translate((0, 0, z + 4)), name="core_diffuser",
                color=cq.Color(*colors["core"]))
        for i in range(N_PETALS):
            asm.add(place_petal(i, opened), name=f"petal_{i+1}",
                    color=cq.Color(*colors["petal"]))
        asm.save(OUT + f"HopeBloom_assembly_{state}.step")
        # combined STL for preview
        comp = cq.Workplane("XY")
        allp = [parts["base"], parts["base_lid"], parts["stem"], parts["leaf"], parts["hub"],
                parts["slider"].translate((0, 0, z)),
                parts["core_diffuser"].translate((0, 0, z + 4))] + \
               [place_petal(i, opened) for i in range(N_PETALS)]
        for k, p in enumerate(allp):
            cq.exporters.export(p, OUT + f"preview/{state}_{k:02d}.stl", tolerance=0.1)
    print("done")
