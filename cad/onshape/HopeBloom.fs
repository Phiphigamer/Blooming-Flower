FeatureScript 3132;
import(path : "onshape/std/common.fs", version : "3132.0");

/*
 * HopeBloom - connected blooming flower lamp
 * -------------------------------------------
 * One custom feature that builds every part of the flower as native Onshape
 * solids: base, base lid, stem, leaf, hub, petals, slider and core diffuser.
 *
 * How to use:
 *   1. In an Onshape document, click "+" > "Create Feature Studio".
 *   2. Replace its whole content with this file and click Commit.
 *   3. Open a Part Studio: the "HopeBloom flower" feature is now in the
 *      toolbar (custom features menu). Insert it and adjust the inputs.
 *
 * Internal units are millimetres. Hinge pins are 1.75 mm filament, the push
 * rod is 2 mm steel, the servo is an SG90.
 */

const BASE_D_BOUNDS = { (millimeter) : [90, 110, 200] } as LengthBoundSpec;
const BASE_H_BOUNDS = { (millimeter) : [30, 38, 80] } as LengthBoundSpec;
const STEM_L_BOUNDS = { (millimeter) : [60, 200, 400] } as LengthBoundSpec;
const FIT_BOUNDS = { (millimeter) : [0, 0.2, 1] } as LengthBoundSpec;
const PETAL_COUNT_BOUNDS = { (unitless) : [3, 5, 8] } as IntegerBoundSpec;
const BLOOM_BOUNDS = { (degree) : [0, 55, 85] } as AngleBoundSpec;

annotation { "Feature Type Name" : "HopeBloom flower" }
export const hopeBloom = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Base diameter" }
        isLength(definition.baseDiameter, BASE_D_BOUNDS);

        annotation { "Name" : "Base height" }
        isLength(definition.baseHeight, BASE_H_BOUNDS);

        annotation { "Name" : "Stem length" }
        isLength(definition.stemLength, STEM_L_BOUNDS);

        annotation { "Name" : "Number of petals" }
        isInteger(definition.petalCount, PETAL_COUNT_BOUNDS);

        annotation { "Name" : "Show bloomed (open)" }
        definition.bloomed is boolean;

        annotation { "Name" : "Bloom angle" }
        isAngle(definition.bloomAngle, BLOOM_BOUNDS);

        annotation { "Name" : "Print clearance" }
        isLength(definition.clearance, FIT_BOUNDS);
    }
    {
        const p = computeParams(definition);

        buildBase(context, id + "base", p);
        buildLid(context, id + "lid", p);
        buildStem(context, id + "stem", p);
        buildLeaf(context, id + "leaf", p);
        buildHub(context, id + "hub", p);
        for (var i = 0; i < p.n; i += 1)
        {
            buildPetal(context, id + ("petal" ~ i), p, i);
        }
        const sz = p.hubTop - 3 + (p.bloomed ? 4 : 0); // slider rises ~4 mm to bloom
        buildSlider(context, id + "slider", p, sz);
        buildCore(context, id + "core", p, sz + 10);

        finish(context, partOf(id + "base"), "Base", color(0.92, 0.92, 0.90));
        finish(context, partOf(id + "lid"), "Base lid", color(0.70, 0.70, 0.70));
        finish(context, partOf(id + "stem"), "Stem", color(0.55, 0.65, 0.50));
        finish(context, partOf(id + "leaf"), "Leaf", color(0.50, 0.70, 0.45));
        finish(context, partOf(id + "hub"), "Hub", color(0.92, 0.92, 0.90));
        for (var i = 0; i < p.n; i += 1)
        {
            finish(context, partOf(id + ("petal" ~ i)), "Petal " ~ (i + 1), color(0.98, 0.96, 0.94));
        }
        finish(context, partOf(id + "slider"), "Slider", color(0.40, 0.40, 0.40));
        finish(context, partOf(id + "core"), "Core diffuser", color(1.00, 0.75, 0.30));

        // remove the construction sketches this feature made
        opDeleteBodies(context, id + "cleanup", {
                    "entities" : qSketchFilter(qCreatedBy(id, EntityType.BODY), SketchObject.YES)
                });
    });

// ------------------------------------------------------------------ parameters

function computeParams(definition is map) returns map
{
    const wall = 2.5;
    const R = definition.baseDiameter / millimeter / 2;
    const H = definition.baseHeight / millimeter;
    const L = definition.stemLength / millimeter;
    const stemZ0 = H - wall - 15;   // stem sits 15 mm deep in the base socket
    const hubZ0 = stemZ0 + L;
    const hubTop = hubZ0 + 22;
    const ringOut = 0.65 * R;
    return {
            "R" : R, "H" : H, "wall" : wall, "lidT" : 3.0,
            "fit" : definition.clearance / millimeter,
            "topFillet" : 10.0,
            "ringOut" : ringOut, "ringIn" : ringOut - 6, "ringDepth" : 1.2,
            "screwR" : R - 7,
            "stemOD" : 8.0, "stemID" : 5.0, "stemL" : L, "stemZ0" : stemZ0,
            "hubZ0" : hubZ0, "hubTop" : hubTop,
            "n" : definition.petalCount,
            "pinD" : 1.9, "knuckleD" : 4.0, "knuckleW" : 3.0, "knuckleR" : 16.3,
            "lugT" : 2.0, "knuckleZ" : hubTop + 2.5,
            "bloomed" : definition.bloomed, "bloomAngle" : definition.bloomAngle
        };
}

// ------------------------------------------------------------------ helpers

function pt(x is number, y is number, z is number) returns Vector
{
    return vector(x, y, z) * millimeter;
}

function pt2(x is number, y is number) returns Vector
{
    return vector(x, y) * millimeter;
}

function solids(q is Query) returns Query
{
    return qBodyType(q, BodyType.SOLID);
}

function partOf(pid is Id) returns Query
{
    return solids(qCreatedBy(pid, EntityType.BODY));
}

function cyl(context is Context, id is Id, a is Vector, b is Vector, r is number)
{
    fCylinder(context, id, { "bottomCenter" : a, "topCenter" : b, "radius" : r * millimeter });
}

function blk(context is Context, id is Id, c1 is Vector, c2 is Vector)
{
    fCuboid(context, id, { "corner1" : c1, "corner2" : c2 });
}

/** Subtract the tool body made under pid + toolName from every other solid of this part. */
function cutWith(context is Context, pid is Id, toolName is string)
{
    const toolQ = partOf(pid + toolName);
    opBoolean(context, pid + (toolName ~ "Cut"), {
                "tools" : toolQ,
                "targets" : qSubtraction(partOf(pid), toolQ),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
}

/** Union every solid made so far under pid. */
function mergeAll(context is Context, pid is Id, opName is string)
{
    const bodies = partOf(pid);
    if (size(evaluateQuery(context, bodies)) > 1)
    {
        opBoolean(context, pid + opName, {
                    "tools" : bodies,
                    "operationType" : BooleanOperationType.UNION
                });
    }
}

function topEdgeFillet(context is Context, id is Id, bodyId is Id, edgePoint is Vector, r is number)
{
    opFillet(context, id, {
                "entities" : qClosestTo(qCreatedBy(bodyId, EntityType.EDGE), edgePoint),
                "radius" : r * millimeter
            });
}

function finish(context is Context, q is Query, name is string, c is Color)
{
    setProperty(context, { "entities" : q, "propertyType" : PropertyType.NAME, "value" : name });
    setProperty(context, { "entities" : q, "propertyType" : PropertyType.APPEARANCE, "value" : c });
}

// ------------------------------------------------------------------ base

function buildBase(context is Context, pid is Id, p is map)
{
    const R = p.R;
    const H = p.H;
    const w = p.wall;

    // hollow shell with a rounded top edge
    cyl(context, pid + "outer", pt(0, 0, 0), pt(0, 0, H), R);
    topEdgeFillet(context, pid + "outerFillet", pid + "outer", pt(R, 0, H), p.topFillet);
    cyl(context, pid + "inner", pt(0, 0, -1), pt(0, 0, H - w), R - w);
    topEdgeFillet(context, pid + "innerFillet", pid + "inner", pt(R - w, 0, H - w), p.topFillet - w);
    cutWith(context, pid, "inner");

    // touch-ring groove (copper tape goes in here)
    cyl(context, pid + "groove", pt(0, 0, H - p.ringDepth), pt(0, 0, H + 1), p.ringOut);
    cyl(context, pid + "grooveIn", pt(0, 0, H - p.ringDepth - 1), pt(0, 0, H + 2), p.ringIn);
    opBoolean(context, pid + "grooveRing", {
                "tools" : partOf(pid + "grooveIn"),
                "targets" : partOf(pid + "groove"),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    cutWith(context, pid, "groove");

    // wire hole from the groove into the base
    cyl(context, pid + "wireHole", pt(p.ringIn + 3, 0, H - 5), pt(p.ringIn + 3, 0, H + 1), 1.5);
    cutWith(context, pid, "wireHole");

    // stem socket boss under the top skin
    cyl(context, pid + "boss", pt(0, 0, p.stemZ0), pt(0, 0, H - 1), p.stemOD / 2 + 3);
    mergeAll(context, pid, "mergeBoss");
    cyl(context, pid + "socket", pt(0, 0, p.stemZ0 - 0.1), pt(0, 0, H + 1), p.stemOD / 2 + p.fit);
    cutWith(context, pid, "socket");

    // three screw posts for the lid (M2.5 self-tapping)
    const angles = [90, 210, 330];
    for (var k = 0; k < 3; k += 1)
    {
        const x = p.screwR * cos(angles[k] * degree);
        const y = p.screwR * sin(angles[k] * degree);
        cyl(context, pid + ("post" ~ k), pt(x, y, p.lidT), pt(x, y, H - 3), 3.2);
    }
    mergeAll(context, pid, "mergePosts");
    for (var k = 0; k < 3; k += 1)
    {
        const x = p.screwR * cos(angles[k] * degree);
        const y = p.screwR * sin(angles[k] * degree);
        cyl(context, pid + ("pilot" ~ k), pt(x, y, p.lidT - 0.1), pt(x, y, H - 5), 1.1);
        cutWith(context, pid, "pilot" ~ k);
    }

    // USB-C opening on the +X side
    blk(context, pid + "usb", pt(R - 6, -5, p.lidT + 4.75), pt(R + 4, 5, p.lidT + 9.25));
    cutWith(context, pid, "usb");
}

// ------------------------------------------------------------------ lid

function buildLid(context is Context, pid is Id, p is map)
{
    const t = p.lidT;
    cyl(context, pid + "disc", pt(0, 0, 0), pt(0, 0, t), p.R - p.wall - p.fit);

    // SG90 cradle: the servo lies on its side, the horn lifts the push rod
    const cx = -6;
    blk(context, pid + "cradle", pt(cx - 13.6, -13.5, t - 0.5), pt(cx + 13.6, 13.5, t + 10));
    // PCB standoffs for a 50 x 30 board on the +X side
    const sx = [21, 45, 21, 45];
    const sy = [-12, -12, 12, 12];
    for (var k = 0; k < 4; k += 1)
    {
        cyl(context, pid + ("standoff" ~ k), pt(sx[k], sy[k], t - 0.5), pt(sx[k], sy[k], t + 5), 2.6);
    }
    mergeAll(context, pid, "mergeAdds");

    blk(context, pid + "cradleIn", pt(cx - 11.6, -11.5, t), pt(cx + 11.6, 11.5, t + 11));
    cutWith(context, pid, "cradleIn");
    blk(context, pid + "cradleSlot", pt(cx - 6, 9, t + 4), pt(cx + 6, 15, t + 14));
    cutWith(context, pid, "cradleSlot");
    for (var k = 0; k < 4; k += 1)
    {
        cyl(context, pid + ("standoffHole" ~ k), pt(sx[k], sy[k], t + 0.5), pt(sx[k], sy[k], t + 5.1), 1.1);
        cutWith(context, pid, "standoffHole" ~ k);
    }

    // screw clearance holes with counterbores from below
    const angles = [90, 210, 330];
    for (var k = 0; k < 3; k += 1)
    {
        const x = p.screwR * cos(angles[k] * degree);
        const y = p.screwR * sin(angles[k] * degree);
        cyl(context, pid + ("screw" ~ k), pt(x, y, -1), pt(x, y, t + 1), 1.4);
        cutWith(context, pid, "screw" ~ k);
        cyl(context, pid + ("cbore" ~ k), pt(x, y, -1), pt(x, y, 1.5), 2.8);
        cutWith(context, pid, "cbore" ~ k);
    }

    // rubber-foot recesses on the underside
    const fr = 0.69 * p.R;
    for (var k = 0; k < 4; k += 1)
    {
        const a = (45 + 90 * k) * degree;
        cyl(context, pid + ("foot" ~ k), pt(fr * cos(a), fr * sin(a), -1), pt(fr * cos(a), fr * sin(a), 1), 5.2);
        cutWith(context, pid, "foot" ~ k);
    }
}

// ------------------------------------------------------------------ stem and leaf

function buildStem(context is Context, pid is Id, p is map)
{
    cyl(context, pid + "tube", pt(0, 0, p.stemZ0), pt(0, 0, p.stemZ0 + p.stemL), p.stemOD / 2);
    cyl(context, pid + "bore", pt(0, 0, p.stemZ0 - 1), pt(0, 0, p.stemZ0 + p.stemL + 1), p.stemID / 2);
    cutWith(context, pid, "bore");
}

function buildLeaf(context is Context, pid is Id, p is map)
{
    const z = p.stemZ0 + 0.375 * p.stemL;
    const r = p.stemOD / 2;

    // snap-on clip
    cyl(context, pid + "clip", pt(0, 0, z), pt(0, 0, z + 6), r + 2.2);
    cyl(context, pid + "clipBore", pt(0, 0, z - 1), pt(0, 0, z + 7), r + p.fit);
    cutWith(context, pid, "clipBore");
    blk(context, pid + "clipGap", pt(-r - 3, -2.75, z - 1), pt(-r + 1, 2.75, z + 7));
    cutWith(context, pid, "clipGap");

    // blade: outline drawn in the XZ plane, 1.6 mm thick
    const sk = newSketchOnPlane(context, pid + "bladeSketch", {
                "sketchPlane" : plane(pt(r + 1.5, 0.8, z + 1), vector(0, -1, 0), vector(1, 0, 0))
            });
    skFitSpline(sk, "upper", { "points" : [pt2(0, 0), pt2(8, 6), pt2(22, 14), pt2(38, 20)] });
    skFitSpline(sk, "lower", { "points" : [pt2(38, 20), pt2(26, 8), pt2(12, 1), pt2(0, 0)] });
    skSolve(sk);
    opExtrude(context, pid + "blade", {
                "entities" : qSketchRegion(pid + "bladeSketch"),
                "direction" : vector(0, -1, 0),
                "endBound" : BoundingType.BLIND,
                "endDepth" : 1.6 * millimeter
            });
    mergeAll(context, pid, "mergeBlade");
}

// ------------------------------------------------------------------ flower head

function buildHub(context is Context, pid is Id, p is map)
{
    const z0 = p.hubZ0;
    const zt = p.hubTop;
    cyl(context, pid + "cup", pt(0, 0, z0), pt(0, 0, zt), 18);
    cyl(context, pid + "cavity", pt(0, 0, z0 + 3), pt(0, 0, zt + 1), 13);
    cutWith(context, pid, "cavity");
    cyl(context, pid + "boss", pt(0, 0, z0 - 10), pt(0, 0, z0 + 0.5), p.stemOD / 2 + 2.5);
    mergeAll(context, pid, "mergeBoss");
    cyl(context, pid + "socket", pt(0, 0, z0 - 10.1), pt(0, 0, z0), p.stemOD / 2 + p.fit);
    cutWith(context, pid, "socket");
    cyl(context, pid + "bore", pt(0, 0, z0 - 1), pt(0, 0, z0 + 3.1), p.stemID / 2);
    cutWith(context, pid, "bore");

    // hinge lug pairs, one per petal
    const kr = p.knuckleR;
    const zc = p.knuckleZ;
    for (var i = 0; i < p.n; i += 1)
    {
        const lid = pid + ("lugs" ~ i);
        const sides = [-1, 1];
        for (var s = 0; s < 2; s += 1)
        {
            const y = sides[s] * (p.knuckleW / 2 + p.fit + p.lugT / 2);
            blk(context, lid + ("block" ~ s), pt(kr - 3, y - p.lugT / 2, zt - 1), pt(kr + 3, y + p.lugT / 2, zt + 1));
            cyl(context, lid + ("eye" ~ s), pt(kr, y - p.lugT / 2, zc), pt(kr, y + p.lugT / 2, zc), p.knuckleD / 2 + 0.6);
        }
        mergeAll(context, lid, "mergeLugs");
        cyl(context, lid + "pin", pt(kr, -10, zc), pt(kr, 10, zc), p.pinD / 2);
        cutWith(context, lid, "pin");
        opTransform(context, lid + "rotate", {
                    "bodies" : partOf(lid),
                    "transform" : rotationAround(line(pt(0, 0, 0), vector(0, 0, 1)), i * 360 / p.n * degree)
                });
    }
    mergeAll(context, pid, "mergeAllLugs");
}

/** Petal built with its hinge axis along Y through (knuckleR, 0, 0), then moved into place. */
function buildPetal(context is Context, pid is Id, p is map, i is number)
{
    const kr = p.knuckleR;

    // cupped blade: a revolved bud shell 1.4 mm thick...
    const sk = newSketchOnPlane(context, pid + "profile", {
                "sketchPlane" : plane(pt(0, 0, 0), vector(0, -1, 0), vector(1, 0, 0))
            });
    skFitSpline(sk, "outer", { "points" : [pt2(17, 1.5), pt2(21.5, 14.5), pt2(18.5, 28.5), pt2(9, 38.5), pt2(0, 42.5)] });
    skLineSegment(sk, "apex", { "start" : pt2(0, 42.5), "end" : pt2(0, 41.1) });
    skFitSpline(sk, "inner", { "points" : [pt2(0, 41.1), pt2(7.6, 38.5), pt2(17.1, 28.5), pt2(20.1, 14.5), pt2(15.6, 1.5)] });
    skLineSegment(sk, "bottom", { "start" : pt2(15.6, 1.5), "end" : pt2(17, 1.5) });
    skSolve(sk);
    opRevolve(context, pid + "shell", {
                "entities" : qSketchRegion(pid + "profile"),
                "axis" : line(pt(0, 0, 0), vector(0, 0, 1)),
                "angleForward" : 360 * degree
            });

    // ...trimmed to one wedge of the bud
    const half = 180 / p.n - 1;
    const L = 60;
    const wsk = newSketchOnPlane(context, pid + "wedgeSketch", {
                "sketchPlane" : plane(pt(0, 0, 0.5), vector(0, 0, 1), vector(1, 0, 0))
            });
    const a = pt2(0, 0);
    const b = pt2(L * cos(half * degree), L * sin(half * degree));
    const c = pt2(L * cos(half * degree), -L * sin(half * degree));
    skLineSegment(wsk, "l1", { "start" : a, "end" : b });
    skLineSegment(wsk, "l2", { "start" : b, "end" : c });
    skLineSegment(wsk, "l3", { "start" : c, "end" : a });
    skSolve(wsk);
    opExtrude(context, pid + "wedge", {
                "entities" : qSketchRegion(pid + "wedgeSketch"),
                "direction" : vector(0, 0, 1),
                "endBound" : BoundingType.BLIND,
                "endDepth" : 50 * millimeter
            });
    opBoolean(context, pid + "trim", {
                "tools" : partOf(pid),
                "operationType" : BooleanOperationType.INTERSECTION
            });

    // hinge knuckle, web and the inward lever tab the slider pushes on
    const hw = p.knuckleW / 2;
    cyl(context, pid + "knuckle", pt(kr, -hw, 0), pt(kr, hw, 0), p.knuckleD / 2);
    blk(context, pid + "web", pt(kr - 1, -hw, 0), pt(kr + 2, hw, 2));
    blk(context, pid + "tab", pt(10.5, -hw, -1), pt(kr, hw, 1));
    mergeAll(context, pid, "mergeHinge");
    cyl(context, pid + "pinHole", pt(kr, -5, 0), pt(kr, 5, 0), p.pinD / 2 + 0.1);
    cutWith(context, pid, "pinHole");

    // place it: open about the hinge, spin around the flower, lift to the hub
    var T = transform(pt(0, 0, p.knuckleZ)) *
        rotationAround(line(pt(0, 0, 0), vector(0, 0, 1)), i * 360 / p.n * degree);
    if (p.bloomed)
    {
        T = T * rotationAround(line(pt(kr, 0, 0), vector(0, 1, 0)), p.bloomAngle);
    }
    opTransform(context, pid + "place", { "bodies" : partOf(pid), "transform" : T });
}

function buildSlider(context is Context, pid is Id, p is map, sz is number)
{
    cyl(context, pid + "disc", pt(0, 0, sz), pt(0, 0, sz + 4), 12.6);
    cyl(context, pid + "seat", pt(0, 0, sz + 3.5), pt(0, 0, sz + 7), 6.5);
    mergeAll(context, pid, "mergeSeat");
    cyl(context, pid + "rodHole", pt(0, 0, sz - 1), pt(0, 0, sz + 8), 1.1);       // 2 mm push rod
    cutWith(context, pid, "rodHole");
    cyl(context, pid + "wireA", pt(4, 0, sz - 1), pt(4, 0, sz + 5), 0.9);          // LED wires
    cutWith(context, pid, "wireA");
    cyl(context, pid + "wireB", pt(-4, 0, sz - 1), pt(-4, 0, sz + 5), 0.9);
    cutWith(context, pid, "wireB");
    cyl(context, pid + "ledPocket", pt(0, 0, sz + 4), pt(0, 0, sz + 7.1), 4.25);  // 8 mm LED / WS2812 disc
    cutWith(context, pid, "ledPocket");
}

/** Translucent dome that rides on the slider (print in clear PETG). cz = dome base height. */
function buildCore(context is Context, pid is Id, p is map, cz is number)
{
    // quarter-annulus profile revolved into a hollow dome, 1.2 mm wall
    const sk = newSketchOnPlane(context, pid + "domeSketch", {
                "sketchPlane" : plane(pt(0, 0, cz), vector(0, -1, 0), vector(1, 0, 0))
            });
    const k = sqrt(0.5);
    skArc(sk, "outer", { "start" : pt2(8, 0), "mid" : pt2(8 * k, 8 * k), "end" : pt2(0, 8) });
    skLineSegment(sk, "top", { "start" : pt2(0, 8), "end" : pt2(0, 6.8) });
    skArc(sk, "inner", { "start" : pt2(0, 6.8), "mid" : pt2(6.8 * k, 6.8 * k), "end" : pt2(6.8, 0) });
    skLineSegment(sk, "base", { "start" : pt2(6.8, 0), "end" : pt2(8, 0) });
    skSolve(sk);
    opRevolve(context, pid + "dome", {
                "entities" : qSketchRegion(pid + "domeSketch"),
                "axis" : line(pt(0, 0, cz), vector(0, 0, 1)),
                "angleForward" : 360 * degree
            });
    cyl(context, pid + "skirt", pt(0, 0, cz - 3), pt(0, 0, cz + 0.5), 8);
    mergeAll(context, pid, "mergeSkirt");
    cyl(context, pid + "skirtBore", pt(0, 0, cz - 4), pt(0, 0, cz + 1), 5.8);
    cutWith(context, pid, "skirtBore");
}
