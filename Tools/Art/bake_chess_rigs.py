"""Bake the six Tripo chess figures with Blender 4.3 (bpy), numpy and scipy."""

from pathlib import Path
from math import sin, cos, pi, radians
import os

import bpy
import numpy as np
from mathutils import Euler, Vector
from scipy.sparse import coo_matrix, diags
from scipy.sparse.linalg import spsolve
from scipy.sparse.csgraph import connected_components

SOURCE = Path(__file__).resolve().parents[2] / "Assets/_Project/Resources/Models/Tripo"
OUTPUT = Path(os.environ.get("CHIBI_RIG_OUTPUT", SOURCE / "Rigged"))
MOBILE_TRIANGLES = {"pawn": 3500, "rook": 5500, "bishop": 5500,
                    "knight": 5500, "king": 7500, "queen": 7500}
# Orthographic landmarks (right, back, down), 252 units from crown to sole.
# Neck, pelvis, staff-side shoulder/elbow/grip, opposite shoulder/elbow/grip,
# hip half-width, ankle half-width. Knight is a biped with an equine head.
LANDMARKS = {
    "pawn": (
        (137, 140, 154),
        (136, 137, 211),
        ((106, 135, 176), (96, 126, 193), (92, 112, 201)),
        ((166, 136, 176), (174, 128, 191), (173, 113, 202)),
        19,
        32,
    ),
    "king": (
        (144, 126, 140),
        (145, 132, 210),
        ((103, 128, 155), (87, 113, 173), (64, 110, 163)),
        ((181, 127, 156), (199, 111, 174), (203, 85, 178)),
        21,
        33,
    ),
    "bishop": (
        (157, 145, 149),
        (157, 142, 212),
        ((125, 142, 164), (104, 131, 186), (82, 112, 171)),
        ((188, 141, 164), (197, 128, 196), (192, 98, 187)),
        16,
        25,
    ),
    "queen": (
        (139, 118, 131),
        (140, 123, 181),
        ((109, 120, 150), (95, 111, 165), (74, 98, 175)),
        ((168, 120, 150), (181, 112, 167), (193, 101, 158)),
        15,
        23,
    ),
    "rook": (
        (146, 130, 130),
        (145, 132, 211),
        ((94, 139, 136), (76, 125, 169), (87, 105, 198)),
        ((197, 137, 138), (208, 120, 165), (197, 89, 183)),
        25,
        39,
    ),
    "knight": (
        (141, 146, 141),
        (142, 137, 205),
        ((105, 135, 154), (94, 111, 174), (92, 85, 170)),
        ((176, 141, 154), (191, 133, 178), (193, 126, 190)),
        20,
        34,
    ),
}


# Back plane, shoulder seam, lower edge, half width, fabric response.
# Queen uses the train of the dress, not a separate cape.
DRAPE = {
    "pawn": (155, 179, 237, 63, 1.15),
    "rook": (157, 151, 250, 98, 0.70),
    "king": (150, 170, 257, 98, 0.78),
    "bishop": (161, 167, 248, 90, 1.0),
    "knight": (164, 157, 246, 85, 1.08),
    "queen": (157, 204, 260, 90, 0.64),
}


def layout(role):
    neck, hips, right, left, width, spread = LANDMARKS[role]
    waist = tuple(np.array(hips) * 0.55 + np.array(neck) * 0.45)
    bones = {
        "Hips": (hips, waist, None),
        "Chest": (waist, neck, "Hips"),
        "Head": (neck, (neck[0], neck[1], 60), "Chest"),
    }
    back, seam, hem, span, _ = DRAPE[role]
    for panel, sign in (("R", -1), ("Middle", 0), ("L", 1)):
        center = hips[0] + sign * span * 0.57
        bones["Hem" + panel] = ((center, back, seam), (center, back + 25, hem), "Hips")
    if role == "queen":
        bones["Locks"] = ((140, 171, 124), (140, 183, 194), "Head")
    for side, arm, sign in (("R", right, -1), ("L", left, 1)):
        shoulder, elbow, hand = arm
        bones["Arm" + side] = (shoulder, elbow, "Chest")
        bones["Forearm" + side] = (elbow, hand, "Arm" + side)
        bones["Grip" + side] = (hand, (hand[0], hand[1] - 12, hand[2]), "Forearm" + side)
        hip = (hips[0] + sign * width, hips[1], hips[2])
        knee = (hips[0] + sign * (spread - 6), hips[1] - 6, 232)
        ankle = (hips[0] + sign * spread, hips[1], 253)
        bones["Thigh" + side] = (hip, knee, "Hips")
        bones["Shin" + side] = (knee, ankle, "Thigh" + side)
        bones["Foot" + side] = (ankle, (ankle[0], ankle[1] - 20, 261), "Shin" + side)
    return bones


def skin(mesh, role, points, bones):
    # Smooth along connected surface edges, so nearby cloth and limbs can
    # follow different joints. Equalize split UV vertices before solving.
    coords, index = np.unique(points.round(4), axis=0, return_inverse=True)
    x, y, h = coords.T
    neck, hips, right, left, *_ = LANDMARKS[role]
    n = len(coords)
    names = list(bones)
    target = np.zeros((n, len(names)))
    strength = np.full(n, 0.035)

    def pin(mask, name, weight=1.0):
        target[mask] = 0
        target[mask, names.index(name)] = 1
        strength[mask] = weight

    pin(h >= hips[2] - 13, "Hips", 0.38)
    pin(h < hips[2] - 13, "Chest", 0.45)
    # Avoid assigning legs to the continuous skirt.
    for side, sign, arm in (("R", -1, right), ("L", 1, left)):
        shoulder, elbow, hand = arm
        foot = (sign * (x - hips[0]) > 2) & (abs(x - hips[0]) < 59) & (y < hips[1] + 21)
        if role == "queen":
            foot &= False  # No exposed legs below the continuous skirt.
        if role in ("bishop", "king"):
            foot &= h > (244 if role == "bishop" else 224)
        if role == "knight":
            foot &= y < 159
        pin(foot & (h > hips[2] + 3), "Thigh" + side, 1.3)
        pin(foot & (h > 234), "Shin" + side, 1.5)
        pin(foot & (h > 252), "Foot" + side, 2)
        reach = (sign * (x - shoulder[0]) > -6) & (h > shoulder[2] - 10) & (h < max(hand[2], elbow[2]) + 13)
        reach &= (y < shoulder[1] + 10) & (sign * (x - hand[0]) < 22)
        if role == "queen":
            reach &= y < 119
        pin(reach, "Arm" + side, 1.6)
        pin(reach & ((h > elbow[2] - 2) | (y < elbow[1] - 5)), "Forearm" + side, 1.6)
        pin(np.linalg.norm(coords - hand, axis=1) < 14, "Grip" + side, 4)
    pin(h < neck[2] - 1, "Head", 3)
    if role == "queen":
        pin((y > 142) & (h < 164), "Head", 0.35)
        pin((y > 142) & (h >= 164) & (h < 202), "Chest", 0.12)
    if role == "king":
        pin((x < 88) & (y < 128) & ((h < 151) | (abs(x - 64 - 0.12 * (h - 162)) < 10)), "GripR", 12)
    elif role == "bishop":
        pin((x < 91) & (h < 160) | ((abs(x - 82 - 0.25 * (h - 170)) < 11) & (y < 141)), "GripR", 12)
        pin((x > 151) & (h < 196) & (h > 140) & (y < 111), "GripL", 20)
    elif role == "pawn":
        pin((x < 108) & (h > 163) & (h < 232) & (y < 133), "GripR", 8)
        pin((x > 164) & (h > 163) & (h < 216) & (y < 114), "GripL", 18)
    elif role == "knight":
        pin((x < 118) & (y < 111) & ((h < 153) | (abs(x - 92 - 0.08 * (h - 170)) < 10)), "GripR", 12)

    a, b = index[np.array([e.vertices[:] for e in mesh.edges])].T
    weights = 12 / np.maximum(np.linalg.norm(coords[a] - coords[b], axis=1), 1)
    adj = coo_matrix((weights, (a, b)), shape=(n, n)).tocsr()
    adj = adj + adj.T

    def section(mask):
        sub = adj.multiply(mask[:, None]).multiply(mask[None, :])
        sub.eliminate_zeros()
        return connected_components(sub, directed=False)[1]

    # The spear can overlap the muzzle in both projections. Separate by
    # connected surface above the hand, including the entire mane and ears.
    if role in ("knight", "bishop", "king"):
        top = section(h < neck[2] - 1)
        head = top == np.bincount(top).argmax()
        pin(head, "Head", 5)
        pin(top == top[np.where(h < neck[2] - 1, x, 999).argmin()], "GripR", 15)
    if role in ("king", "bishop", "pawn"):
        bottom = section(h > 200)
        point = {"king": (75, 111, 262), "bishop": (103, 128, 258), "pawn": (78, 127, 226)}[role]
        pin(bottom == bottom[np.linalg.norm(coords - point, axis=1).argmin()], "GripR", 14)
    if role == "rook":
        _, parts = connected_components(adj, directed=False)
        pin(parts == parts[y.argmin()], "GripL", 30)
    laplace = diags(adj.sum(axis=1).A1 + strength) - adj
    result = spsolve(laplace, target * strength[:, None])
    # Lock the face, crown and rigid accessories. Limit to four weights on mobile.
    # Diffuse boundaries but leave the interiors perfectly rigid.
    for _ in range(9):
        result = 0.5 * result + 0.5 * (adj @ result) / np.maximum(adj.sum(axis=1).A, 1e-6)
    rigid = (result.max(axis=1) > 0.985) | ((h < neck[2] - 12) & (target[:, 2] > 0))
    result[rigid] = np.eye(len(names))[result[rigid].argmax(axis=1)]

    # Transfer only torso weights. Never move props or pull on the head or boots.
    def fade(value):
        u = np.clip(value, 0, 1)
        return u * u * (3 - 2 * u)

    back, seam, hem, span, _ = DRAPE[role]
    lateral = (x - hips[0]) / span
    depth = fade((y - back + 5) / 23)
    if role in ("king", "bishop", "rook"):
        depth = np.maximum(depth, fade((abs(lateral) - 0.68) / 0.25) * fade((y - 119) / 28))
    cloth = depth * fade((h - seam) / (hem - seam))
    if role in ("king", "knight", "rook"):
        # Feet and the cloak can share vertices where the model was fused.
        cloth *= 1 - fade((h - 205) / 38) * fade((back + 34 - y) / 31) * fade((74 - abs(x - hips[0])) / 27)
    # Smooth the mask on the surface, not across gaps between cloak and body.
    for _ in range(6):
        cloth = 0.5 * cloth + 0.5 * (adj @ cloth) / np.maximum(adj.sum(axis=1).A1, 1e-6)
    torso = [names.index("Hips"), names.index("Chest")]
    cloth *= fade((result[:, torso].sum(axis=1) - 0.2) / 0.8)
    influence = result[:, torso].sum(axis=1) * cloth
    result[:, torso] *= 1 - cloth[:, None]
    left = fade(lateral / 0.84)
    right = fade(-lateral / 0.84)
    for panel, part in (("L", left), ("Middle", 1 - left - right), ("R", right)):
        result[:, names.index("Hem" + panel)] = part * influence
    if role == "queen":
        locks = fade((y - 151) / 32) * fade((h - 127) / 40) * fade((205 - h) / 32)
        for joint in ("Head", "Chest"):
            amount = result[:, names.index(joint)] * locks
            result[:, names.index(joint)] -= amount
            result[:, names.index("Locks")] += amount
    result[result < 0.003] = 0
    np.put_along_axis(result, result.argsort(axis=1)[:, :-4], 0, axis=1)
    result /= result.sum(axis=1, keepdims=True)
    return result[index]


def rig(role, obj):
    obj.name = role.title() + "Body"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mesh = obj.data
    v = np.array([p.co[:] for p in mesh.vertices])
    if role == "knight":
        v[:, :2] = np.column_stack((-v[:, 1], v[:, 0]))
    v -= (v.max(axis=0) + v.min(axis=0)) * 0.5
    v /= np.ptp(v[:, 2])
    points = v * (252, 252, -252) + 140
    for p, co in zip(mesh.vertices, v):
        p.co = co + (0, 0, 0.5)
    mesh.update()
    bones = layout(role)
    weights = skin(mesh, role, points, bones)
    arm = bpy.data.armatures.new("Chibi")
    skeleton = bpy.data.objects.new("ChibiRig", arm)
    bpy.context.collection.objects.link(skeleton)
    bpy.context.view_layer.objects.active = skeleton
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (a, b, parent) in bones.items():
        bone = arm.edit_bones.new(name)
        bone.head, bone.tail = [(np.array(p) - (140, 140, 266)) / (252, 252, -252) for p in (a, b)]
        if parent:
            bone.parent = arm.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.parent = skeleton
    obj.modifiers.new("Skin", "ARMATURE").object = skeleton
    for name, column in zip(bones, weights.T):
        group = obj.vertex_groups.new(name=name)
        for i in np.flatnonzero(column):
            group.add([int(i)], float(column[i]), "REPLACE")
    return skeleton


# Local joint deltas expressed in character axes. The board owns world travel.
def pose(skeleton, role, action, t):
    def turn(name, pitch=0, tilt=0, yaw=0):
        bone = skeleton.pose.bones[name]
        bind = bone.bone.matrix_local.to_quaternion()
        delta = Euler(tuple(map(radians, (pitch, tilt, yaw)))).to_quaternion()
        bone.rotation_quaternion = bind.inverted() @ delta @ bind

    def ease(a, b):
        u = np.clip((t - a) / (b - a), 0, 1)
        return u * u * (3 - 2 * u)

    for bone in skeleton.pose.bones:
        bone.rotation_quaternion = (1, 0, 0, 0)
        bone.location = (0, 0, 0)
    drop = 0
    cycle = 2 * pi * t
    heavy = role in ("rook", "king")
    robe = role in ("queen", "bishop")
    if action == "Idle":
        breath = sin(2 * cycle + 0.21 * sin(cycle))
        shift = sin(cycle) ** 3
        glance = ease(0.14, 0.22) - ease(0.31, 0.42) - 0.68 * (ease(0.62, 0.70) - ease(0.76, 0.89))
        gesture = ease(0.13, 0.33) - ease(0.44, 0.68)
        echo = ease(0.61, 0.73) - ease(0.78, 0.95)
        drop = 0.005 * (1 - cos(2 * cycle))
        turn("Hips", 0, 1.3 * shift, 1.6 * shift)
        turn("Chest", 1.65 * breath, -0.75 * shift, 2.3 * shift)
        turn("Head", -2.2 * breath, 1.6 * shift, (6 if heavy else 10) * glance)
        turn("ArmL", 2.5 * breath, 1.6 * breath)
        turn("ArmR", -2 * breath, -1.3 * breath)
        turn("ForearmL", -2.5 * breath)
        if role == "pawn":
            turn("ArmL", -22 * gesture, -10 * gesture, 9 * gesture)
            turn("GripL", -15 * gesture, 18 * gesture)
            turn("ArmR", -20 * echo, 5 * echo)
            turn("Head", 7 * gesture, 0, 10 * glance)
        elif role == "rook":
            turn("ArmL", -24 * gesture, 8 * gesture, -9 * gesture)
            turn("ForearmL", -9 * gesture)
            turn("GripL", 29 * gesture)
            turn("Chest", 5 * gesture + breath, -2 * shift, -8 * gesture)
        elif role == "bishop":
            turn("Head", 16 * gesture - 2 * breath, 3 * gesture, 5 * glance - 9 * gesture)
            turn("ArmL", -10 * gesture)
            turn("ForearmL", -10 * gesture)
            turn("GripL", 13 * gesture)
        elif role == "king":
            turn("ArmR", -18 * gesture, 9 * gesture)
            turn("ForearmR", -8 * gesture + 5 * echo)
            turn("GripR", 23 * gesture, -14 * gesture + 6 * echo)
            turn("Head", 6 * gesture, 0, 12 * gesture)
        elif role == "knight":
            turn("Head", 13 * gesture - 6 * echo - 2 * breath, -4 * gesture, 9 * glance)
            turn("Chest", 6 * gesture - 3 * echo, 4 * shift, 7 * shift)
            turn("ArmR", -10 * echo, 4 * gesture)
            drop += .018 * gesture
        else:
            turn("ArmL", -19 * gesture, -13 * gesture)
            turn("ArmR", -15 * echo, 13 * echo)
            turn("ForearmL", -10 * gesture, 5 * breath)
            turn("ForearmR", -9 * echo, -5 * gesture)
    elif action == "Stride":
        envelope = sin(pi * t)
        step = sin(cycle) * envelope
        rise = envelope * sin(cycle) ** 2
        drop = -0.019 * rise
        turn("Chest", (4 if heavy else 7) * envelope, 3 * step, (3 if robe else 7) * step)
        turn("Head", -4 * envelope, -2 * step, -5 * step)
        for side, sign in (("R", 1), ("L", -1)):
            swing = sign * step
            bend = max(0, swing)
            turn("Thigh" + side, -(9 if robe else 27) * swing - 8 * bend)
            turn("Shin" + side, (12 if robe else 36) * bend)
            turn("Foot" + side, -12 * bend)
            turn("Arm" + side, (6 if heavy else 11) * swing)
            turn("Forearm" + side, -7 * max(0, -swing))
        if role == "rook":
            turn("ArmL", -6 * envelope, 2 * step)
        elif role == "knight":
            turn("ForearmR", 9 * envelope)
            turn("ThighL", -21 * envelope)
            turn("ShinL", 32 * envelope)
        elif role == "king":
            turn("ArmR", -4 * envelope, 2 * step)
        elif role == "bishop":
            turn("ArmL", -4 * envelope)
            turn("ForearmL", -3 * envelope)
        elif role == "queen":
            turn("ArmL", -6 * envelope, 8 * envelope)
            turn("ArmR", -6 * envelope, -8 * envelope)
        else:
            turn("ArmR", -7 * envelope, -2 * step)
    elif action == "Attack":
        # Wind up, strike at 55%, hold very briefly and recover.
        release = {"rook": 0.40, "pawn": 0.39, "queen": 0.29, "king": 0.36, "knight": 0.34, "bishop": 0.32}[
            role
        ]
        wind = ease(0, release - 0.06) - ease(release, 0.54)
        hit = ease(release, 0.55) - ease(0.64, 1)
        follow = ease(0.52, 0.68) - ease(0.68, 0.98)
        drive = hit - wind
        drop = (0.035 if heavy else 0.022) * wind + 0.016 * follow
        if role == "king":
            twist, lean = 18, 13
            turn("ArmR", -36 * wind + 9 * hit, 14 * wind, 9 * hit)
            turn("ForearmR", -12 * wind + 7 * hit)
            turn("GripR", 42 * wind + 18 * hit, -17 * wind)
            turn("ArmL", -18 * hit, -10 * wind)
        elif role == "queen":
            twist, lean = 7, 10
            for side, sign in (("R", 1), ("L", -1)):
                turn("Arm" + side, -19 * wind - 36 * hit, sign * (23 * hit - 8 * wind), sign * 12 * wind)
                turn("Forearm" + side, -14 * wind - 6 * hit, sign * 7 * follow)
                turn("Grip" + side, 12 * hit, sign * 12 * hit)
        elif role == "rook":
            twist, lean = -21, 18
            turn("ArmL", -19 * wind - 42 * hit, 5 * wind, -10 * drive)
            turn("ForearmL", -12 * wind + 10 * hit)
            turn("GripL", 37 * wind + 16 * hit)
            turn("ArmR", -15 * wind + 19 * hit, -7 * follow)
        elif role == "bishop":
            twist, lean = 22, 10
            turn("ArmR", -24 * wind - 17 * hit, 21 * wind - 9 * hit, 12 * drive)
            turn("ForearmR", -9 * wind + 8 * follow)
            turn("GripR", 25 * wind + 44 * hit, -29 * wind + 18 * hit)
            turn("ArmL", -11 * wind - 5 * hit)
            turn("ForearmL", -8 * wind)
        elif role == "knight":
            twist, lean = 22, 16
            turn("ArmR", 14 * wind - 32 * hit, 9 * wind, 9 * hit)
            turn("ForearmR", 18 * hit - 9 * wind)
            turn("ArmL", 21 * drive, -10 * wind)
            turn("GripR", 66 * hit - 12 * wind)
        else:
            twist, lean = -26, 13
            turn("ArmL", -38 * wind - 14 * hit, -22 * wind + 15 * hit, -24 * drive)
            turn("ForearmL", -14 * wind - 8 * hit, 9 * follow)
            turn("ArmR", -16 * wind - 9 * hit, 5 * hit)
            turn("GripL", -14 * wind + 28 * hit, -23 * wind + 18 * hit, -12 * hit)
        turn("Chest", lean * drive, -4 * drive, twist * drive)
        turn("Head", -lean * 0.5 * drive + 3 * follow, 2 * drive, -twist * 0.62 * drive)
        turn("ThighR", -9 * wind - 10 * hit)
        turn("ThighL", -10 * wind + 9 * hit)
        turn("ShinR", 16 * wind + 8 * hit)
        turn("ShinL", 16 * wind)
    elif action == "Defeat":
        recoil = ease(0, 0.28) - ease(0.28, 0.8)
        fall = ease(0.24, 1)
        drop = (0.045 if robe else 0.09) * fall
        turn("Hips", -8 * recoil + 15 * fall, 12 * fall)
        turn("Chest", -13 * recoil + 14 * fall, -6 * recoil, 10 * recoil)
        turn("Head", -6 * recoil + 9 * fall, -6 * fall)
        for side, sign in (("R", -1), ("L", 1)):
            turn("Arm" + side, -11 * recoil + 6 * fall, sign * 12 * recoil)
            turn("Forearm" + side, -8 * recoil)
            turn("Thigh" + side, -38 * fall)
            turn("Shin" + side, 60 * fall)
    # Follow-through in three overlapping panels. The garment is driven by
    # baked joints so no per-character cloth simulation is needed on mobile.
    response = DRAPE[role][-1]
    for panel, side in (("R", -1), ("Middle", 0), ("L", 1)):
        lag = side * 0.52
        if action == "Idle":
            gust = sin(3 * cycle - lag) + 0.42 * sin(5 * cycle - 1.7 * lag)
            flutter = 3.6 * gust + 1.6 * sin(cycle)
            sway = 3.2 * sin(2 * cycle - lag)
        elif action == "Stride":
            flutter = envelope * (9 + 3 * sin(2 * cycle - lag))
            sway = 5 * step
        elif action == "Attack":
            flutter = 9 * (ease(0.18, 0.50) - ease(0.55, 0.78)) + 3 * follow * sin(2 * cycle - lag)
            sway = -twist * 0.32 * drive + 4 * follow
        else:
            flutter = 10 * recoil - 3 * fall
            sway = -5 * recoil
        turn("Hem" + panel, response * flutter, response * sway, side * flutter * 0.28)
    if role == "queen":
        turn("Locks", 0.4 * flutter, 0.55 * sway, -0.3 * sway)
    hip = skeleton.pose.bones["Hips"]
    hip.location = hip.bone.matrix_local.to_quaternion().inverted() @ Vector((0, 0, -drop))


CLIPS = {"Idle": 126, "Stride": 16, "Attack": 40, "Defeat": 12}


def bake(role, source):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source), use_anim=False)
    (obj,) = bpy.context.selected_objects
    if os.environ.get("CHIBI_MOBILE_RIG") == "1":
        obj.data.calc_loop_triangles()
        count = len(obj.data.loop_triangles)
        target = MOBILE_TRIANGLES[role]
        if count > target:
            modifier = obj.modifiers.new("Mobile simplification", "DECIMATE")
            modifier.ratio = target / count
            modifier.use_collapse_triangulate = True
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        obj.data.calc_loop_triangles()
        print(f"Mobile {role}: {count} -> {len(obj.data.loop_triangles)} triangles", flush=True)
    skeleton = rig(role, obj)
    scene = bpy.context.scene
    scene.render.fps = 30
    anim = skeleton.animation_data_create()
    for name, frames in CLIPS.items():
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        anim.action = action
        for frame in range(frames + 1):
            pose(skeleton, role, name, frame / frames)
            for b in skeleton.pose.bones:
                b.keyframe_insert(data_path="rotation_quaternion", frame=frame)
            skeleton.pose.bones["Hips"].keyframe_insert(data_path="location", frame=frame)
    anim.action = None
    pose(skeleton, role, "Idle", 0)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(OUTPUT / (role + ".fbx")),
        object_types={"MESH", "ARMATURE"},
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_simplify_factor=0.12,
        use_custom_props=False,
        apply_scale_options="FBX_SCALE_UNITS",
        path_mode="STRIP",
    )
    return obj, skeleton


if __name__ == "__main__":
    OUTPUT.mkdir(exist_ok=True)
    for role in LANDMARKS:
        source = SOURCE / ("chess-white-king/king.fbx" if role == "king" else role + ".fbx")
        bake(role, source)
