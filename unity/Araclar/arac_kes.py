"""Bavara M Sport (Kirvana City bavaro_m.bytes) -> parcali goruntu modeli.
Cikti: parts.npz  (ucgen corbasi: P,N,U, malzeme, parca, durum)
Parcalar: 0 sasi/govde, 1 kaput, 2 on tampon, 3 arka tampon, 4 bagaj, 5-8 kapi OSol OSag ASol ASag,
9-10 ayna, 11-12 camurluk, 13-16 teker (donen), 17-20 kaliper/porya (donmeyen)"""
import sys, numpy as np, kcr
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components as cc

D = sys.argv[1]; OUT = sys.argv[2]
# malzemeler: 0 boya 1 siyah parlak 2 siyah mat 3 krom/jant 4 ayna 5 metal 6 cam 7 far(doku0) 8 lastik(doku1) 9 fren(doku2) 10 ic mekan 11 motor 12 stop
# durum (kirilabilir): 0 yok 1 on cam 2 arka cam 3 cam OSol 4 cam OSag 5 cam ASol 6 cam ASag 7 far sol 8 far sag 9 stop sol 10 stop sag 11 ayna sol 12 ayna sag
rec = []

def add(P, N, U, m, part, st=0):
    if len(P): rec.append((P, N, U, np.full(len(P), m), np.full(len(P), part), np.full(len(P), st)))

def clip(P, N, U, f):
    """f: (n,3) isaretli deger. (pozitif, negatif) ucgen corbasi dondurur."""
    A = np.concatenate([P, N, U], 2)
    pos = (f >= 0).all(1); neg = (f < 0).all(1); mix = ~(pos | neg)
    pp = [A[pos]]; nn = [A[neg]]
    for a, g in zip(A[mix], f[mix]):
        for sgn, out in ((1, pp), (-1, nn)):
            poly = []
            for i in range(3):
                j = (i + 1) % 3; gi, gj = g[i] * sgn, g[j] * sgn
                if gi >= 0: poly.append(a[i])
                if (gi >= 0) != (gj >= 0):
                    t = gi / (gi - gj); poly.append(a[i] + (a[j] - a[i]) * t)
            for k in range(1, len(poly) - 1): out.append(np.stack([poly[0], poly[k], poly[k + 1]])[None])
    r = []
    for o in (pp, nn):
        o = np.concatenate(o) if o else np.zeros((0, 3, 8)); r.append((o[..., :3], o[..., 3:6], o[..., 6:]))
    return r

def comps(V, I):
    _, w = np.unique(np.round(V, 4), axis=0, return_inverse=True); w = w.ravel(); J = w[I]; n = w.max() + 1
    k, l = cc(coo_matrix((np.ones(len(J) * 2), (np.r_[J[:, 0], J[:, 1]], np.r_[J[:, 1], J[:, 2]])), (n, n)), False)
    return l[J[:, 0]], k

mats, parts = kcr.load(D + 'bavaro_m.bytes')
side = lambda x: 0 if x < 0 else 1
for q in parts:
    pv = np.array(q['pivot'])
    for s in q['subs']:
        V = s['V'] + pv; I = s['I']; tl, k = comps(V, I)
        for c in range(k):
            T = I[tl == c]; P, N, U = V[T].astype(float), s['N'][T].astype(float), s['U'][T].astype(float)
            lo, hi = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0); cen = (lo + hi) / 2; m = s['m']; sd = side(cen[0])
            wi = (0 if cen[2] > 0 else 2) + sd
            if q['name'] != 'body':
                hub = np.array([.804 * (1 if sd else -1), .318, 1.427 * (1 if cen[2] > 0 else -1)])
                off = np.hypot(cen[1] - pv[1], cen[2] - pv[2])
                mm = {3: 1, 4: 3, 10: 8, 11: 9}[m]
                add(P, N, U, mm, (17 if off > .06 else 13) + wi); continue
            if m == 10: add(P, N, U, 8, 13 + wi); continue
            if m == 0:
                if c == 2 or len(T) > 10000:
                    d, r = clip(P, N, U, .74 - P[..., 2])
                    f_, b_ = clip(*d, d[0][..., 2] + .36)
                    for (dd, base) in ((f_, 5), (b_, 7)):
                        right = dd[0][..., 0].mean(1) > 0
                        add(*[a[~right] for a in dd], 0, base); add(*[a[right] for a in dd], 0, base + 1)
                    # kaput: ust yuzey, farlarin ve panjurun ustu
                    x, y, z = r[0][..., 0], r[0][..., 1], r[0][..., 2]
                    fh = np.minimum(.725 - .115 * (z - .74) - np.abs(x), y - (.735 + .02 * (z > 9)))
                    h, r = clip(*r, fh)
                    add(*h, 0, 1)
                    bp, fe = clip(*r, r[0][..., 2] - 1.84)
                    add(*bp, 0, 2)
                    right = fe[0][..., 0].mean(1) > 0
                    add(*[a[~right] for a in fe], 0, 11); add(*[a[right] for a in fe], 0, 12)
                    continue
                if hi[2] < -1.6 and hi[1] < .85: p = 3
                elif lo[2] < -1.8 and hi[0] - lo[0] > 1: p = 4
                elif len(T) == 984: p = (5 if cen[2] > -.6 else 7) + sd
                elif len(T) == 260: p = 9 + sd
                else: p = 0
                add(P, N, U, 0, p); continue
            if m == 5: add(P, N, U, 4, 9 + sd, 11 + sd); continue
            if m == 6: add(P, N, U, 5, 3); continue
            if m == 8:
                st = (7 if cen[2] > 0 else 9) + sd
                add(P, N, U, 7 if cen[2] > 0 else 12, 0, st); continue
            if m == 7:
                if hi[0] - lo[0] > .9: st, p = (1 if cen[2] > 0 else 2), 0
                else:
                    fr = cen[2] > -.42; st, p = (3 if fr else 5) + sd, (5 if fr else 7) + sd
                add(P, N, U, 6, p, st); continue
            mm = 1 if m == 1 else 2
            if m == 2: add(P, N, U, mm, 0); continue
            if m == 1 and hi[1] > .9 and abs(cen[0]) > .8 and cen[2] > .2: add(P, N, U, mm, 9 + sd); continue
            if hi[2] > 1.95 and lo[2] > 1.5: p = 2
            elif hi[2] < -1.75 and lo[2] < -2.1: p = 3
            elif m == 1 and .75 < lo[2] < 1.02 and abs(cen[0]) > .85: p = 11 + sd
            else: p = 0
            add(P, N, U, mm, p)

# --- karbon kitli surumden motor bolmesi ve ic mekan (sadelestirilmis)
import fast_simplification as fs
km, kp = kcr.load(D + 'bavaro_m_kit.bytes')
def kit(ids, keep, ratio, mat, part, sx=.93, dy=0.):
    Vs = []; Is = []; o = 0
    for q in kp:
        if q['name'] != 'body': continue
        for s in q['subs']:
            if s['m'] not in ids: continue
            V = s['V'] * np.array([sx, 1, .99]) + [0, dy, 0]; I = s['I']; cx = V[I].mean(1); k = keep(cx)
            Vs.append(V); Is.append(I[k] + o); o += len(V)
    V = np.concatenate(Vs); I = np.concatenate(Is)
    _, a, w = np.unique(np.round(V, 4), axis=0, return_index=True, return_inverse=True); V = V[a]; I = w.ravel()[I]
    I = I[(I[:, 0] != I[:, 1]) & (I[:, 1] != I[:, 2]) & (I[:, 0] != I[:, 2])]
    V, I = fs.simplify(V.astype(np.float32), I.astype(np.int32), 1 - ratio)
    P = V[I].astype(float); n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ar = np.linalg.norm(n, axis=1); g = ar > 1e-9
    P = P[g]; n = n[g] / ar[g][:, None]
    add(P, np.repeat(n[:, None], 3, 1), np.zeros((len(P), 3, 2)), mat, part)
kit((10,), lambda c: c[:, 2] > .55, .38, 11, 0, .92, -.015)
INT = (16, 13, 14, 15)
door = lambda c: (np.abs(c[:, 0]) > .66) & (c[:, 1] < .97) & (c[:, 2] < .74) & (c[:, 2] > -1.05)
inb = lambda c: (c[:, 2] > -1.62) & (c[:, 2] < .86) & (np.abs(c[:, 0]) < .80) & (c[:, 1] < 1.22)
kit(INT, lambda c: inb(c) & ~door(c), .26, 10, 0, .93, -.01)
for sg, p in ((-1, 0), (1, 1)):
    kit(INT, lambda c: door(c) & (c[:, 0] * sg > 0) & (c[:, 2] > -.36), .3, 10, 5 + p, .93)
    kit(INT, lambda c: door(c) & (c[:, 0] * sg > 0) & (c[:, 2] <= -.36), .3, 10, 7 + p, .93)

def box(lo, hi, mat, part):
    lo = np.array(lo, float); hi = np.array(hi, float); F = []
    for ax in range(3):
        for sgn in (0, 1):
            u, v = (ax + 1) % 3, (ax + 2) % 3; q = []
            for a, b in ((0, 0), (1, 0), (1, 1), (0, 1)):
                p = np.zeros(3); p[ax] = (lo, hi)[sgn][ax]; p[u] = (lo, hi)[a][u]; p[v] = (lo, hi)[b][v]; q.append(p)
            if not sgn: q = q[::-1]
            n = np.zeros(3); n[ax] = 1 if sgn else -1
            # alt bolme: egilebilsin
            M = 5
            for i in range(M):
                for j in range(M):
                    g = lambda s, t: q[0] + (q[1] - q[0]) * s / M + (q[3] - q[0]) * t / M
                    a, b, c, d = g(i, j), g(i + 1, j), g(i + 1, j + 1), g(i, j + 1); F += [[a, b, c], [a, c, d]]
            F_ = np.array(F); add(F_, np.tile(n, (len(F_), 3, 1)), np.zeros((len(F_), 3, 2)), mat, part); F = []
box((-.80, .13, -1.05), (.80, .165, 1.02), 2, 0)           # taban
box((-.56, .17, -2.12), (.56, .20, -1.05), 2, 0)           # bagaj tabani
box((-.72, .2, .86), (.72, .82, .885), 2, 0)               # on bolme duvari
box((-.60, .2, -1.40), (.60, .95, -1.38), 2, 0)            # arka bolme
box((-.62, .36, 2.03), (.62, .52, 2.10), 5, 0)             # on carpisma kirisi
box((-.62, .40, -2.24), (.62, .54, -2.18), 5, 0)           # arka carpisma kirisi
box((-.36, .22, 1.92), (.36, .62, 1.97), 2, 0)             # radyator

P, N, U, M, A, S = [np.concatenate([r[i] for r in rec]) for i in range(6)]
np.savez_compressed(OUT, P=P, N=N, U=U, M=M, A=A, S=S)
for a in range(21): print(a, (A == a).sum(), np.round(P[A == a].reshape(-1, 3).min(0), 2), np.round(P[A == a].reshape(-1, 3).max(0), 2))
print('toplam', len(P), {int(s): int((S == s).sum()) for s in np.unique(S)})
