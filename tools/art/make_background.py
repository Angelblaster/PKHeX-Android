"""원본 꽃잎 배경 생성기 (저작권 캐릭터 없음). 갤럭시 탭 S8 Ultra(2960x1848) 기준.
사용: python3 make_background.py <출력폴더>"""
import math, random, sys
from PIL import Image, ImageDraw, ImageFilter

W, H = 2960, 2960  # 정사각 → UniformToFill 로 가로/세로 모두 대응

def petal(draw, cx, cy, size, angle, color):
    # 끝이 뾰족한 꽃잎(두 원호) 다각형
    pts = []
    for i in range(41):
        t = i / 40 * math.pi
        x = math.sin(t) * size * 0.38
        y = -math.cos(t) * size
        pts.append((x, y))
    for i in range(41):
        t = math.pi - i / 40 * math.pi
        x = -math.sin(t) * size * 0.38
        y = -math.cos(t) * size
        pts.append((x, y))
    a = math.radians(angle)
    pts = [(cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a)) for x, y in pts]
    draw.polygon(pts, fill=color)

def make(dark: bool, path: str):
    random.seed(908)
    top = (22, 20, 33) if dark else (246, 244, 252)
    bottom = (18, 30, 28) if dark else (238, 248, 242)
    img = Image.new("RGB", (W, H))
    px = img.load()
    for y in range(H):
        t = y / H
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        for x in range(W):
            px[x, y] = c

    # 큰 번짐(초록/분홍)
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    g = ImageDraw.Draw(glow)
    a = 70 if dark else 55
    g.ellipse([W * 0.55, H * 0.55, W * 1.25, H * 1.2], fill=(84, 186, 120, a))
    g.ellipse([-W * 0.25, H * 0.65, W * 0.45, H * 1.25], fill=(214, 70, 143, int(a * 0.8)))
    g.ellipse([W * 0.7, -H * 0.2, W * 1.3, H * 0.3], fill=(214, 70, 143, int(a * 0.6)))
    glow = glow.filter(ImageFilter.GaussianBlur(220))
    img = Image.alpha_composite(img.convert("RGBA"), glow)

    # 꽃잎: 아래쪽·오른쪽 가장자리에 주로 (콘텐츠가 비는 곳)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    colors = [(92, 190, 120), (130, 205, 140), (222, 86, 150), (240, 140, 180)]
    for _ in range(46):
        edge = random.random()
        if edge < 0.55:
            x, y = random.uniform(0, W), random.uniform(H * 0.62, H)
        elif edge < 0.85:
            x, y = random.uniform(W * 0.72, W), random.uniform(0, H)
        else:
            x, y = random.uniform(0, W * 0.25), random.uniform(H * 0.3, H)
        size = random.uniform(40, 130)
        col = random.choice(colors)
        alpha = random.randint(40, 95) if dark else random.randint(45, 110)
        petal(d, x, y, size, random.uniform(0, 360), col + (alpha,))
    layer = layer.filter(ImageFilter.GaussianBlur(1.2))
    img = Image.alpha_composite(img, layer)
    img.convert("RGB").resize((1480, 1480), Image.LANCZOS).save(path, quality=86, optimize=True)

out = sys.argv[1]
make(False, f"{out}/petal_light.jpg")
make(True, f"{out}/petal_dark.jpg")
print("ok")
