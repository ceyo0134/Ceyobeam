"""Ceyobeam 3D - BeamNG tarzi soft-body araba crash simulatoru (Kivy)."""
import math

from kivy.app import App
from kivy.clock import Clock
from kivy.core.window import Window
from kivy.graphics import Color, Line, Mesh, Rectangle
from kivy.uix.label import Label
from kivy.uix.widget import Widget

from physics3d import Car, World

sqrt, sin, cos, atan2 = math.sqrt, math.sin, math.cos, math.atan2

LIGHT = (0.35, 0.8, 0.5)
_l = sqrt(sum(c * c for c in LIGHT))
LIGHT = tuple(c / _l for c in LIGHT)

BODY_COL = (0.78, 0.12, 0.10)
GLASS_COL = (0.16, 0.24, 0.32)
BURN_COL = (0.12, 0.10, 0.09)


def sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def norm(v):
    l = sqrt(v[0] ** 2 + v[1] ** 2 + v[2] ** 2) or 1.0
    return (v[0] / l, v[1] / l, v[2] / l)


def mix(c1, c2, t):
    t = 0.0 if t < 0 else (1.0 if t > 1 else t)
    return (c1[0] + (c2[0] - c1[0]) * t, c1[1] + (c2[1] - c1[1]) * t,
            c1[2] + (c2[2] - c1[2]) * t)


class Game(Widget):
    GRID = 5.0
    GRID_N = 9          # +/- hucre sayisi

    def __init__(self, **kw):
        super().__init__(**kw)
        self.world = World()
        self.car = Car(self.world)
        self.touches = {}
        self.keys = set()
        self.wire = False
        self.yaw = 0.0
        self.cam = [-9.0, 4.0, 0.0]
        self.look = [0.0, 1.0, 0.0]
        self.grid_cache = {}
        self.hud = Label(text="", font_size="17sp", halign="left", valign="top",
                         color=(1, 1, 1, 1), size_hint=(None, None))
        self.add_widget(self.hud)
        self.btn_labels = {}
        names = {"left": "<", "right": ">", "gas": "GAZ", "brake": "FREN",
                 "rev": "GERI", "reset": "R", "wire": "W"}
        for k, t in names.items():
            lb = Label(text=t, font_size="20sp", size_hint=(None, None))
            self.btn_labels[k] = lb
            self.add_widget(lb)
        Window.bind(on_key_down=self.key_down, on_key_up=self.key_up)
        Clock.schedule_interval(self.tick, 1 / 60.0)

    # ---------------- girdi ----------------
    def key_down(self, win, key, *a):
        self.keys.add(key)
        if key == 114:   # R: sifirla
            self.car.reset()
        if key == 99:    # C: tel kafes
            self.wire = not self.wire

    def key_up(self, win, key, *a):
        self.keys.discard(key)

    def btn_rects(self):
        w, h = self.width, self.height
        s = h * 0.24
        m = s * 0.15
        return {
            "left": (m, m, s, s),
            "right": (m * 2 + s, m, s, s),
            "gas": (w - s - m, m, s, s * 1.15),
            "brake": (w - s * 2 - m * 2, m, s, s),
            "rev": (w - s - m, m * 2 + s * 1.15, s, s * 0.6),
            "reset": (w - s * 0.8 - m, h - s * 0.7 - m, s * 0.8, s * 0.6),
            "wire": (w - s * 1.7 - m * 2, h - s * 0.7 - m, s * 0.8, s * 0.6),
        }

    def hit(self, pos):
        for name, (x, y, w, h) in self.btn_rects().items():
            if x <= pos[0] <= x + w and y <= pos[1] <= y + h:
                return name
        return None

    def on_touch_down(self, t):
        name = self.hit(t.pos)
        if name == "reset":
            self.car.reset()
        elif name == "wire":
            self.wire = not self.wire
        elif name:
            self.touches[t.uid] = name
        return True

    def on_touch_move(self, t):
        name = self.hit(t.pos)
        if name in (None, "reset", "wire"):
            self.touches.pop(t.uid, None)
        else:
            self.touches[t.uid] = name
        return True

    def on_touch_up(self, t):
        self.touches.pop(t.uid, None)
        return True

    # ---------------- dongu ----------------
    def tick(self, dt):
        car = self.car
        act = set(self.touches.values())
        k = self.keys
        up = 273 in k or 119 in k
        down = 274 in k or 115 in k
        left = 276 in k or 97 in k
        right = 275 in k or 100 in k
        thr = 0.0
        if "gas" in act or up:
            thr += 1.0
        if "rev" in act or down:
            thr -= 1.0
        car.throttle = thr
        car.brake = 1.0 if ("brake" in act or 32 in k) else 0.0
        steer = 0.0
        if "left" in act or left:
            steer += 1.0
        if "right" in act or right:
            steer -= 1.0
        fs = abs(car.forward_speed())
        car.steer_target = steer * 0.5 / (1.0 + fs / 9.0)
        car.update(dt)
        self.update_camera(dt)
        self.draw()

    def update_camera(self, dt):
        car = self.car
        hx, hz = car.heading()
        target_yaw = atan2(hz, hx)
        d = target_yaw - self.yaw
        d = (d + math.pi) % (2 * math.pi) - math.pi
        self.yaw += d * min(1.0, dt * 2.5)
        dx, dz = cos(self.yaw), sin(self.yaw)
        cx, cy, cz = car.cx, car.cy, car.cz
        want = (cx - dx * 9.5, cy + 3.4, cz - dz * 9.5)
        k = min(1.0, dt * 6.0)
        for i in range(3):
            self.cam[i] += (want[i] - self.cam[i]) * k
        gh = self.world.height(self.cam[0], self.cam[2]) + 1.0
        if self.cam[1] < gh:
            self.cam[1] = gh
        self.look = [cx + dx * 3.0, cy + 0.6, cz + dz * 3.0]

    # ---------------- projeksiyon ----------------
    def setup_proj(self):
        cam = tuple(self.cam)
        fwd = norm(sub(tuple(self.look), cam))
        right = norm(cross((0.0, 1.0, 0.0), fwd))
        upv = cross(fwd, right)
        self.P = (cam, fwd, right, upv)
        self.f = self.height * 0.95
        self.ox = self.width * 0.5
        self.oy = self.height * 0.52

    def proj(self, p):
        cam, fwd, right, upv = self.P
        dx, dy, dz = p[0] - cam[0], p[1] - cam[1], p[2] - cam[2]
        z = dx * fwd[0] + dy * fwd[1] + dz * fwd[2]
        if z < 0.4:
            return None
        x = dx * right[0] + dy * right[1] + dz * right[2]
        y = dx * upv[0] + dy * upv[1] + dz * upv[2]
        s = self.f / z
        return (self.ox + x * s, self.oy + y * s, z)

    # ---------------- cizim ----------------
    def gheight(self, i, j):
        key = (i, j)
        h = self.grid_cache.get(key)
        if h is None:
            h = self.world.height(i * self.GRID, j * self.GRID)
            if len(self.grid_cache) > 6000:
                self.grid_cache.clear()
            self.grid_cache[key] = h
        return h

    def draw(self):
        self.setup_proj()
        car = self.car
        world = self.world
        items = []   # (derinlik, renk, noktalar)

        cam, fwd, right, upv = self.P
        hz_dir = norm((fwd[0], 0.0, fwd[2]))
        far = self.proj((cam[0] + hz_dir[0] * 2000, cam[1], cam[2] + hz_dir[2] * 2000))
        horizon = far[1] if far else self.oy

        self.canvas.clear()
        with self.canvas:
            Color(0.40, 0.62, 0.90)
            Rectangle(pos=(0, 0), size=(self.width, self.height))
            Color(0.65, 0.82, 0.96)
            Rectangle(pos=(0, horizon), size=(self.width, max(0, self.height - horizon)))
            Color(0.27, 0.40, 0.22)
            Rectangle(pos=(0, 0), size=(self.width, max(0, min(self.height, horizon))))

            # arazi izgarasi (dunya koordinatlarina sabit)
            g = self.GRID
            ci = int(round((cam[0] + hz_dir[0] * 30) / g))
            cj = int(round((cam[2] + hz_dir[2] * 30) / g))
            N = self.GRID_N
            pts = {}
            for i in range(ci - N, ci + N + 1):
                for j in range(cj - N, cj + N + 1):
                    pts[(i, j)] = self.proj((i * g, self.gheight(i, j), j * g))
            Color(0.40, 0.58, 0.30)
            for i in range(ci - N, ci + N + 1):
                self.grid_line([pts[(i, j)] for j in range(cj - N, cj + N + 1)])
            for j in range(cj - N, cj + N + 1):
                self.grid_line([pts[(i, j)] for i in range(ci - N, ci + N + 1)])

            # golge
            nd = car.nodes
            sh = []
            for idx in (0, 2, 4, 6, 7, 5, 3, 1):
                pp = nd[idx]
                sh.append(self.proj((pp.x, world.height(pp.x, pp.z) + 0.03, pp.z)))
            if all(sh):
                Color(0, 0, 0, 0.35)
                self.poly([(q[0], q[1]) for q in sh])

            # bloklar
            for (bx, bz, hx, hz, top) in world.boxes:
                if abs(bx - cam[0]) > 160 or abs(bz - cam[2]) > 160:
                    continue
                y0 = -1.0
                c = [(bx - hx, y0, bz - hz), (bx + hx, y0, bz - hz),
                     (bx + hx, y0, bz + hz), (bx - hx, y0, bz + hz),
                     (bx - hx, top, bz - hz), (bx + hx, top, bz - hz),
                     (bx + hx, top, bz + hz), (bx - hx, top, bz + hz)]
                faces = ((4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                         (2, 3, 7, 6), (3, 0, 4, 7))
                base = (0.62, 0.62, 0.64) if hx > 1.5 or hz > 3 else (0.55, 0.42, 0.25)
                for fidx in faces:
                    self.add_face(items, [c[k] for k in fidx], base)

            self.add_car(items)

            # derinlik siralamasi (uzaktan yakina)
            items.sort(key=lambda it: -it[0])
            for z, col, pts2 in items:
                Color(*col)
                self.poly(pts2)

            if self.wire:
                self.draw_wire()

            act = set(self.touches.values())
            for name, (x, y, w, h) in self.btn_rects().items():
                on = name in act or (name == "wire" and self.wire)
                Color(1, 1, 1, 0.45 if on else 0.18)
                Rectangle(pos=(x, y), size=(w, h))
                Color(1, 1, 1, 0.8)
                Line(rectangle=(x, y, w, h), width=1.4)

        for name, (x, y, w, h) in self.btn_rects().items():
            lb = self.btn_labels[name]
            lb.size = (w, h)
            lb.pos = (x, y)
        kmh = int(abs(car.forward_speed()) * 3.6)
        dmg = min(100, int(car.damage() * 400))
        self.hud.size = (self.width, 40)
        self.hud.text_size = self.hud.size
        self.hud.pos = (14, self.height - 44)
        self.hud.text = "Ceyobeam 3D   %d km/h   Hasar: %%%d   Mesafe: %d m" % (
            kmh, dmg, int(car.cx))

    def grid_line(self, plist):
        seg = []
        for q in plist:
            if q is None:
                if len(seg) >= 4:
                    Line(points=seg, width=1.0)
                seg = []
            else:
                seg += [q[0], q[1]]
        if len(seg) >= 4:
            Line(points=seg, width=1.0)

    def poly(self, pts2):
        n = len(pts2)
        if n < 3:
            return
        verts = []
        for p in pts2:
            verts += [p[0], p[1], 0, 0]
        Mesh(vertices=verts, indices=list(range(n)), mode="triangle_fan")

    def add_face(self, items, pts3, color, dmg=0.0):
        """Yuzu yuzey normaline gore golgeleyip listeye ekle."""
        n = norm(cross(sub(pts3[1], pts3[0]), sub(pts3[2], pts3[0])))
        shade = 0.55 + 0.45 * abs(n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2])
        col = mix(color, BURN_COL, dmg)
        col = (col[0] * shade, col[1] * shade, col[2] * shade)
        pr = [self.proj(p) for p in pts3]
        if any(q is None for q in pr):
            return
        z = sum(q[2] for q in pr) / len(pr)
        items.append((z, col, [(q[0], q[1]) for q in pr]))

    def add_car(self, items):
        car = self.car
        nd = car.nodes
        L, U, C = car.L, car.U, car.C

        def P(i):
            p = nd[i]
            return (p.x, p.y, p.z)

        def d(*ids):
            return min(1.0, sum(nd[i].dmg for i in ids) / len(ids) * 6.0)

        def face(ids, col):
            self.add_face(items, [P(i) for i in ids], col, d(*ids))

        for s in (0, 1):
            for i in range(3):
                face((L(i, s), L(i + 1, s), U(i + 1, s), U(i, s)), BODY_COL)
        face((L(3, 0), L(3, 1), U(3, 1), U(3, 0)), BODY_COL)
        face((L(0, 0), L(0, 1), U(0, 1), U(0, 0)), BODY_COL)
        face((U(0, 0), U(1, 0), U(1, 1), U(0, 1)), BODY_COL)   # bagaj
        face((U(2, 0), U(3, 0), U(3, 1), U(2, 1)), BODY_COL)   # kaput
        for s in (0, 1):
            face((U(1, s), U(2, s), C(1, s), C(0, s)), GLASS_COL)
        face((U(1, 0), U(1, 1), C(0, 1), C(0, 0)), GLASS_COL)   # arka cam
        face((U(2, 0), U(2, 1), C(1, 1), C(1, 0)), GLASS_COL)   # on cam
        face((C(0, 0), C(1, 0), C(1, 1), C(0, 1)), BODY_COL)    # tavan

        # tekerlekler (rl, rr, fl, fr)
        w = car.wheels
        lat = norm(((w[0].x + w[2].x) - (w[1].x + w[3].x),
                    (w[0].y + w[2].y) - (w[1].y + w[3].y),
                    (w[0].z + w[2].z) - (w[1].z + w[3].z)))
        hx, hz = car.heading()
        fwd_c = norm((hx, 0.0, hz))
        up_c = norm(cross(lat, fwd_c))
        fwd_c = norm(cross(up_c, lat))
        cs, sn = cos(car.steer), sin(car.steer)
        for wi, wn in enumerate(w):
            side = 1.0 if wi % 2 == 0 else -1.0   # sol +, sag -
            r = wn.r
            f = fwd_c
            if wi >= 2:   # on tekerler direksiyonla doner
                f = norm((hx * cs + hz * sn, 0.0, -hx * sn + hz * cs))
            for off, col in ((-0.14 * side, (0.05, 0.05, 0.05)),
                             (0.14 * side, (0.09, 0.09, 0.10))):
                pts = []
                for a in range(12):
                    ang = a * math.pi / 6
                    c1, s1 = cos(ang) * r, sin(ang) * r
                    pts.append((wn.x + f[0] * c1 + up_c[0] * s1 + lat[0] * off,
                                wn.y + f[1] * c1 + up_c[1] * s1 + lat[1] * off,
                                wn.z + f[2] * c1 + up_c[2] * s1 + lat[2] * off))
                self.add_face(items, pts, col)
            hub = []
            for a in range(8):
                ang = a * math.pi / 4
                c1, s1 = cos(ang) * r * 0.5, sin(ang) * r * 0.5
                off = 0.15 * side
                hub.append((wn.x + f[0] * c1 + up_c[0] * s1 + lat[0] * off,
                            wn.y + f[1] * c1 + up_c[1] * s1 + lat[1] * off,
                            wn.z + f[2] * c1 + up_c[2] * s1 + lat[2] * off))
            self.add_face(items, hub, (0.62, 0.62, 0.66))

    def draw_wire(self):
        """Yaylari gerilmeye gore renklendirerek ciz (BeamNG tel kafes gorunumu)."""
        for b in self.car.beams:
            if b.broken:
                continue
            a = self.proj((b.A.x, b.A.y, b.A.z))
            c = self.proj((b.B.x, b.B.y, b.B.z))
            if not a or not c:
                continue
            t = min(1.0, abs(b.strain) / (b.yl * 3.0))
            Color(*mix((0.3, 0.8, 1.0), (1.0, 0.2, 0.1), t))
            Line(points=[a[0], a[1], c[0], c[1]], width=1.3)


class CeyobeamApp(App):
    title = "Ceyobeam"

    def build(self):
        Window.clearcolor = (0.4, 0.62, 0.9, 1)
        return Game()


if __name__ == "__main__":
    CeyobeamApp().run()
