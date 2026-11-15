"""Ceyobeam - 2D soft-body (node/beam) araba fizik motoru.

BeamNG mantigi: araba noktalardan (node) ve yaylardan (beam) olusur.
Carpisinca yaylar asiri gerilirse kalici sekil degistirir (deformasyon),
cok asiri olursa kopar.
"""
import bisect
import math
import random

GRAVITY = 9.81


class Terrain:
    """Parcali dogrusal arazi. Dik duvarlar ve rampalar icerir."""

    def __init__(self, seed=7):
        pts = [(-60.0, 40.0), (-59.5, 0.0), (0.0, 0.0), (45.0, 0.0),
               # rampa + ucurum atlayisi
               (60.0, 4.0), (72.0, 4.0), (73.0, 0.0), (95.0, 0.0),
               # crash duvari (neredeyse dikey)
               (95.6, 4.5), (104.0, 4.5), (104.6, 0.0), (125.0, 0.0),
               # tümsekler
               (130.0, 1.0), (134.0, 0.0), (138.0, 1.2), (142.0, 0.0),
               (146.0, 1.4), (150.0, 0.0), (170.0, 0.0)]
        rng = random.Random(seed)
        x, y = pts[-1]
        while x < 3000:
            x += rng.uniform(6, 16)
            y = max(0.0, min(14.0, y + rng.uniform(-3.0, 3.2)))
            pts.append((x, y))
        self.xs = [p[0] for p in pts]
        self.ys = [p[1] for p in pts]

    def sample(self, x):
        """(yukseklik, normal_x, normal_y) dondurur."""
        xs, ys = self.xs, self.ys
        i = bisect.bisect_right(xs, x) - 1
        i = max(0, min(len(xs) - 2, i))
        dx = xs[i + 1] - xs[i]
        dy = ys[i + 1] - ys[i]
        t = (x - xs[i]) / dx
        h = ys[i] + dy * t
        ln = math.hypot(dx, dy)
        return h, -dy / ln, dx / ln


class Node:
    __slots__ = ("x", "y", "vx", "vy", "m", "r", "wheel", "fx", "fy")

    def __init__(self, x, y, m, r=0.05, wheel=False):
        self.x, self.y = x, y
        self.vx = self.vy = 0.0
        self.m = m
        self.r = r
        self.wheel = wheel
        self.fx = self.fy = 0.0


class Beam:
    __slots__ = ("a", "b", "rest", "k", "c", "yield_", "broken", "strain", "kind")

    def __init__(self, a, b, rest, k, c, yield_, kind="body"):
        self.a, self.b = a, b
        self.rest = rest
        self.k, self.c = k, c
        self.yield_ = yield_
        self.broken = False
        self.strain = 0.0
        self.kind = kind


class Car:
    def __init__(self, terrain, x0=0.0):
        self.terrain = terrain
        self.nodes = []
        self.beams = []
        self.throttle = 0.0   # -1..1
        self.brake = 0.0      # 0..1
        self.engine_force = 3400.0
        self.vmax = 38.0
        self.build(x0)

    def build(self, x0):
        n = self.nodes
        n.clear()
        self.beams.clear()
        M = 22.0
        # alt sira
        for dx in (-1.8, -0.6, 0.6, 1.8):
            n.append(Node(x0 + dx, 0.62, M))
        # ust sira
        for dx in (-1.8, -0.6, 0.6, 1.8):
            n.append(Node(x0 + dx, 1.22, M * 0.8))
        # kabin
        n.append(Node(x0 - 0.7, 1.80, M * 0.5))
        n.append(Node(x0 + 0.5, 1.80, M * 0.5))
        # tekerler
        n.append(Node(x0 - 1.3, 0.38, 14.0, r=0.38, wheel=True))
        n.append(Node(x0 + 1.3, 0.38, 14.0, r=0.38, wheel=True))
        self.rear_wheel = 10
        self.front_wheel = 11

        body = list(range(10))
        for i in body:
            for j in body:
                if j <= i:
                    continue
                d = math.hypot(n[i].x - n[j].x, n[i].y - n[j].y)
                if d < 1.95:
                    self.beams.append(Beam(i, j, d, 70000.0, 260.0, 0.045))
        # suspansiyon (daha yumusak, uzun yol)
        for w, ids in ((10, (0, 1, 4, 5)), (11, (2, 3, 6, 7))):
            for i in ids:
                d = math.hypot(n[i].x - n[w].x, n[i].y - n[w].y)
                self.beams.append(Beam(i, w, d, 38000.0, 1800.0, 0.18, "susp"))

    def reset(self, x0=None):
        if x0 is None:
            x0 = sum(p.x for p in self.nodes[:4]) / 4.0
        x0 = max(0.0, x0)
        self.build(x0)

    # --- yardimcilar ---
    @property
    def cx(self):
        return sum(p.x for p in self.nodes[:10]) / 10.0

    @property
    def cy(self):
        return sum(p.y for p in self.nodes[:10]) / 10.0

    @property
    def speed(self):
        return math.hypot(sum(p.vx for p in self.nodes) / len(self.nodes),
                          sum(p.vy for p in self.nodes) / len(self.nodes))

    @property
    def forward_speed(self):
        return sum(p.vx for p in self.nodes[:10]) / 10.0

    def damage(self):
        """0..1 hasar orani."""
        tot = 0.0
        cnt = 0
        for b in self.beams:
            if b.kind != "body":
                continue
            cnt += 1
            if b.broken:
                tot += 1.0
            else:
                tot += min(1.0, abs(b.strain) / (b.yield_ * 4))
        return tot / max(1, cnt)

    # --- simulasyon ---
    def step(self, dt):
        nodes = self.nodes
        for p in nodes:
            p.fx = 0.0
            p.fy = -GRAVITY * p.m

        for b in self.beams:
            if b.broken:
                continue
            A = nodes[b.a]
            B = nodes[b.b]
            dx = B.x - A.x
            dy = B.y - A.y
            L = math.hypot(dx, dy)
            if L < 1e-6:
                continue
            ux, uy = dx / L, dy / L
            strain = (L - b.rest) / b.rest
            b.strain = strain
            rv = (B.vx - A.vx) * ux + (B.vy - A.vy) * uy
            f = b.k * (L - b.rest) + b.c * rv
            fx, fy = f * ux, f * uy
            A.fx += fx
            A.fy += fy
            B.fx -= fx
            B.fy -= fy
            # plastik deformasyon / kopma
            if strain > b.yield_:
                b.rest = L / (1.0 + b.yield_)
                if strain > b.yield_ * 9 and b.kind == "body":
                    b.broken = True
            elif strain < -b.yield_:
                b.rest = L / (1.0 - b.yield_)

        # motor / fren
        thr = self.throttle
        brk = self.brake
        driven = (nodes[self.rear_wheel], nodes[self.front_wheel])

        for p in nodes:
            p.vx += p.fx / p.m * dt
            p.vy += p.fy / p.m * dt
            p.x += p.vx * dt
            p.y += p.vy * dt
            # hava surtunmesi
            p.vx *= 1.0 - 0.02 * dt
            p.vy *= 1.0 - 0.02 * dt

            h, nx, ny = self.terrain.sample(p.x)
            pen = h - (p.y - p.r)
            if pen > 0.0:
                # yuzey disina it
                p.x += nx * pen * 0.5
                p.y += ny * pen
                vn = p.vx * nx + p.vy * ny
                if vn < 0.0:
                    p.vx -= vn * nx * 1.05
                    p.vy -= vn * ny * 1.05
                tx, ty = ny, -nx
                vt = p.vx * tx + p.vy * ty
                if p.wheel:
                    if p in driven and thr != 0.0:
                        lim = self.vmax if thr > 0 else self.vmax * 0.4
                        sp = vt * (1 if thr > 0 else -1)
                        scale = max(0.0, 1.0 - sp / lim)
                        a = thr * self.engine_force * scale / p.m
                        p.vx += tx * a * dt
                        p.vy += ty * a * dt
                    # yuvarlanma direnci / fren
                    damp = 0.15 + 9.0 * brk
                    p.vx -= tx * vt * min(1.0, damp * dt)
                    p.vy -= ty * vt * min(1.0, damp * dt)
                else:
                    # govde yerde surtunur
                    fr = min(1.0, 7.0 * dt)
                    p.vx -= tx * vt * fr
                    p.vy -= ty * vt * fr

    def update(self, frame_dt, substeps=14):
        frame_dt = min(frame_dt, 1.0 / 30.0)
        dt = frame_dt / substeps
        for _ in range(substeps):
            self.step(dt)
