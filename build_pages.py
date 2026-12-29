"""Export the offline fitting room as a lazy-loaded GitHub Pages site."""
from pathlib import Path
import argparse
import base64
import hashlib
import re

def public_image(data):
    """Exclude embedded text, EXIF and timestamps from published PNGs."""
    if not data.startswith(b"\x89PNG\r\n\x1a\n"):
        return data
    chunks = [data[:8]]
    pos = 8
    while pos < len(data):
        end = pos + 12 + int.from_bytes(data[pos:pos + 4], "big")
        kind = data[pos + 4:pos + 8]
        if end > len(data):
            raise ValueError("Truncated PNG")
        if kind not in (b"tEXt", b"iTXt", b"zTXt", b"eXIf", b"tIME"):
            chunks.append(data[pos:end])
        pos = end
    return b"".join(chunks)


def export(source, dest):
    html = source.read_text(encoding="utf-8-sig")
    assets = dest / "media"
    assets.mkdir(parents=True, exist_ok=True)
    used = set()

    def asset(match):
        data = public_image(base64.b64decode(match[2], validate=True))
        digest = hashlib.sha256(data).hexdigest()
        path = assets / digest[:2] / (digest[2:26] + "." + match[1])
        path.parent.mkdir(exist_ok=True)
        if not path.exists():
            path.write_bytes(data)
        elif path.read_bytes() != data:
            raise ValueError(f"Asset mismatch: {path}")
        used.add(path)
        return path.relative_to(dest).as_posix()

    html, count = re.subn(r"data:image/(png|webp);base64,([A-Za-z0-9+/=]+)", asset, html)
    if not count or "data:image/" in html:
        raise ValueError("Unexpected embedded image format")
    if re.search(r"(?:file:///|[A-Z]:[\\/]|localhost:|127\.0\.0\.1)", html):
        raise ValueError("Local reference in page")
    html = html.replace("<title>星羽衣橱 · 三体型</title>",
        "<title>米莉拉 · 星羽衣橱 | 在线试衣间</title>")
    html = html.replace("</footer>", '<a href="https://github.com/2433997162/Milira-Starfeather-Wardrobe/releases/download/v1.7.5/Milira-Starfeather-Wardrobe-v1.7.5-RimWorld1.7.zip">下载模组 ZIP ↓</a></footer>')
    html = html.replace("if(cache.size>94)", "promise.catch(()=>{if(cache.get(k)===promise)cache.delete(k)});if(cache.size>94)")
    html = re.sub(r"(?m)^[ \t]+$", "", html)
    (dest / ".nojekyll").touch()
    (dest / "index.html").write_bytes(html.replace("\r\n","\n").encode())
    print(count, "references,", len(used), "unique images")
    stale = set(assets.glob("*/*")) - used
    if stale:
        print(len(stale), "obsolete assets. Review before committing.")

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("offline_html", type=Path)
    export(parser.parse_args().offline_html, Path(__file__).resolve().parent / "docs")
