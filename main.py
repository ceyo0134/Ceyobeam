"""Ceyobeam - BeamNG tarzi 2D soft-body araba crash simulatoru (Kivy)."""
from kivy.app import App
from kivy.clock import Clock
from kivy.core.window import Window
from kivy.graphics import Color, Ellipse, Line, Rectangle, Mesh
from kivy.uix.label import Label
from kivy.uix.widget import Widget

from physics import Car, Terrain


def lerp(a, b, t):
    return a + (b - a) * t


def strain_color(s, yld):
    """Gerilme -> renk. Mavi (rahat) -> sari -> kirmizi (deforme)."""
    t = min(1.0, abs(s) / (yld * 3.0))
    if t < 0.5:
        k = t * 2
        return (lerp(0.25, 1.0, k), lerp(0.75, 0.85, k), lerp(1.0, 0.2, k))
    k = (t - 0.5) * 2
    return (1.0, lerp(0.85, 0.15, k), lerp(0.2, 0.1, k))


class Game(Widget):
    def __init__(self, **kw):
        super().__init__(**kw)
        self.terrain = Terrain()
        self.car = Car(self.terrain)
        self.touches = {}
        self.keys = set()
        self.cam_x = 0.0
        self.cam_y = 2.5
        self.hud = Label(text="", font_size="18sp", halign="left", valign="top",
                         color=(1, 1, 1, 1), size_hint=(None, None))
        self.add_widget(self.hud)
        Window.bind(on_key_down=self.key_down, on_key_up=self.key_up)
        Clock.schedule_interval(self.tick, 1 / 60.0)

    # --- girdi ---
    def ppm(self):
        return max(18.0, Window.height / 15.0)

    def key_down(self, win, key, *a):
        self.keys.add(key)

    def key_up(self, win, key, *a):
        self.keys.discard(key)

    def btn_rects(self):
        w, h = self.width, self.height
        s = h * 0.28
        return {
            "gas": (w - s * 1.15, s * 0.15, s, s),
            "brake": (s * 0.15, s * 0.15, s, s),
            "rev": (s * 1.3, s * 0.15, s, s),
            "reset": (w - s * 0.85, h - s * 0.75, s * 0.7, s * 0.6),
        }

    def hit(self, pos):
        for name, (x, y, w, h) in self.btn_rects().items():
            if x <= pos[0] <= x + w and y <= pos[1] <= y + h:
                return name
        return None

    def on_touch_down(self, t):
        name = self.hit(t.pos)
        if name == "reset":
            self.car.reset(self.car.cx)
            return True
        if name:
            self.touches[t.uid] = name
        return True

    def on_touch_move(self, t):
        name = self.hit(t.pos)
        if name:
            self.touches[t.uid] = name
        else:
            self.touches.pop(t.uid, None)
        return True

    def on_touch_up(self, t):
        self.touches.pop(t.uid, None)
        return True

    # --- dongu ---
    def tick(self, dt):
        active = set(self.touches.values())
        up = 273 in self.keys or 119 in self.keys
        down = 274 in self.keys or 115 in self.keys
        space = 32 in self.keys
        if 114 in self.keys:  # R
            self.car.reset(self.car.cx)
            self.keys.discard(114)
        thr = 0.0
        if "gas" in active or up:
            thr += 1.0
        if "rev" in active or down:
            thr -= 1.0
        self.car.throttle = thr
        self.car.brake = 1.0 if ("brake" in active or space) else 0.0
        self.car.update(dt)

        self.cam_x += (self.car.cx + self.car.forward_speed * 0.25 - self.cam_x) * min(1.0, dt * 4)
        self.cam_y += (max(2.5, self.car.cy + 1.0) - self.cam_y) * min(1.0, dt * 3)
        self.draw()

    def to_screen(self, x, y):
        k = self.ppm()
        return (self.width * 0.45 + (x - self.cam_x) * k,
                self.height * 0.42 + (y - self.cam_y) * k)

    def draw(self):
        c = self.car
        ter = self.terrain
        k = self.ppm()
        self.canvas.clear()
        with self.canvas:
            # gokyuzu
            Color(0.45, 0.68, 0.92)
            Rectangle(pos=self.pos, size=self.size)
            Color(0.62, 0.8, 0.96)
            Rectangle(pos=(0, self.height * 0.55), size=(self.width, self.height * 0.45))

            # arazi (dolu)
            x_left = self.cam_x - self.width * 0.45 / k - 2
            x_right = self.cam_x + self.width * 0.6 / k + 2
            xs = [x_left]
            for px in ter.xs:
                if x_left < px < x_right:
                    xs.append(px)
            xs.append(x_right)
            verts = []
            idx = []
            for i, px in enumerate(xs):
                h = ter.sample(px)[0]
                sx, sy = self.to_screen(px, h)
                bx, by = self.to_screen(px, -30)
                verts += [sx, sy, 0, 0, bx, by, 0, 0]
            for i in range(len(xs) - 1):
                a = i * 2
                idx += [a, a + 1, a + 2, a + 1, a + 2, a + 3]
            Color(0.33, 0.27, 0.2)
            Mesh(vertices=verts, indices=idx, mode="triangles")
            Color(0.35, 0.62, 0.28)
            pts = []
            for px in xs:
                sx, sy = self.to_screen(px, ter.sample(px)[0])
                pts += [sx, sy]
            Line(points=pts, width=3)

            # arac govdesi dolgu (alt ve ust sira + kabin)
            body = [c.nodes[i] for i in (0, 1, 2, 3, 7, 9, 8, 4)]
            poly = []
            for p in body:
                sx, sy = self.to_screen(p.x, p.y)
                poly += [sx, sy]
            Color(0.15, 0.2, 0.3, 0.55)
            Mesh(vertices=[v for i in range(0, len(poly), 2)
                           for v in (poly[i], poly[i + 1], 0, 0)],
                 indices=list(range(len(body))), mode="triangle_fan")

            # yaylar
            for b in c.beams:
                if b.broken:
                    continue
                A, B = c.nodes[b.a], c.nodes[b.b]
                col = strain_color(b.strain, b.yield_)
                Color(*col)
                ax, ay = self.to_screen(A.x, A.y)
                bx, by = self.to_screen(B.x, B.y)
                Line(points=[ax, ay, bx, by], width=1.6 if b.kind == "body" else 1.2)

            # noktalar + tekerler
            for p in c.nodes:
                sx, sy = self.to_screen(p.x, p.y)
                if p.wheel:
                    r = p.r * k
                    Color(0.05, 0.05, 0.05)
                    Ellipse(pos=(sx - r, sy - r), size=(2 * r, 2 * r))
                    Color(0.6, 0.6, 0.65)
                    r2 = r * 0.5
                    Ellipse(pos=(sx - r2, sy - r2), size=(2 * r2, 2 * r2))
                else:
                    Color(1, 1, 1)
                    Ellipse(pos=(sx - 3, sy - 3), size=(6, 6))

            # butonlar
            labels = {"gas": "GAZ", "brake": "FREN", "rev": "GERI", "reset": "R"}
            active = set(self.touches.values())
            for name, (x, y, w, h) in self.btn_rects().items():
                Color(1, 1, 1, 0.45 if name in active else 0.18)
                Rectangle(pos=(x, y), size=(w, h))
                Color(1, 1, 1, 0.8)
                Line(rectangle=(x, y, w, h), width=1.5)

        # HUD
        dmg = int(c.damage() * 100 * 4)
        dmg = min(100, dmg)
        kmh = int(abs(c.forward_speed) * 3.6)
        self.hud.text = "Ceyobeam   %d km/h   Hasar: %%%d   Mesafe: %d m" % (kmh, dmg, int(c.cx))
        self.hud.size = (self.width, 40)
        self.hud.text_size = self.hud.size
        self.hud.pos = (14, self.height - 44)
        # buton yazilari
        if not hasattr(self, "_btn_labels"):
            self._btn_labels = {}
            for name in self.btn_rects():
                lb = Label(text={"gas": "GAZ", "brake": "FREN", "rev": "GERI", "reset": "R"}[name],
                           font_size="20sp", size_hint=(None, None))
                self._btn_labels[name] = lb
                self.add_widget(lb)
        for name, (x, y, w, h) in self.btn_rects().items():
            lb = self._btn_labels[name]
            lb.size = (w, h)
            lb.pos = (x, y)


class CeyobeamApp(App):
    title = "Ceyobeam"

    def build(self):
        Window.clearcolor = (0.45, 0.68, 0.92, 1)
        return Game()


if __name__ == "__main__":
    CeyobeamApp().run()
