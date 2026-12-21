"""parts.npz -> bavara.bytes : nokta/yay (node-beam) iskeleti, carpisma noktalari, kaplama agirliklari."""
import sys, struct, numpy as np
from scipy.spatial import cKDTree
d = np.load(sys.argv[1]); P, N, U, M, A, S = [d[k] for k in 'PNUMAS']
rng = np.random.default_rng(7); DT = 1 / 2000.

node = []      # x,y,z,m,part
tag = {}
def nd(x, y, z, m, part=0, t=None):
    node.append([x, y, z, m, part]); i = len(node) - 1
    if t: tag[t] = i
    return i
def ndm(x, y, z, m, part=0, t=None):
    """sol(-x)/sag(+x) ayna cift"""
    return nd(-x, y, z, m, part, t and t + 'L'), nd(x, y, z, m, part, t and t + 'R')

# ---- sasi
for z, ax, ay, e in ((2.10, .58, .62, 'f0'), (1.78, .66, .72, 'f1'), (1.43, .62, .77, 'f2'), (1.08, .72, .84, 'f3')):
    ndm(.42, .25, z, 9, 0, e + 'RL'); ndm(.42, .50, z, 8, 0, e + 'RM'); ndm(ax, ay, z, 7, 0, e + 'AP')
ndm(.42, .352, 1.23, 13, 0, 'rackF'); ndm(.42, .371, -1.627, 13, 0, 'rackR')
for i, z in enumerate((1.68, 1.12)):
    ndm(.20, .28, z, 30, 0, 'eng%dL_' % i); ndm(.20, .66, z, 28, 0, 'eng%dH_' % i)
for i, z in enumerate((.80, .40, 0., -.38, -.80, -1.12)):
    ndm(.30, .16, z, 19, 0, 'fl%d' % i); ndm(.80, .19, z, 15, 0, 'si%d' % i)
ndm(.86, .19, 1.0, 7, 0, 'sf'); ndm(.74, .88, .80, 9, 0, 'Am'); ndm(.32, .88, .82, 7, 0, 'cw')
ndm(.66, 1.13, .42, 5, 0, 'Ah'); ndm(.56, 1.33, .10, 5, 0, 'At')
ndm(.80, .84, -.38, 7, 0, 'Bm'); ndm(.62, 1.35, -.42, 6, 0, 'Bt')
ndm(.60, 1.32, -1.05, 5, 0, 'Ct'); ndm(.70, 1.10, -1.55, 5, 0, 'Cm')
nd(0, 1.40, .06, 4, 0, 'r0'); nd(0, 1.42, -.45, 4, 0, 'r1'); nd(0, 1.38, -1.12, 4, 0, 'r2')
ndm(.80, .84, -1.18, 7, 0, 'Qm'); nd(0, .92, -1.40, 7, 0, 'ps')
for z, ax, ay, e in ((-1.10, .72, .62, 'r0'), (-1.43, .66, .80, 'b0'), (-1.80, .72, .82, 'b1'), (-2.15, .66, .72, 'b2')):
    ndm(.42, .27, z, 12, 0, e + 'RL'); ndm(.42, .52, z, 10, 0, e + 'RM')
    if e != 'r0': ndm(ax, ay, z, 8, 0, e + 'AP')
ndm(.88, .74, -1.62, 5, 0, 'Qo'); ndm(.62, 1.02, -1.95, 5, 0, 'Qs')
nF = len(node)

# ---- poryalar (4 noktali dortyuzlu)
hubs = []
for w in range(4):
    sx = 1 if w % 2 else -1; z = 1.427 if w < 2 else -1.43
    hubs.append([nd(sx * .71, .50, z + .02, 11, 17 + w), nd(sx * .73, .17, z + .02, 12, 17 + w), nd(sx * .69, .31, z - .197, 10, 17 + w), nd(sx * .95, .32, z, 10, 17 + w)])

# ---- paneller
area = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) / 2
fn = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); fn /= np.linalg.norm(fn, axis=1)[:, None] + 1e-12
nm = N.mean(1); nm /= np.linalg.norm(nm, axis=1)[:, None] + 1e-9
def surf(mask, n):
    ids = np.nonzero(mask)[0]; t = rng.choice(ids, n, p=area[ids] / area[ids].sum()); r = rng.random((n, 2)); r = np.where(r.sum(1)[:, None] > 1, 1 - r, r)
    return P[t, 0] + (P[t, 1] - P[t, 0]) * r[:, :1] + (P[t, 2] - P[t, 0]) * r[:, 1:], nm[t], t
def fps(Q, seeds, sp):
    sel = list(seeds); dist = np.full(len(Q), 1e9)
    if not sel: sel = [0]
    for s in sel: dist = np.minimum(dist, np.linalg.norm(Q - Q[s], axis=1))
    while dist.max() > sp:
        s = int(dist.argmax()); sel.append(s); dist = np.minimum(dist, np.linalg.norm(Q - Q[s], axis=1))
    return sel
sm = lambda *pts: [(-p[0], p[1], p[2]) for p in pts if p[0]] + [tuple(p) for p in pts]
# parca: kutle, aralik, ic katman, menteseler(nokta,kopma N), kilitler
PAN = {
 1: dict(m=17, sp=.25, back=.06, hinge=sm((.60, .95, .80)), hF=5200, latch=[(-.18, .77, 2.10), (.18, .77, 2.10)], lF=2300),
 2: dict(m=15, sp=.24, back=.07, hinge=[], hF=0, latch=sm((.88, .55, 1.86), (.60, .30, 2.15), (.30, .72, 2.20), (.60, .15, 2.0)), lF=2000),
 3: dict(m=15, sp=.25, back=.07, hinge=[], hF=0, latch=sm((.88, .62, -1.72), (.55, .30, -2.4), (.40, .55, -2.4), (.80, .30, -1.9)), lF=2000),
 4: dict(m=15, sp=.24, back=.06, hinge=sm((.52, 1.05, -1.95)), hF=5000, latch=[(-.12, .66, -2.38), (.12, .66, -2.38)], lF=2600)}
for i in range(4):
    sg = 1 if i % 2 else -1
    z0, z1 = (.70, -.33) if i < 2 else (-.40, -1.22)
    PAN[5 + i] = dict(m=27, sp=.25, back=.09, hinge=[(sg * .92, .38, z0), (sg * .90, .84, z0)], hF=8500, latch=[(sg * .92, .66 if i < 2 else .72, z1)], lF=4000)
for i in range(2):
    sg = 1 if i else -1
    PAN[9 + i] = dict(m=1.6, sp=.14, back=.05, hinge=[], hF=0, latch=[(sg * .78, .97, .42), (sg * .80, 1.0, .50), (sg * .78, .94, .36)], lF=900)
    PAN[11 + i] = dict(m=8, sp=.24, back=.05, hinge=[], hF=0, latch=[(sg * .74, .93, .80), (sg * .66, .86, 1.45), (sg * .91, .35, .82), (sg * .62, .78, 1.80), (sg * .90, .60, 1.80)], lF=2400)

beam = []  # a,b,tip,k,c,akma,kopma,grup
# tipler: 0 normal 1 destek(yalniz basma) 2 ip(yalniz cekme) 3 yay-amortisor 4 rot
mounts = []
def X(i): return np.array(node[i][:3])
panel_nodes = {}
OUTM = (0, 1, 2, 5)
for p, q in PAN.items():
    Q, nn, _ = surf((A == p) & np.isin(M, OUTM + ((6,) if 5 <= p <= 8 else ())), 9000)
    seeds = [int(np.linalg.norm(Q - np.array(h), axis=1).argmin()) for h in q['hinge'] + q['latch']]
    seeds = list(dict.fromkeys(seeds)); sel = fps(Q, seeds, q['sp']); ctr = Q.mean(0)
    skin = [nd(*Q[s], 1, p) for s in sel]
    bsel = fps(Q, [sel[len(seeds)] if len(sel) > len(seeds) else sel[0]], q['sp'] * 1.45); back = []
    for s in bsel:
        near = np.linalg.norm(Q - Q[s], axis=1) < .1; n = nn[near].mean(0); n /= np.linalg.norm(n) + 1e-9
        back.append(nd(*(Q[s] - n * q['back']), 1, p))
    allp = skin + back
    for i in allp: node[i][3] = q['m'] / len(allp)
    panel_nodes[p] = (skin, back, seeds, nn[sel])
XA = lambda: np.array([n[:3] for n in node])
pos = XA(); mass = np.array([n[3] for n in node]); part = np.array([n[4] for n in node])

def B(a, b, t, kr, c, y, br, g):
    beam.append([a, b, t, kr, c, y, br, g])
seen = set()
def link(a, b, *r):
    if a == b or (min(a, b), max(a, b)) in seen: return
    seen.add((min(a, b), max(a, b))); B(a, b, *r)

# sasi yaylari
eng = [i for t, i in tag.items() if t.startswith('eng')]
def frame_yield(a, b):
    z = (pos[a, 2] + pos[b, 2]) / 2; y = (pos[a, 1] + pos[b, 1]) / 2
    if z > 1.6: v = 15000
    elif z > 1.2: v = 27000
    elif z > .95: v = 44000
    elif z > -1.3: v = 88000 if abs(pos[a, 2] - pos[b, 2]) > abs(pos[a, 0] - pos[b, 0]) else 42000
    elif z > -1.6: v = 36000
    else: v = 17000
    if y > 1.0 and z > -1.4: v = 32000
    return v
for a in range(nF):
    for b in range(a + 1, nF):
        L = np.linalg.norm(pos[a] - pos[b]); ea, eb = a in eng, b in eng
        if ea and eb: link(a, b, 0, 2.2e6, .06, 4e5, 1e9, 0); continue
        if ea or eb:
            if L < .42 and pos[b if ea else a, 1] < .55: link(a, b, 0, 5e5, .15, 24000, .9, 0)
            continue
        lim = .64 if pos[a, 2] > .95 and pos[b, 2] > .95 else .72
        if -1.3 < pos[a, 2] < .95 and -1.3 < pos[b, 2] < .95: lim = .96
        if L < lim: link(a, b, 0, 3.2e6 if -1.3 < (pos[a, 2] + pos[b, 2]) / 2 < .95 else 1.7e6, .05, frame_yield(a, b), .75, 0)
for s in 'LR':
    for a, b in (('Am', 'Bm'), ('si0', 'Bm'), ('Bm', 'Qm'), ('Am', 'At'), ('Ah', 'Bt'), ('Bt', 'Ct'), ('Ct', 'Cm'), ('Ct', 'Qs'), ('Bm', 'Bt'), ('si2', 'Bt'), ('Bm', 'At'), ('Qm', 'Ct'), ('Cm', 'Bt')):
        link(tag[a + s], tag[b + s], 0, 2.4e6, .05, 40000, .75, 0)
    o = 'R' if s == 'L' else 'L'
    for a, b in (('Am', 'Am'), ('At', 'At'), ('Bt', 'Bt'), ('Ct', 'Ct'), ('Cm', 'Cm'), ('Bm', 'fl3'), ('Am', 'At'), ('f2AP', 'f2AP'), ('b0AP', 'b0AP'), ('Qs', 'Qs'), ('b2AP', 'b2AP'), ('f0AP', 'f0AP'), ('At', 'Bt'), ('Bt', 'Ct'), ('Qm', 'Qm'), ('Bm', 'Bm')):
        link(tag[a + s], tag[b + o], 0, 2.0e6, .05, 32000, .75, 0)
# motor: ezilen on, motora dayanir
for e in ('eng0L_', 'eng0H_', 'eng1L_', 'eng1H_'):
    for s in 'LR':
        i = tag[e + s]
        for j in range(nF):
            if j in eng: continue
            L = np.linalg.norm(pos[i] - pos[j])
            if .3 < L < .75: B(i, j, 1, 9e5, .2, 9e4, 1e9, 0); beam[-1].append(.62)
# aski
HW = []
for w in range(4):
    s = 'R' if w % 2 else 'L'; f = w < 2; Uu, Ll, Tt, Oo = hubs[w]
    for a in range(4):
        for b in range(a + 1, 4): link(hubs[w][a], hubs[w][b], 0, 3e6, .3, 1.6e5, 1e9, 20 + w)
    z1, z2 = ('f1', 'f3') if f else ('r0', 'b1')
    y, br = (42000, .16)
    for z in (z1, z2):
        link(Ll, tag[z + 'RL' + s], 0, 2.6e6, .35, y, br, 20 + w); link(Uu, tag[z + 'RM' + s], 0, 2.4e6, .35, y * .8, br, 20 + w)
    link(Tt, tag[('rackF' if f else 'rackR') + s], 4 if f else 0, 2.4e6, .45, 24000, .14, 20 + w); HW.append(len(beam) - 1)
    top = tag[('f2AP' if f else 'b0AP') + s]
    B(Ll, top, 3, 52000 if f else 56000, 4300, 0, 1.2, 20 + w); HW.append(len(beam) - 1)
    B(Ll, top, 1, 5e5, .25, 70000, 1e9, 20 + w); beam[-1].append(.84)
    B(Ll, top, 2, 5e5, .25, 70000, 1.2, 20 + w); beam[-1].append(1.17)

# panel yaylari + baglantilar
frame_ids = np.array([i for i in range(nF) if i not in eng]); ft = cKDTree(pos[frame_ids])
for p, q in PAN.items():
    skin, back, seeds, nn = panel_nodes[p]; allp = skin + back; t = cKDTree(pos[allp])
    y = {1: 1500, 2: 900, 3: 1000, 4: 1700, 9: 600, 10: 600, 11: 1000, 12: 1000}.get(p, 2800)
    for ii, a in enumerate(allp):
        dd, jj = t.query(pos[a], k=min(len(allp), 40))
        c = 0
        for L, j in zip(dd[1:], jj[1:]):
            if L > q['sp'] * 1.95 and c >= 5: break
            link(a, allp[j], 0, -1, .12, y, .85, p); c += 1
    nh = len(q['hinge'])
    target = frame_ids; tt = ft
    if p in (9, 10):
        ds, _, _, _ = panel_nodes[p - 4]; target = np.array(ds + _ if False else ds + panel_nodes[p - 4][1]); tt = cKDTree(pos[target])
    for k, sd in enumerate(range(len(seeds))):
        a = skin[k]; hinge = k < nh
        _, jj = tt.query(pos[a], k=8); got = 0
        for j in jj:
            b = int(target[j]); L = np.linalg.norm(pos[a] - pos[b])
            if L < .05 or got >= 5: continue
            F = q['hF'] if hinge else q['lF']
            B(a, b, 0, -2, .15, F * .7, F, 100 + p if hinge else 200 + p); got += 1
    # kapanma destegi: panel iceri giremesin
    if p not in (9, 10):
        for k, a in enumerate(skin):
            v = pos[frame_ids] - pos[a]; L = np.linalg.norm(v, axis=1); cs = (v @ -nn[k]) / (L + 1e-9)
            o = np.argsort(L + (cs < .45) * 10)[:2]
            for j in o:
                if cs[j] >= .45 and L[j] < .9: B(a, int(frame_ids[j]), 1, -1, .2, 2500, 1e9, 300 + p); beam[-1].append(.9)
        # kapi acilma siniri (ip)
        if q['hinge'] and p >= 5:
            a = skin[nh]; h = X(skin[0]); fr = [i for i in frame_ids if abs(pos[i, 0] - h[0]) < .25 and np.linalg.norm(pos[i] - h) < .5]
            if fr: B(a, int(fr[0]), 2, -1, .3, 5000, 1e9, 300 + p); beam[-1].append(1.18)

BM = np.array([[*b[:8], b[8] if len(b) > 8 else 1.] for b in beam])
# kararlilik: her noktada toplam k < oran * m/dt^2
ia, ib = BM[:, 0].astype(int), BM[:, 1].astype(int)
deg = np.bincount(np.r_[ia, ib], minlength=len(node))
kn = .55 * mass / DT ** 2 / deg
auto = np.minimum(kn[ia], kn[ib]); a1 = BM[:, 3] == -1; a2 = BM[:, 3] == -2
BM[a1, 3] = np.minimum(auto[a1], 2.5e5); BM[a2, 3] = np.minimum(auto[a2] * 1.0, 6e5)
lim = (BM[:, 2] != 3) & ~a1 & ~a2; BM[lim, 3] = np.minimum(BM[lim, 3], auto[lim] * 1.6)
mr = 1 / (1 / mass[ia] + 1 / mass[ib]); z = BM[:, 2] != 3
BM[z, 4] = 2 * BM[z, 4] * np.sqrt(BM[z, 3] * mr[z])
L0 = np.linalg.norm(pos[ia] - pos[ib], axis=1)
ksum = np.bincount(np.r_[ia, ib], np.r_[BM[:, 3], BM[:, 3]], minlength=len(node)); csum = np.bincount(np.r_[ia, ib], np.r_[BM[:, 4], BM[:, 4]], minlength=len(node))
print('nokta', len(node), 'yay', len(BM), 'kutle %.0f' % mass.sum(), 'agirlik mrk', np.round((pos * mass[:, None]).sum(0) / mass.sum(), 3))
print('kararlilik k*dt2/m en cok %.2f, c*dt/m en cok %.2f' % ((ksum * DT ** 2 / mass).max(), (csum * DT / mass).max()), 'derece min', deg.min())

# ---- kaplama agirliklari
def skin_w(pts, prt):
    idx = np.zeros((len(pts), 4), int); w = np.zeros((len(pts), 4))
    for p in np.unique(prt):
        k = prt == p
        if p >= 13: idx[k, 0] = len(node) + (p - 13); w[k, 0] = 1; continue
        ids = np.nonzero(part == p)[0]; dd, jj = cKDTree(pos[ids]).query(pts[k], k=min(5, len(ids)))
        r = dd[:, -1:] * 1.0001 + 1e-6; ww = np.maximum(0, 1 / np.maximum(dd, .015) - 1 / np.maximum(r, .016))[:, :4] ** 1.5 + 1e-9
        idx[k] = ids[jj[:, :4]]; w[k] = ww / ww.sum(1, keepdims=True)
    return idx, w
flat = np.concatenate([P.reshape(-1, 3), N.reshape(-1, 3), U.reshape(-1, 2), np.repeat(M, 3)[:, None], np.repeat(A, 3)[:, None], np.repeat(S, 3)[:, None]], 1)
_, a, inv = np.unique(np.round(flat, 4), axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); V = flat[a]
nlen = np.linalg.norm(V[:, 3:6], axis=1); V[:, 3:6] /= np.maximum(nlen, 1e-6)[:, None]
vi, vw = skin_w(V[:, :3], V[:, 9].astype(int)); T = inv.reshape(-1, 3)
T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]

# ---- carpisma noktalari: p = toplam(w_i x_i) tam saglayan agirliklar
samp = []
for p in list(range(0, 13)):
    mk = (A == p) & np.isin(M, (0, 1, 2, 4, 5, 6, 7, 12))
    if p == 0: mk &= ~((np.abs(P.mean(1)[:, 0]) < .55) & (P.mean(1)[:, 1] > .21) & (P.mean(1)[:, 1] < .8) & (np.abs(P.mean(1)[:, 2]) < 1.9))
    Q, nn, tt = surf(mk, 14000); sel = fps(Q, [], .17 if p not in (9, 10) else .12)
    ids = np.nonzero(part == p)[0]; tr = cKDTree(pos[ids])
    for s in sel:
        ok = False
        for K in (6, 8, 10):
            if K > len(ids): K = len(ids)
            dd, jj = tr.query(Q[s], k=K); g = ids[jj]; X1 = np.c_[np.ones(K), pos[g] - Q[s]]; w = 1 / (dd ** 2 + .01)
            Mx = X1.T @ (w[:, None] * X1) + np.eye(4) * 1e-6; f = w * (X1 @ np.linalg.solve(Mx, np.array([1, 0, 0, 0.])))
            f /= f.sum()
            if np.abs(f).max() < 1.0: ok = True; break
        if not ok: f = w / w.sum()
        o = np.argsort(-np.abs(f))[:8]; g = g[o]; f = f[o] / f[o].sum()
        if len(g) < 8: g = np.r_[g, np.zeros(8 - len(g), int)]; f = np.r_[f, np.zeros(8 - len(f))]
        samp.append((p, int(S[tt[s]]), g, f, Q[s], nn[s]))
print('carpisma noktasi', len(samp), 'vert', len(V), 'ucgen', len(T))

with open(sys.argv[2], 'wb') as f:
    I = lambda *a: f.write(struct.pack('<%di' % len(a), *[int(x) for x in a])); arr = lambda a, t: f.write(np.ascontiguousarray(a, t).tobytes())
    f.write(b'CBM1'); I(len(node), len(BM), len(samp), len(V), len(T), 13, nF)
    arr(pos, '<f4'); arr(mass, '<f4'); arr(part, '<i4')
    arr(BM[:, [0, 1, 2, 7]], '<i4'); arr(BM[:, [3, 4, 5, 6, 8]], '<f4')
    for h in hubs: I(*h)
    I(*HW)      # teker basina: rot, yay
    I(*[tag[k + s] for k in ('eng0L_', 'eng0H_', 'eng1L_', 'eng1H_') for s in 'LR'])
    REF = ['si0L', 'si0R', 'si5L', 'si5R', 'fl0L', 'fl0R', 'fl4L', 'fl4R', 'f0RLL', 'f0RLR', 'b2RLL', 'b2RLR', 'AtL', 'AtR', 'CtL', 'CtR', 'AmL', 'AmR', 'CmL', 'CmR', 'BtL', 'BtR', 'BmL', 'BmR', 'f0APL', 'f0APR', 'b2APL', 'b2APR']
    I(*[tag[k] for k in REF])
    for s in samp: I(s[0], s[1], *s[2]); f.write(struct.pack('<14f', *s[3], *s[4], *s[5]))
    arr(V[:, :3], '<f4'); arr(V[:, 3:6], '<f4'); arr(V[:, 6:8], '<f4'); arr(V[:, 8:11], '<i4'); arr(vi, '<i4'); arr(vw, '<f4')
    mt = V[T[:, 0], 8].astype(int); 
    for m in range(13): tt = T[mt == m]; I(len(tt)); arr(tt, '<i4')
