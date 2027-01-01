"""Render Logo/GameARR.svg to every icon of the repository.

Usage: python scripts/render-logo.py <path to Edge, Chrome or Chromium>
Needs Pillow. The browser draws the SVG at 1024px, Pillow reduces it.
"""
import os
import re
import subprocess
import sys
import tempfile

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ICONS = "frontend/static/Images/Icons"
LIGHT, DARK, ACCENT, DEBUG = "#eeeeee", "#3a3f51", "#8b5cf6", "#e0533d"
CLEAR, WHITE = (0, 0, 0, 0), (255, 255, 255, 255)


def read(path):
    with open(os.path.join(ROOT, path), encoding="utf-8") as file:
        return file.read()


def write(path, text):
    with open(os.path.join(ROOT, path), "w", encoding="utf-8", newline="\n") as file:
        file.write(text)


def save(image, path, **options):
    image.save(os.path.join(ROOT, path), **options)


def render(browser, body):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
        page, shot = os.path.join(folder, "logo.html"), os.path.join(folder, "logo.png")
        with open(page, "w", encoding="utf-8") as file:
            file.write(
                "<style>*{margin:0}svg{display:block}</style>"
                '<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024"'
                f' viewBox="0 0 512 512">{body}</svg>'
            )
        subprocess.run(
            [browser, "--headless=new", "--disable-gpu", f"--user-data-dir={folder}/profile",
             "--default-background-color=00000000", "--window-size=1024,1100",
             f"--screenshot={shot}", "file:///" + page.replace("\\", "/").lstrip("/")],
            stderr=subprocess.DEVNULL, timeout=60, check=True)
        return Image.open(shot).convert("RGBA").crop((0, 0, 1024, 1024))


def main(browser):
    svg = read("Logo/GameARR.svg")
    body = re.search(r"</title>(.*)</svg>", svg, re.S)[1]
    cross = re.search(r'<path d="(M180[^"]*)"', body)[1]
    hole = f"M256 0a256 256 0 1 0 0 512 256 256 0 1 0 0-512z{cross}"

    # Without the arrows and with a larger heart, to stay readable at 16px
    def small(accent):
        return (f'<circle cx="256" cy="256" r="256" fill="{LIGHT}"/><path d="{cross}" fill="{DARK}"/>'
                f'<circle cx="256" cy="256" r="84" fill="{accent}"/>')

    large, tiny, debug = (render(browser, b) for b in (body, small(ACCENT), small(DEBUG)))
    outline = render(browser, f'<path fill-rule="evenodd" d="{hole}" fill="#fff"/>'
                              '<circle cx="256" cy="256" r="62" fill="#fff"/>')

    def at(size, is_debug=False):
        source = debug if is_debug else tiny if size <= 32 else large
        return source.resize((size, size), Image.LANCZOS)

    def padded(width, height, size, top, background=CLEAR):
        canvas = Image.new("RGBA", (width, height), background)
        canvas.alpha_composite(at(size), ((width - size) // 2, top))
        return canvas

    def save_ico(path, sizes, is_debug=False):
        save(at(sizes[0], is_debug), path, sizes=[(s, s) for s in sizes],
             append_images=[at(s, is_debug) for s in sizes[1:]])

    for size in (16, 32, 48, 64, 72, 128, 256, 400, 512, 800, 1024):
        save(at(size), f"Logo/{size}.png", optimize=True)

    save(padded_outline(outline), "Logo/96-Outline-White.png", optimize=True)

    for size in (192, 512):
        save(at(size), f"{ICONS}/android-chrome-{size}x{size}.png", optimize=True)

    for size in (16, 32):
        save(at(size), f"{ICONS}/favicon-{size}x{size}.png", optimize=True)
        save(at(size, True), f"{ICONS}/favicon-debug-{size}x{size}.png", optimize=True)

    save(padded(180, 180, 160, 10, WHITE), f"{ICONS}/apple-touch-icon.png", optimize=True)
    save(at(144), f"{ICONS}/mstile-144x144.png", optimize=True)
    save(padded(128, 128, 96, 16), f"{ICONS}/mstile-70x70.png", optimize=True)
    save(padded(270, 270, 126, 50), f"{ICONS}/mstile-150x150.png", optimize=True)
    save(padded(558, 270, 126, 50), f"{ICONS}/mstile-310x150.png", optimize=True)
    save(padded(558, 558, 258, 128), f"{ICONS}/mstile-310x310.png", optimize=True)

    save_ico(f"{ICONS}/favicon.ico", [48, 32, 16])
    save_ico(f"{ICONS}/favicon-debug.ico", [48, 32, 16], True)
    save_ico("src/NzbDrone.Host/GameARR.ico", [256, 64, 48, 32, 16])
    save(at(1024), "distribution/macOS/GameARR.app/Contents/Resources/gamearr.icns",
         append_images=[at(s) for s in (16, 32, 64, 128, 256, 512)])

    write("frontend/static/Images/logo.svg", svg)
    write(f"{ICONS}/safari-pinned-tab.svg",
          '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512">'
          f'<path fill-rule="evenodd" d="{hole}"/><circle cx="256" cy="256" r="62"/></svg>\n')


def padded_outline(outline):
    canvas = Image.new("RGBA", (96, 96), CLEAR)
    canvas.alpha_composite(outline.resize((88, 88), Image.LANCZOS), (4, 4))
    return canvas


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
