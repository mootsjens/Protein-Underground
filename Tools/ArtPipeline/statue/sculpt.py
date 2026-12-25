"""The crew's statue: one continuous body, posed in a front double biceps.
Base mesh, shape targets and skin weights: MakeHuman / MPFB2, CC0 1.0. Coordinates: x = their left, y = up, z = front (decimetres)."""
import gzip, json, sys, os
import numpy as np
D = os.environ['MPFB']

def load_obj():
    v, faces, g = [], [], None
    for l in open(f'{D}/3dobjs/base.obj'):
        p = l.split()
        if not p: continue
        if p[0] == 'v': v.append([float(x) for x in p[1:4]])
        elif p[0] == 'g': g = p[1]
        elif p[0] == 'f': faces.append((g, [int(x.split('/')[0]) - 1 for x in p[1:]]))
    return np.array(v), faces
V, F = load_obj()

def target(name, w):
    path = f'{D}/targets/{name}.target.gz'
    for l in gzip.open(path, 'rt'):
        p = l.split()
        if len(p) == 4 and p[0][0] != '#': V[int(p[0])] += w * np.array([float(x) for x in p[1:]])

def both(folder, name, w):
    for s in 'lr': target(f'{folder}/{s}-{name}', w)

def shape():
    target('macrodetails/caucasian-male-young', 1)
    target('macrodetails/universal-male-young-maxmuscle-averageweight', .6)
    target('macrodetails/universal-male-young-maxmuscle-maxweight', .4)
    target('macrodetails/proportions/male-young-maxmuscle-averageweight-idealproportions', .9)
    both('arms', 'upperarm-muscle-incr', .9)
    both('arms', 'upperarm-shoulder-muscle-incr', .8)
    both('arms', 'lowerarm-muscle-incr', .9)
    both('legs', 'upperleg-muscle-incr', .9)
    both('legs', 'lowerleg-muscle-incr', .9)
    target('torso/torso-muscle-dorsi-incr', .1)
    target('torso/torso-vshape-incr', .35)
    target('stomach/stomach-tone-incr', 1)
    target('pelvis/pelvis-tone-incr', .6)
    target('chin/chin-width-incr', .4); target('chin/chin-prominent-incr', .4)
    both('hands', 'hand-scale-incr', .35)

groups = {}
for g, f in F: groups.setdefault(g, set()).update(f)
def joint(name): return V[sorted(groups[name])].mean(0)

def norm(a): return a / np.linalg.norm(a)
def frame(d, up):
    d = norm(np.array(d, float)); up = np.array(up, float); up = norm(up - d * (up @ d))
    return np.stack([d, up, np.cross(d, up)], 1)
def rot(axis, deg):
    a = norm(np.array(axis, float)); t = np.radians(deg); K = np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K
def quat(R):
    from scipy.spatial.transform import Rotation
    return Rotation.from_matrix(R).as_quat()   # xyzw
def qmul(a, b):
    ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz], -1)

JOINTS = {}
def pose(P):
    """Returns posed vertices. Dual quaternions, so bent joints keep their volume."""
    rig = json.load(open(f'{D}/rigs/standard/rig.game_engine.json')); rig = rig.get('bones', rig)
    wts = json.load(open(f'{D}/rigs/standard/weights.game_engine.json')); wts = wts.get('weights', wts)
    def end(b, k):
        e = rig[b][k]; c = e.get('cube_name')
        return joint(c) if c else V[e['vertex_index']] if 'vertex_index' in e else V[e['vertex_indices']].mean(0) if 'vertex_indices' in e else None
    head = {b: end(b, 'head') for b in rig}; tail = {b: end(b, 'tail') for b in rig}
    order, todo = [], list(rig)
    while todo:
        for b in list(todo):
            p = rig[b]['parent']
            if not p or p in order: order.append(b); todo.remove(b)
    R, pos, twist = {}, {}, {}
    fwd, upv = np.array([0, 0, 1.]), np.array([0, 1., 0])
    side = lambda b: 1 if b.endswith('_l') else -1
    for b in order:
        p = rig[b]['parent']
        if not p: R[b] = np.eye(3); pos[b] = head[b] + P.get('root', np.zeros(3)); continue
        pos[b] = pos[p] + R[p] @ (head[b] - head[p])
        R[b] = R[p]
        s = side(b); n = b[:-2] if b[-2:] in ('_l', '_r') else b
        m = np.array([s, 1, 1])
        key = n if n in P else b
        if key not in P: continue
        spec = P[key]; rest = tail[b] - head[b]
        if spec[0] == 'aim':              # absolute direction and which way its front faces
            _, d, f = spec
            R[b] = frame(m * d, m * f) @ frame(rest, fwd).T
        elif spec[0] == 'turn':           # turn on top of the parent, about world axes
            ax = np.array(spec[1], float); ax = ax * np.array([1, s, s])
            R[b] = R[p] @ rot(ax, spec[2])
        elif spec[0] == 'aimp':           # absolute direction, no twist against the parent
            d0 = norm(R[p] @ rest); d1 = norm(m * np.array(spec[1], float)); ax = np.cross(d0, d1); l = np.linalg.norm(ax)
            Q = rot(ax, np.degrees(np.arctan2(l, d0 @ d1))) if l > 1e-6 else np.eye(3)
            R[b] = Q @ R[p]
            if len(spec) > 2: twist[b] = (d1, spec[2] * s)
        elif spec[0] == 'flat':           # as in the rest pose, only turned: soles on the ground
            R[b] = rot((0, 1, 0), spec[1] * s)
        elif spec[0] == 'hand':           # in the hand's own directions: towards the little finger, out of the palm, along the fingers
            h = b[-1]; f0 = norm(tail[f'hand_{h}'] - head[f'hand_{h}']); a0 = head[f'pinky_01_{h}'] - head[f'index_01_{h}']
            f0 = norm(head[f'middle_01_{h}'] - head[f'hand_{h}']); a0 = norm(a0 - f0 * (a0 @ f0)); p0 = np.cross(a0, f0) * s
            d1 = norm(R[f'hand_{h}'] @ (np.stack([a0, p0, f0], 1) @ np.array(spec[1], float))); d0 = norm(R[p] @ rest)
            ax = np.cross(d0, d1); R[b] = rot(ax, np.degrees(np.arctan2(np.linalg.norm(ax), d0 @ d1))) @ R[p]
        elif spec[0] == 'curl':           # finger: about the knuckle line
            h = b[-1]; ax = norm(head[f'pinky_01_{h}'] - head[f'index_01_{h}']) * s
            Q = np.eye(3)
            if n != 'hand':               # close the fingers side by side first, or they'd fan out of the fist
                k = n[:-3]; f0 = norm(tail[f'{k}_03_{h}'] - head[f'{k}_01_{h}'])
                if n.endswith('01'):
                    m0 = norm(tail[f'middle_03_{h}'] - head[f'middle_01_{h}']); side_ = f0 @ ax - .5 * (m0 @ ax)
                    c = np.cross(ax, f0); Q = rot(c, np.degrees(np.arcsin(side_)))
                    if abs((Q @ f0) @ ax) > abs(f0 @ ax): Q = Q.T
                ax = norm(ax - f0 * (ax @ f0))
            R[b] = R[p] @ Q @ rot(ax, spec[1])
    # forearms: the turn of the hand is spread along them
    n = len(V); Q0 = np.zeros((n, 4)); QE = np.zeros((n, 4)); ref = None
    acc = {}
    for b in order:
        w = np.zeros(n)
        if b not in wts: continue
        for i, x in wts[b]: w[int(i)] = x
        acc[b] = w
    hand_t = {}
    for b, (ax, deg) in twist.items():
        T = rot(ax, deg)
        for c in order:                    # everything hanging off the forearm turns along
            q, up_ = c, False
            while q:
                if q == b: up_ = c != b; break
                q = rig[q]['parent']
            if up_:
                pos[c] = pos[b] + T @ (pos[c] - pos[b]); R[c] = T @ R[c]
        hand_t[b] = (ax, deg)
    for b in order: JOINTS[b] = pos[b]
    for b in order: JOINTS[b + '.end'] = pos[b] + R[b] @ (tail[b] - head[b])
    total = sum(acc.values())
    for b, w in acc.items():
        idx = np.nonzero(w)[0]
        if not len(idx): continue
        q = np.repeat(quat(R[b])[None], len(idx), 0)
        if b in hand_t:
            ax, deg = hand_t[b]; L = tail[b] - head[b]
            t = np.clip(((V[idx] - head[b]) @ L) / (L @ L), 0, 1); a = np.radians(deg) * t / 2
            q = qmul(np.concatenate([ax * np.sin(a)[:, None], np.cos(a)[:, None]], 1), q)
        from scipy.spatial.transform import Rotation
        t = pos[b] - Rotation.from_quat(q).apply(np.repeat(head[b][None], len(idx), 0))
        qe = .5 * qmul(np.concatenate([t, np.zeros((len(idx), 1))], 1), q)
        sgn = np.where((Q0[idx] * q).sum(1) < 0, -1, 1)[:, None]
        Q0[idx] += w[idx, None] * sgn * q; QE[idx] += w[idx, None] * sgn * qe
    ok = total > 1e-6
    out = V.copy(); N = np.linalg.norm(Q0[ok], axis=1, keepdims=True); r = Q0[ok] / N; e = QE[ok] / N
    from scipy.spatial.transform import Rotation
    con = r * [-1, -1, -1, 1]
    out[ok] = Rotation.from_quat(r).apply(V[ok]) + 2 * qmul(e, con)[:, :3]
    return out, pos, R

POSE = {
    'spine_02': ('turn', (1, 0, 0), -5), 'spine_03': ('turn', (1, 0, 0), -5), 'neck_01': ('turn', (1, 0, 0), 5), 'head': ('turn', (1, 0, 0), 3),
    'clavicle': ('turn', (0, 0, 1), 16),
    'upperarm': ('aim', (1, .16, .12), (0, 1, .25)),
    'lowerarm': ('aimp', (-.42, 1, .10), -62),
    'thigh_l': ('aim', (.20, -1, .10), (.22, .05, 1)), 'thigh_r': ('aim', (.24, -1, -.04), (.30, 0, 1)),
    'calf_l': ('aimp', (.10, -1, -.10)), 'calf_r': ('aimp', (.13, -1, -.10)),
    'foot_l': ('flat', 14), 'foot_r': ('flat', 20), 'ball': ('flat', 14),
}
for f, a in dict(index=(76, 88, 48), middle=(78, 90, 48), ring=(80, 90, 48), pinky=(82, 88, 48)).items():
    for i, d in enumerate(a): POSE[f'{f}_0{i+1}'] = ('curl', d)
POSE.update({'hand': ('curl', 22), 'thumb_01': ('hand', (.1, .7, .7)), 'thumb_02': ('hand', (.55, .45, .7)), 'thumb_03': ('hand', (.95, .1, .3))})
