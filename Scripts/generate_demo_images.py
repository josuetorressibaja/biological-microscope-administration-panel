"""Draws the synthetic micrographs used by the demo collection.

Each specimen is a scene described in micrometers around the point (0, 0). Every objective renders
the same scene at its own scale, so the images are concentric like those of a real microscope.
They are illustrations, not photographs. It also writes where the structures named in LESSONS ended up
(annotations.json), to be shown as sample annotations.

Usage: python3 Scripts/generate_demo_images.py   (needs Pillow and numpy)
"""
import json
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUTPUT = Path(__file__).resolve().parent.parent / "Backend.Infrastructure/Persistence/DemoImages"
SIZE = (2400, 1800)
MICRONS_PER_PIXEL = {4: 1.5, 10: 0.6, 40: 0.15, 100: 0.06}  # keep in sync with DemoDataSeeder


class Field:
    """Canvas of one objective. Coordinates and sizes are in micrometers."""

    def __init__(self, objective, background):
        self.scale = 1 / MICRONS_PER_PIXEL[objective]
        self.background = background
        self.image = Image.new("RGB", SIZE, background)
        self.half = (SIZE[0] / 2 / self.scale, SIZE[1] / 2 / self.scale)
        self.marks = []

    def mark(self, label, x, y, r):
        """Remembers where a structure is, if its center is in the image."""
        if abs(x) < self.half[0] and abs(y) < self.half[1]:
            self.marks.append((label, x, y, r))

    def _px(self, x, y):
        return SIZE[0] / 2 + x * self.scale, SIZE[1] / 2 + y * self.scale

    def sees(self, x, y, r):
        return abs(x) < self.half[0] + r and abs(y) < self.half[1] + r

    def shape(self, points, color, alpha=1.0, soft=0.0):
        """Filled polygon, blended with the given opacity and edge softness."""
        pts = [self._px(*p) for p in points]
        pad = 3 * soft * self.scale + 3
        x0 = max(0, int(min(p[0] for p in pts) - pad))
        y0 = max(0, int(min(p[1] for p in pts) - pad))
        x1 = min(SIZE[0], int(max(p[0] for p in pts) + pad))
        y1 = min(SIZE[1], int(max(p[1] for p in pts) + pad))
        if x1 <= x0 or y1 <= y0:
            return
        ss = 2 if (x1 - x0) * (y1 - y0) < 4_000_000 else 1
        mask = Image.new("L", ((x1 - x0) * ss, (y1 - y0) * ss), 0)
        ImageDraw.Draw(mask).polygon([((x - x0) * ss, (y - y0) * ss) for x, y in pts], fill=round(255 * alpha))
        mask = mask.resize((x1 - x0, y1 - y0), Image.LANCZOS) if ss > 1 else mask
        if soft * self.scale > 0.4:
            mask = mask.filter(ImageFilter.GaussianBlur(soft * self.scale))
        self.image.paste(Image.new("RGB", mask.size, color), (x0, y0), mask)

    def ellipse(self, x, y, rx, ry, color, alpha=1.0, soft=0.0, angle=0.0, wobble=0.0, seed=0):
        if not self.sees(x, y, max(rx, ry) + 3 * soft):
            return
        rnd = random.Random(seed)
        phases = [rnd.uniform(0, math.tau) for _ in range(3)]
        points = []
        for i in range(72):
            t = math.tau * i / 72
            k = 1 + wobble * sum(math.sin((n + 2) * t + p) for n, p in enumerate(phases)) / 3
            px, py = rx * k * math.cos(t), ry * k * math.sin(t)
            points.append((x + px * math.cos(angle) - py * math.sin(angle),
                           y + px * math.sin(angle) + py * math.cos(angle)))
        self.shape(points, color, alpha, soft)

    def ribbon(self, path, width, color, alpha=1.0, soft=0.0):
        left, right = [], []
        for i, (x, y) in enumerate(path):
            ax, ay = path[max(0, i - 1)]
            bx, by = path[min(len(path) - 1, i + 1)]
            d = math.hypot(bx - ax, by - ay) or 1
            nx, ny = -(by - ay) / d * width / 2, (bx - ax) / d * width / 2
            left.append((x + nx, y + ny))
            right.append((x - nx, y - ny))
        self.shape(left + right[::-1], color, alpha, soft)

    def finish(self, seed):
        """Uneven illumination, optical blur and sensor noise."""
        rng = np.random.default_rng(seed)
        pixels = np.asarray(self.image.filter(ImageFilter.GaussianBlur(1.1)), dtype=np.float32)
        yy, xx = np.mgrid[-1:1:SIZE[1] * 1j, -1:1:SIZE[0] * 1j]
        light = 1.03 - 0.13 * (xx**2 + yy**2) + 0.015 * xx
        coarse = Image.fromarray(rng.normal(128, 40, (24, 32)).clip(0, 255).astype(np.uint8)).resize(SIZE, Image.BICUBIC)
        light += (np.asarray(coarse, dtype=np.float32) - 128) / 128 * 0.02
        pixels = pixels * light[..., None] + rng.normal(0, 1.6, (SIZE[1], SIZE[0], 1))
        return Image.fromarray(pixels.clip(0, 255).astype(np.uint8))


def scatter(rnd, count, extent, gap, first=(0, 0)):
    """Random points at least `gap` apart, starting with one at the center of the field."""
    points = [first]
    for _ in range(count * 30):
        if len(points) >= count:
            break
        p = (rnd.uniform(-extent[0], extent[0]), rnd.uniform(-extent[1], extent[1]))
        if all(math.dist(p, q) > gap for q in points):
            points.append(p)
    return points


def curve(rnd, x, y, angle, length, step, bend):
    path, turn = [(x, y)], 0.0
    for _ in range(int(length / step)):
        turn = 0.92 * turn + rnd.gauss(0, bend)
        angle += turn
        x, y = x + step * math.cos(angle), y + step * math.sin(angle)
        path.append((x, y))
    return path


def centered(path):
    mx, my = path[len(path) // 2]
    return [(x - mx, y - my) for x, y in path]


def debris(f, rnd, extent, count, color):
    for _ in range(count):
        r = rnd.uniform(0.3, 1.6)
        f.ellipse(rnd.uniform(-extent[0], extent[0]), rnd.uniform(-extent[1], extent[1]), r, r * rnd.uniform(0.6, 1),
                  color, 0.35, soft=0.4, seed=rnd.random())


def gloeocapsa(f, rnd):
    debris(f, rnd, (720, 540), 500, (150, 160, 130))
    for i, (cx, cy) in enumerate(scatter(rnd, 170, (720, 540), 62)):
        cells = rnd.choice([1, 2, 2, 4, 4, 8]) if i else 4
        ring = {1: 0, 2: 5, 4: 7.5, 8: 12}[cells]
        turn = rnd.uniform(0, math.tau)
        f.mark("Vaina gelatinosa", cx, cy, ring + 16.4)
        for k in range(4, 0, -1):  # concentric sheaths
            r = ring + 6 + 2.6 * k
            f.ellipse(cx, cy, r, r * 0.95, (196, 178, 120), 0.20, soft=0.5, wobble=0.05, seed=i)
            f.ellipse(cx, cy, r - 0.7, r * 0.95 - 0.7, (222, 214, 178), 0.35, soft=0.3, wobble=0.05, seed=i)
        for c in range(cells):
            a = turn + math.tau * c / cells
            x, y = cx + ring * math.cos(a), cy + ring * math.sin(a)
            f.mark("Célula", x, y, 5.4)
            f.ellipse(x, y, 5.4, 5.2, (206, 200, 150), 0.7, soft=0.3)
            f.ellipse(x, y, 3.9, 3.7, (62, 118, 104), 0.92, soft=0.25, wobble=0.04, seed=c)
            f.ellipse(x - 0.7, y - 0.8, 2.0, 1.8, (102, 156, 132), 0.6, soft=0.6)
            for _ in range(9):
                f.ellipse(x + rnd.gauss(0, 1.5), y + rnd.gauss(0, 1.5), 0.32, 0.32, (34, 78, 72), 0.7, soft=0.08)


def nostoc(f, rnd):
    debris(f, rnd, (720, 540), 400, (150, 150, 120))
    for i, (cx, cy) in enumerate(scatter(rnd, 80, (740, 560), 95)):
        path = curve(rnd, cx, cy, rnd.uniform(0, math.tau), rnd.uniform(180, 320), 3.9, 0.07)
        if i == 0:
            path = centered(path)
        f.ribbon(path[::3], 13, (205, 206, 160), 0.35, soft=1.5)
        for n, (x, y) in enumerate(path):
            if n % 13 == 6 or (i == 0 and n == len(path) // 2):  # heterocyst
                f.mark("Heterocisto", x, y, 3.6)
                f.ellipse(x, y, 3.1, 2.9, (188, 170, 92), 0.95, soft=0.2)
                f.ellipse(x, y, 2.3, 2.1, (226, 214, 150), 0.95, soft=0.3)
            else:
                f.ellipse(x, y, 2.15, 2.0, (70, 122, 96), 0.95, soft=0.15)
                f.ellipse(x - 0.4, y - 0.5, 1.0, 0.9, (116, 164, 124), 0.6, soft=0.3)


def staphylococcus(f, rnd):
    for i, (cx, cy) in enumerate(scatter(rnd, 130, (180, 135), 20)):
        placed = [(cx, cy)]
        for _ in range(rnd.randint(5, 32) if i else 26):
            bx, by = rnd.choice(placed)
            for _ in range(8):
                a = rnd.uniform(0, math.tau)
                p = (bx + 0.92 * math.cos(a), by + 0.92 * math.sin(a))
                if all(math.dist(p, q) > 0.8 for q in placed):
                    placed.append(p)
                    break
        for n, (x, y) in enumerate(placed):
            r = rnd.uniform(0.44, 0.52)
            f.ellipse(x, y, r, r * 0.96, (74, 38, 122), 0.92, soft=0.07)
            f.ellipse(x - 0.12, y - 0.13, r * 0.45, r * 0.4, (138, 98, 178), 0.55, soft=0.1)


def spirogyra(f, rnd):
    debris(f, rnd, (1800, 1350), 500, (150, 165, 130))
    for i in range(26):
        angle = rnd.gauss(0.35, 0.35)
        start = (rnd.uniform(-2600, 1200), rnd.uniform(-1700, 1500))
        path = curve(rnd, *start, angle, 3800, 12, 0.0016)
        if i == 25:
            path = centered(path)
        width, cell = 42, 130
        f.ribbon(path, width + 3, (120, 142, 96), 0.75, soft=0.5)
        f.ribbon(path, width, (224, 232, 196), 0.92, soft=0.5)
        fine = [((1 - t / 6) * a[0] + t / 6 * b[0], (1 - t / 6) * a[1] + t / 6 * b[1])
                for a, b in zip(path, path[1:]) for t in range(6)]
        for phase in (0, math.pi):  # helical chloroplasts, 2 um per step
            strand = []
            for k in range(1, len(fine) - 1):
                dx, dy = fine[k + 1][0] - fine[k - 1][0], fine[k + 1][1] - fine[k - 1][1]
                d = math.hypot(dx, dy) or 1
                off = math.sin(k * 2 / 52 * math.tau + phase) * (width / 2 - 5)
                strand.append((fine[k][0] - dy / d * off, fine[k][1] + dx / d * off))
            for a in range(0, len(strand) - 40, 40):
                if f.sees(*strand[a + 20], 60):
                    f.ribbon(strand[a:a + 42], 6.5, (48, 124, 48), 0.85, soft=0.6)
            for k in range(5, len(strand), 7):
                f.ellipse(*strand[k], 1.7, 1.7, (24, 82, 36), 0.85, soft=0.25)
        for k in range(20, len(path) - 1, round(cell / 12)):  # cross walls and nuclei
            (ax, ay), (bx, by) = path[k], path[k + 1]
            d = math.hypot(bx - ax, by - ay)
            nx, ny = -(by - ay) / d * width / 2, (bx - ax) / d * width / 2
            f.mark("Pared transversal", ax, ay, 23)
            f.ribbon([(ax + nx, ay + ny), (ax, ay), (ax - nx, ay - ny)], 2.2, (108, 132, 88), 0.9, soft=0.3)
            if k + 5 < len(path):
                f.mark("Núcleo", *path[k + 5], 8)
                f.ellipse(*path[k + 5], 6, 5, (176, 190, 146), 0.9, soft=0.6)
                f.ellipse(*path[k + 5], 2.2, 2.2, (120, 130, 96), 0.9, soft=0.3)


def volvox(f, rnd):
    debris(f, rnd, (1800, 1350), 700, (150, 165, 140))
    for i, (cx, cy) in enumerate(scatter(rnd, 26, (1700, 1250), 560)):
        r = rnd.uniform(170, 260) if i else 240
        f.ellipse(cx, cy, r + 9, r + 9, (176, 204, 160), 0.5, soft=4)
        f.ellipse(cx, cy, r, r, (214, 230, 196), 0.85, soft=2)
        for _ in range(rnd.randint(4, 9)):  # daughter colonies
            a, d = rnd.uniform(0, math.tau), r * math.sqrt(rnd.uniform(0, 0.42))
            x, y, q = cx + d * math.cos(a), cy + d * math.sin(a), rnd.uniform(26, 46)
            f.mark("Colonia hija", x, y, q)
            f.ellipse(x, y, q, q, (84, 146, 62), 0.8, soft=2)
            for _ in range(90):
                b, e = rnd.uniform(0, math.tau), q * math.sqrt(rnd.random())
                f.ellipse(x + e * math.cos(b), y + e * math.sin(b), 2.6, 2.6, (40, 104, 40), 0.7, soft=0.5)
        cells = 900
        for n in range(cells):  # somatic cells, evenly spread over the sphere
            z = 1 - (n + 0.5) / cells
            a, d = n * 2.399963, r * math.sqrt(1 - z * z)
            x, y = cx + d * math.cos(a), cy + d * math.sin(a)
            f.ellipse(x, y, 2.9, 2.9, (58, 126, 48), 0.85, soft=0.35)
            f.ellipse(x + 0.8, y - 0.8, 0.7, 0.7, (196, 82, 44), 0.8, soft=0.1)


def paramecium(f, rnd):
    debris(f, rnd, (1800, 1350), 1200, (150, 150, 140))
    for i, (cx, cy) in enumerate(scatter(rnd, 46, (1700, 1250), 300)):
        a = rnd.uniform(0, math.tau) if i else 0.4
        ca, sa, s = math.cos(a), math.sin(a), rnd.uniform(0.85, 1.12)
        at = lambda u, v: (cx + s * (u * ca - v * sa), cy + s * (u * sa + v * ca))
        outline = []
        for k in range(120):
            t = math.tau * k / 120
            u = 105 * math.cos(t)
            v = (27 + 0.07 * u) * math.sin(t) * (1 - 0.10 * math.cos(2 * t)) - (6 * math.exp(-((u + 15) / 34) ** 2) if math.sin(t) < 0 else 0) * -1
            outline.append((u, v))
        if f.scale > 0.9:  # cilia
            for k in range(0, 1200):
                t = math.tau * k / 1200
                j = int(k / 10) % 120
                u, v = outline[j]
                u2, v2 = outline[(j + 1) % 120]
                w = (k % 10) / 10
                u, v = u + (u2 - u) * w, v + (v2 - v) * w
                L = 1 + 7.5 / max(20, math.hypot(u, v))
                f.ribbon([at(u, v), at(u * L + 1.5, v * (1 + 7.5 / 27))], 0.45, (130, 128, 112), 0.6, soft=0.1)
        f.shape([at(u, v) for u, v in outline], (126, 120, 92), 0.9, soft=0.5)
        f.shape([at(u * 0.985, v * 0.94) for u, v in outline], (212, 204, 172), 0.92, soft=0.8)
        for _ in range(240):  # cytoplasm
            u = rnd.uniform(-92, 92)
            v = rnd.uniform(-0.8, 0.8) * (26 + 0.07 * u) * math.sqrt(1 - (u / 105) ** 2)
            f.ellipse(*at(u, v), *(2 * [rnd.uniform(0.5, 1.8)]), rnd.choice([(160, 148, 108), (184, 172, 130)]), 0.6, soft=0.3)
        for _ in range(9):  # food vacuoles
            u, v = rnd.uniform(-65, 75), rnd.uniform(-13, 13)
            q = rnd.uniform(3.5, 6.5)
            f.ellipse(*at(u, v), q, q, (150, 116, 70), 0.75, soft=0.5)
        f.mark("Macronúcleo", *at(4, 4), 19)
        f.ellipse(*at(4, 4), 19, 10, (142, 130, 104), 0.75, soft=1.2, angle=a, wobble=0.06, seed=i)  # macronucleus
        f.mark("Micronúcleo", *at(17, -8), 5)
        f.ellipse(*at(17, -8), 3.4, 2.6, (104, 92, 76), 0.85, soft=0.4)
        for u in (-62, 62):  # contractile vacuoles
            f.mark("Vacuola contráctil", *at(u, 0), 15)
            for k in range(7):
                b = math.tau * k / 7
                f.ribbon([at(u + 6 * math.cos(b), 6 * math.sin(b)), at(u + 14 * math.cos(b), 13 * math.sin(b))], 1.5, (236, 232, 212), 0.85, soft=0.3)
            f.ellipse(*at(u, 0), 7.5, 7.5, (150, 144, 118), 0.8, soft=0.4)
            f.ellipse(*at(u, 0), 6.7, 6.7, (240, 237, 222), 0.95, soft=0.5)


SPECIMENS = {
    "1TB01": (gloeocapsa, (10, 40, 100), (236, 238, 226)),
    "1TB02": (nostoc, (10, 40, 100), (236, 238, 224)),
    "2TB01": (staphylococcus, (40, 100), (243, 236, 240)),
    "3PR01": (spirogyra, (4, 10, 40), (237, 241, 231)),
    "3PR02": (volvox, (4, 10, 40), (235, 240, 232)),
    "4PR01": (paramecium, (4, 10, 40), (233, 235, 229)),
}

# What is annotated, on which images, in the order of the guided tour.
LESSONS = {
    "1TB01_100x": {
        "Vaina gelatinosa": "Capas concéntricas de mucílago que envuelven a cada grupo de células y lo protegen de la desecación.",
        "Célula": "Células esféricas que tras dividirse quedan juntas dentro de la vaina, en grupos de 2, 4 u 8.",
    },
    "1TB02_100x": {
        "Heterocisto": "Célula de pared gruesa y contenido claro, especializada en fijar nitrógeno atmosférico.",
    },
    "3PR01_40x": {
        "Pared transversal": "Tabique que separa una célula de la siguiente a lo largo del filamento.",
        "Núcleo": "Queda suspendido en el centro de la célula, entre los cloroplastos en espiral.",
    },
    "3PR02_10x": {
        "Colonia hija": "Colonias jóvenes que crecen dentro de la madre y se liberan cuando esta se rompe.",
    },
    "4PR01_40x": {
        "Macronúcleo": "El núcleo grande, que controla las funciones cotidianas de la célula.",
        "Micronúcleo": "Mucho más pequeño y pegado al macronúcleo; interviene en la reproducción sexual.",
        "Vacuola contráctil": "Expulsa el exceso de agua. Hay una hacia cada extremo, con canales en forma de estrella.",
    },
}


def annotations(field, lesson):
    """The marks of a lesson as fractions of the image, each structure starting with its most central example."""
    width, height = 2 * field.half[0], 2 * field.half[1]
    result = []
    for label, description in lesson.items():
        found = sorted((m for m in field.marks if m[0] == label), key=lambda m: math.hypot(m[1], m[2]))
        for n, (_, x, y, r) in enumerate(found):
            result.append({"label": label, "description": description if n == 0 else None,
                           "x": round(0.5 + x / width, 4), "y": round(0.5 + y / height, 4), "radius": round(r / width, 4)})
    return result


def render(job):
    code, objective = job
    draw, _, background = SPECIMENS[code]
    field = Field(objective, background)
    draw(field, random.Random(code))  # same seed: every objective sees the same scene
    path = OUTPUT / f"{code}_{objective}x.jpg"
    field.finish(objective).save(path, quality=82, optimize=True)
    return path.name, annotations(field, LESSONS.get(path.stem, {}))


if __name__ == "__main__":
    from multiprocessing import Pool

    OUTPUT.mkdir(parents=True, exist_ok=True)
    jobs = [(code, objective) for code, (_, objectives, _) in SPECIMENS.items() for objective in objectives]
    with Pool(4) as pool:
        lessons = {name: marks for name, marks in pool.imap(render, jobs) if marks}
    (OUTPUT / "annotations.json").write_text(json.dumps(lessons, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for name, marks in lessons.items():
        print(name, len(marks), "annotations")
