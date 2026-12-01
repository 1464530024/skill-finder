"""下载并规范化品牌 Logo（128x128 PNG），用于内嵌到程序中。"""
import io
import os
import subprocess
import urllib.request

from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "logos")
os.makedirs(OUT, exist_ok=True)

# key -> (host, 可选直接地址)
TARGETS = {
    "skillhub": "skillhub.cn",
    "modelscope": "modelscope.cn",
    "gitee": "gitee.com",
    "atomgit": "atomgit.com",
    "skillssh": "skills.sh",
    "clawhub": "clawhub.ai",
    "smithery": "smithery.ai",
    "claude": "claude.com",
    "github": "github.com",
    "workbuddy": "workbuddy.cn",
    "cursor": "cursor.com",
    "openai": "openai.com",
    "windsurf": "windsurf.com",
    "trae": "trae.ai",
    "qoder": "qoder.com",
    "lingma": "lingma.aliyun.com",
    "cline": "cline.bot",
}

UA = {"User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/122 Safari/537.36"}


def fetch(url, timeout=15):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return r.read()


def normalize(raw, path):
    im = Image.open(io.BytesIO(raw))
    if getattr(im, "n_frames", 1) > 1:
        im.seek(0)
    im = im.convert("RGBA")
    w, h = im.size
    side = max(w, h)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.paste(im, ((side - w) // 2, (side - h) // 2), im)
    canvas.resize((128, 128), Image.LANCZOS).save(path, "PNG", optimize=True)
    return os.path.getsize(path)


def svg_to_png(url, path):
    """用 Edge 无头模式栅格化 SVG。"""
    edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
    html = (
        "<html><body style='margin:0;background:transparent'>"
        f"<img src='{url}' style='width:128px;height:128px;object-fit:contain'>"
        "</body></html>"
    )
    tmp = os.path.join(OUT, "_tmp.html")
    with open(tmp, "w", encoding="utf-8") as f:
        f.write(html)

    shot = os.path.join(OUT, "_tmp.png")
    subprocess.run(
        [edge, "--headless=new", "--disable-gpu", "--hide-scrollbars",
         "--default-background-color=00000000", "--window-size=128,128",
         f"--screenshot={shot}", "file:///" + tmp.replace("\\", "/")],
        check=False, capture_output=True, timeout=60,
    )
    if os.path.exists(shot):
        Image.open(shot).convert("RGBA").save(path, "PNG", optimize=True)
        os.remove(shot)
    if os.path.exists(tmp):
        os.remove(tmp)
    return os.path.getsize(path) if os.path.exists(path) else 0


if __name__ == "__main__":
    for key, host in TARGETS.items():
        path = os.path.join(OUT, f"{key}.png")
        try:
            raw = fetch(f"https://favicon.im/{host}?larger=true")
            size = normalize(raw, path)
            print(f"{key:12s} ok   {size:6d} bytes")
        except Exception as e:
            print(f"{key:12s} FAIL {e}")

    # CodeBuddy 仅提供 SVG，需栅格化
    try:
        size = svg_to_png(
            "https://codebuddy-1328495429.cos.accelerate.myqcloud.com/web/ide/logo.svg",
            os.path.join(OUT, "codebuddy.png"),
        )
        print(f"{'codebuddy':12s} ok   {size:6d} bytes (svg)")
    except Exception as e:
        print(f"{'codebuddy':12s} FAIL {e}")
