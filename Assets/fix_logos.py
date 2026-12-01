"""按用户提供的素材重建 logo：Codex / CodeBuddy 品牌图，以及程序主图标（圆角）。"""
import os

from PIL import Image, ImageDraw

SRC = r"C:\Users\gzh17\.workbuddy-ai\clipboard-images"
OUT = os.path.join(os.path.dirname(__file__), "logos")
APP = os.path.dirname(__file__)

CODEX = os.path.join(SRC, "clipboard-2026-12-01T03-51-53-500Z-8f5ee4ce.png")
CODEBUDDY = os.path.join(SRC, "clipboard-2026-12-01T03-51-53-502Z-941ac794.png")
APPLOGO = os.path.join(SRC, "clipboard-2026-12-01T03-51-53-503Z-ddfe8643.jpg")


def strip_white(img, thresh=232):
    """把与画布边缘连通的白色背景设为透明，保留图形内部的白色。"""
    img = img.convert("RGBA")
    w, h = img.size
    mask = Image.new("L", (w, h), 0)
    px = img.load()
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            mp[x, y] = 255 if (r > thresh and g > thresh and b > thresh) else 0

    for seed in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        if mp[seed] == 255:
            ImageDraw.floodfill(mask, seed, 128, thresh=0)

    alpha = mask.point(lambda v: 0 if v == 128 else 255)
    img.putalpha(alpha)
    return img


def fit_square(img, size=128):
    img = img.convert("RGBA")
    bbox = img.getbbox()
    if bbox:
        img = img.crop(bbox)
    w, h = img.size
    side = max(w, h)
    pad = int(side * 0.04)
    canvas = Image.new("RGBA", (side + pad * 2, side + pad * 2), (0, 0, 0, 0))
    canvas.paste(img, ((side + pad * 2 - w) // 2, (side + pad * 2 - h) // 2), img)
    return canvas.resize((size, size), Image.LANCZOS)


def rounded(img, radius_ratio=0.225, size=256):
    img = img.convert("RGBA").resize((size, size), Image.LANCZOS)
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        [0, 0, size - 1, size - 1], radius=int(size * radius_ratio), fill=255)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    return out


if __name__ == "__main__":
    # 1) Codex：取上方云朵图形
    src = Image.open(CODEX).convert("RGBA")
    w, h = src.size
    cloud = src.crop((0, 0, w, int(h * 0.60)))
    fit_square(strip_white(cloud), 128).save(os.path.join(OUT, "codex.png"), "PNG", optimize=True)
    print("codex.png ok")

    # 2) CodeBuddy：保留圆角方块本体
    cb = strip_white(Image.open(CODEBUDDY))
    fit_square(cb, 128).save(os.path.join(OUT, "codebuddy.png"), "PNG", optimize=True)
    print("codebuddy.png ok")

    # 3) 程序主图标：圆角处理
    app = rounded(Image.open(APPLOGO), 0.225, 256)
    app.save(os.path.join(APP, "app-logo.png"), "PNG", optimize=True)
    app.resize((128, 128), Image.LANCZOS).save(os.path.join(OUT, "..", "app-logo-128.png"), "PNG", optimize=True)
    app.save(
        os.path.join(APP, "app.ico"),
        sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)],
    )
    print("app.ico ok")
