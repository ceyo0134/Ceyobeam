"""Ceyobeam 3D - soft-body (node/beam) araba fizik motoru.

Eksenler: x = ileri, y = yukari, z = yan (sol = +z, sag = -z).
Araba noktalardan ve yaylardan olusur. Yaylar asiri gerilirse kalici sekil
degistirir (deformasyon), cok asiri olursa kopar.
"""
import math
import random

G = 9.81
sqrt, sin, cos = math.sqrt, math.sin, math.cos


def smooth(a, b, x):
    t = (x - a) / (b - a)
    t = 0.0 if t < 0.0 else (1.0 if t > 1.0 else t)
    return t * t * (3.0 - 2.0 * t)


class World:
    """Arazi (yukseklik fonksiyonu) + sabit bloklar (duvar, beton engel)."""

    def __init__(self):
        # (cx, cz, yari_x, yari_z, ust_yukseklik)
        self.boxes = [
            (100.0, 0.0, 1.0, 16.0, 5.0),     # buyuk crash duvari
            (84.0, -3.0, 1.0, 1.0, 1.6),       # kasalar
            (84.0, 3.0, 1.0, 1.0, 1.6),
            (84.0, 0.0, 1.0, 1.0, 2.8),
            (70.0, -9.0, 0.6, 4.0, 1.0),       # beton bariyerler
            (70.0, 9.0, 0.6, 4.0, 1.0),
            (30.0, 6.0, 0.8, 0.8, 1.2),
            (30.0, -6.0, 0.8, 0.8, 1.2),
            (125.0, 5.0, 2.0, 2.0, 3.0),
        ]

    @staticmethod
    def height(x, z):
        r = sqrt(x * x + z * z)
        amp = smooth(20.0, 50.0, r)
        h = amp * (0.45 * sin(x * 0.06) * cos(z * 0.05)
                   + 0.25 * sin(x * 0.13 + z * 0.09))
        if 38.0 < x < 64.0:  # ucurum rampasi
            edge = 1.0 - smooth(7.0, 10.0, abs(z))
            h += 3.0 * smooth(38.0, 52.0, x) * (1.0 - smooth(58.0, 61.0, x)) * edge
        if 140.0 < x < 190.0:  # tumsekler
            s = sin((x - 140.0) * 0.55)
            if s > 0:
                h += 0.9 * s
        return h

    def normal(self, x, z):
        e = 0.3
        h = self.height
        gx = (h(x + e, z) - h(x - e, z)) / (2 * e)
        gz = (h(x, z + e) - h(x, z - e)) / (2 * e)
        inv = 1.0 / sqrt(gx * gx + 1.0 + gz * gz)
        return -gx * inv, inv, -gz * inv


class Node:
    __slots__ = ("x", "y", "z", "vx", "vy", "vz", "m", "r", "wheel",
                 "fx", "fy", "fz", "dmg")

    def __init__(self, x, y, z, m, r=0.05, wheel=False):
        self.x, self.y, self.z = x, y, z
        self.vx = self.vy = self.vz = 0.0
        self.m = m
        self.r = r
        self.wheel = wheel
        self.fx = self.fy = self.fz = 0.0
        self.dmg = 0.0


class Beam:
    __slots__ = ("A", "B", "rest", "k", "c", "yl", "broken", "strain", "kind")

    def __init__(self, A, B, rest, k, c, yl, kind):
        self.A, self.B = A, B
        self.rest, self.k, self.c, self.yl = rest, k, c, yl
        self.broken = False
        self.strain = 0.0
        self.kind = kind


class Car:
    XS = (-1.9, -0.65, 0.65, 1.9)
    ZS = (0.9, -0.9)          # s=0 sol(+z), s=1 sag(-z)
    CXS = (-0.75, 0.45)
    CZS = (0.72, -0.72)

    def __init__(self, world, x0=0.0, z0=0.0):
        self.world = world
        self.nodes = []
        self.beams = []
        self.throttle = 0.0
        self.brake = 0.0
        self.steer_target = 0.0
        self.steer = 0.0
        self.engine_force = 1000.0   # tekerlek basina
        self.vmax = 40.0
        self.build(x0, z0)

    # indeks yardimcilari
    @staticmethod
    def L(i, s):
        return i * 2 + s

    @staticmethod
    def U(i, s):
        return 8 + i * 2 + s

    @staticmethod
    def C(j, s):
        return 16 + j * 2 + s

    def build(self, x0, z0):
        w = self.world
        gy = w.height(x0, z0) + 0.05
        n = self.nodes
        n.clear()
        self.beams.clear()
        for i, dx in enumerate(self.XS):
            for s, dz in enumerate(self.ZS):
                n.append(Node(x0 + dx, gy + 0.62, z0 + dz, 24.0))
        for i, dx in enumerate(self.XS):
            for s, dz in enumerate(self.ZS):
                n.append(Node(x0 + dx, gy + 1.20, z0 + dz, 18.0))
        for j, dx in enumerate(self.CXS):
            for s, dz in enumerate(self.CZS):
                n.append(Node(x0 + dx, gy + 1.72, z0 + dz, 10.0))
        # tekerler: rl, rr, fl, fr
        for dx in (-1.3, 1.3):
            for dz in (1.05, -1.05):
                n.append(Node(x0 + dx, gy + 0.38, z0 + dz, 20.0, r=0.38, wheel=True))
        self.body_count = 20
        self.wheels = n[20:24]

        body = n[:20]
        for i in range(20):
            for j in range(i + 1, 20):
                a, b = body[i], body[j]
                d = sqrt((a.x - b.x) ** 2 + (a.y - b.y) ** 2 + (a.z - b.z) ** 2)
                if d < 2.0:
                    self.beams.append(Beam(a, b, d, 70000.0, 260.0, 0.045, "body"))
        for wn in self.wheels:
            for b in body:
                d = sqrt((wn.x - b.x) ** 2 + (wn.y - b.y) ** 2 + (wn.z - b.z) ** 2)
                if d < 1.25:
                    self.beams.append(Beam(b, wn, d, 36000.0, 900.0, 0.18, "susp"))

    def reset(self):
        self.build(self.cx, self.cz)
        self.steer = self.steer_target = 0.0

    # --- bilgi ---
    @property
    def cx(self):
        return sum(p.x for p in self.nodes[:20]) / 20.0

    @property
    def cy(self):
        return sum(p.y for p in self.nodes[:20]) / 20.0

    @property
    def cz(self):
        return sum(p.z for p in self.nodes[:20]) / 20.0

    def heading(self):
        """Yatay ileri yon (x, z)."""
        w = self.wheels
        fx = (w[2].x + w[3].x - w[0].x - w[1].x) * 0.5
        fz = (w[2].z + w[3].z - w[0].z - w[1].z) * 0.5
        l = sqrt(fx * fx + fz * fz) or 1.0
        return fx / l, fz / l

    def velocity(self):
        n = self.nodes[:20]
        return (sum(p.vx for p in n) / 20.0, sum(p.vy for p in n) / 20.0,
                sum(p.vz for p in n) / 20.0)

    def forward_speed(self):
        hx, hz = self.heading()
        vx, _, vz = self.velocity()
        return vx * hx + vz * hz

    def damage(self):
        tot, cnt = 0.0, 0
        for b in self.beams:
            if b.kind != "body":
                continue
            cnt += 1
            tot += 1.0 if b.broken else min(1.0, abs(b.strain) / (b.yl * 4))
        return tot / max(1, cnt)

    def nearby_boxes(self, rad=10.0):
        cx, cz = self.cx, self.cz
        return [b for b in self.world.boxes
                if abs(b[0] - cx) < b[2] + rad and abs(b[1] - cz) < b[3] + rad]

    # --- simulasyon ---
    def step(self, dt, boxes):
        nodes = self.nodes
        for p in nodes:
            p.fx = 0.0
            p.fy = -G * p.m
            p.fz = 0.0

        for b in self.beams:
            if b.broken:
                continue
            A, B = b.A, b.B
            dx = B.x - A.x
            dy = B.y - A.y
            dz = B.z - A.z
            L = sqrt(dx * dx + dy * dy + dz * dz)
            if L < 1e-6:
                continue
            inv = 1.0 / L
            ux, uy, uz = dx * inv, dy * inv, dz * inv
            rest = b.rest
            strain = (L - rest) / rest
            b.strain = strain
            rv = (B.vx - A.vx) * ux + (B.vy - A.vy) * uy + (B.vz - A.vz) * uz
            f = b.k * (L - rest) + b.c * rv
            fx, fy, fz = f * ux, f * uy, f * uz
            A.fx += fx
            A.fy += fy
            A.fz += fz
            B.fx -= fx
            B.fy -= fy
            B.fz -= fz
            yl = b.yl
            if strain > yl:
                b.rest = L / (1.0 + yl)
                d = (strain - yl) * 0.5
                A.dmg += d
                B.dmg += d
                if strain > yl * 9 and b.kind == "body":
                    b.broken = True
            elif strain < -yl:
                b.rest = L / (1.0 - yl)
                d = (-strain - yl) * 0.5
                A.dmg += d
                B.dmg += d

        # arac yonu + direksiyon
        hx, hz = self.heading()
        st = self.steer
        cs, sn = cos(st), sin(st)
        fhx, fhz = hx * cs + hz * sn, -hx * sn + hz * cs   # on tekerler
        thr, brk = self.throttle, self.brake
        height = self.world.height
        wnormal = self.world.normal
        vmax = self.vmax
        eng = self.engine_force

        for idx, p in enumerate(nodes):
            m = p.m
            p.vx += p.fx / m * dt
            p.vy += p.fy / m * dt
            p.vz += p.fz / m * dt
            p.x += p.vx * dt
            p.y += p.vy * dt
            p.z += p.vz * dt
            damp = 1.0 - 0.02 * dt
            p.vx *= damp
            p.vy *= damp
            p.vz *= damp

            r = p.r
            # --- bloklar ---
            for (bx, bz, hx_, hz_, top) in boxes:
                if p.y - r > top + 0.2:
                    continue
                dxx = p.x - bx
                dzz = p.z - bz
                if abs(dxx) > hx_ + r or abs(dzz) > hz_ + r or p.y + r < -2.0:
                    continue
                # en yakin nokta
                qx = bx - hx_ if dxx < -hx_ else (bx + hx_ if dxx > hx_ else p.x)
                qz = bz - hz_ if dzz < -hz_ else (bz + hz_ if dzz > hz_ else p.z)
                qy = top if p.y > top else (-2.0 if p.y < -2.0 else p.y)
                ex, ey, ez = p.x - qx, p.y - qy, p.z - qz
                d2 = ex * ex + ey * ey + ez * ez
                if d2 > 1e-9:
                    if d2 >= r * r:
                        continue
                    d = sqrt(d2)
                    nx, ny, nz = ex / d, ey / d, ez / d
                    pen = r - d
                else:
                    # kutunun icinde: en yakin yuzeyden it
                    cands = ((hx_ - abs(dxx), (1.0 if dxx >= 0 else -1.0, 0.0, 0.0)),
                             (hz_ - abs(dzz), (0.0, 0.0, 1.0 if dzz >= 0 else -1.0)),
                             (top - p.y, (0.0, 1.0, 0.0)))
                    pen, (nx, ny, nz) = min(cands, key=lambda c: c[0])
                    pen += r
                p.x += nx * pen
                p.y += ny * pen
                p.z += nz * pen
                vn = p.vx * nx + p.vy * ny + p.vz * nz
                if vn < 0.0:
                    p.vx -= vn * nx * 1.05
                    p.vy -= vn * ny * 1.05
                    p.vz -= vn * nz * 1.05
                fr = min(1.0, 5.0 * dt)
                tvx = p.vx - (p.vx * nx + p.vy * ny + p.vz * nz) * nx
                tvy = p.vy - (p.vx * nx + p.vy * ny + p.vz * nz) * ny
                tvz = p.vz - (p.vx * nx + p.vy * ny + p.vz * nz) * nz
                p.vx -= tvx * fr
                p.vy -= tvy * fr
                p.vz -= tvz * fr

            # --- zemin ---
            h = height(p.x, p.z)
            pen = h - (p.y - r)
            if pen <= 0.0:
                continue
            nx, ny, nz = wnormal(p.x, p.z)
            p.x += nx * pen
            p.y += ny * pen
            p.z += nz * pen
            vn = p.vx * nx + p.vy * ny + p.vz * nz
            if vn < 0.0:
                p.vx -= vn * nx * 1.05
                p.vy -= vn * ny * 1.05
                p.vz -= vn * nz * 1.05
            if p.wheel:
                # tekerlek yonu (on tekerlekler direksiyonlu)
                if idx >= 22:
                    wx, wz = fhx, fhz
                else:
                    wx, wz = hx, hz
                dn = wx * nx + 0.0 * ny + wz * nz
                tx, ty, tz = wx - dn * nx, -dn * ny, wz - dn * nz
                tl = sqrt(tx * tx + ty * ty + tz * tz) or 1.0
                tx, ty, tz = tx / tl, ty / tl, tz / tl
                lx = ny * tz - nz * ty
                ly = nz * tx - nx * tz
                lz = nx * ty - ny * tx
                vt = p.vx * tx + p.vy * ty + p.vz * tz
                vl = p.vx * lx + p.vy * ly + p.vz * lz
                g = min(1.0, 28.0 * dt)       # yanal tutus
                p.vx -= lx * vl * g
                p.vy -= ly * vl * g
                p.vz -= lz * vl * g
                if thr != 0.0:
                    lim = vmax if thr > 0 else vmax * 0.4
                    sp = vt if thr > 0 else -vt
                    scale = max(0.0, 1.0 - sp / lim)
                    a = thr * eng * scale / m
                    p.vx += tx * a * dt
                    p.vy += ty * a * dt
                    p.vz += tz * a * dt
                d = min(1.0, (0.15 + 9.0 * brk) * dt)
                p.vx -= tx * vt * d
                p.vy -= ty * vt * d
                p.vz -= tz * vt * d
            else:
                fr = min(1.0, 7.0 * dt)
                tvx = p.vx - (p.vx * nx + p.vy * ny + p.vz * nz) * nx
                tvy = p.vy - (p.vx * nx + p.vy * ny + p.vz * nz) * ny
                tvz = p.vz - (p.vx * nx + p.vy * ny + p.vz * nz) * nz
                p.vx -= tvx * fr
                p.vy -= tvy * fr
                p.vz -= tvz * fr

    def update(self, frame_dt, max_sub=10):
        frame_dt = min(frame_dt, 0.05)
        # direksiyon yumusat
        k = min(1.0, frame_dt * 6.0)
        self.steer += (self.steer_target - self.steer) * k
        sub = max(1, min(max_sub, int(frame_dt * 500.0) + 1))
        dt = frame_dt / sub
        boxes = self.nearby_boxes()
        for _ in range(sub):
            self.step(dt, boxes)
