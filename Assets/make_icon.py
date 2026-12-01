"""生成 Skill Finder 应用图标（多尺寸 ICO）。"""
from PIL import Image, ImageDraw

S = 1024          # 超采样画布
PAD = 40
R = 224

img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# 渐变底
grad = Image.new("RGBA", (S, S))
gd = ImageDraw.Draw(grad)
c1 = (124, 92, 255)
c2 = (167, 139, 250)
for y in range(S):
    for_t = y / (S - 1)
    gd.line([(0, y), (S, y)], fill=(
        int(c1[0] + (c2[0] - c1[0]) * for_t),
        int(c1[1] + (c2[1] - c1[1]) * for_t),
        int(c1[2] + (c2[2] - c1[2]) * for_t),
        255,
    ))

mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([PAD, PAD, S - PAD, S - PAD], radius=R, fill=255)
img.paste(grad, (0, 0), mask)

# 顶部高光
hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
hd = ImageDraw.Draw(hl)
hd.rounded_rectangle([PAD, PAD, S - PAD, S // 2], radius=R, fill=(255, 255, 255, 34))
img.alpha_composite(Image.composite(hl, Image.new("RGBA", (S, S), (0, 0, 0, 0)), mask))

# 放大镜
d = ImageDraw.Draw(img)
cx, cy, rad, lw = 430, 400, 210, 62
d.ellipse([cx - rad, cy - rad, cx + rad, cy + rad], outline=(255, 255, 255, 255), width=lw)
x1, y1 = cx + int(rad * 0.72), cy + int(rad * 0.72)
d.line([(x1, y1), (x1 + 210, y1 + 210)], fill=(255, 255, 255, 255), width=lw)

out = img.resize((256, 256), Image.LANCZOS)
out.save(
    r"F:\workbuddy AI\workbuddshare\spaces\2026_12_01_10-55-10\SkillFinder\Assets\app.ico",
    sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)],
)
print("icon ok")
