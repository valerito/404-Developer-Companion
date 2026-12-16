from pathlib import Path
import hashlib

root = Path(__file__).resolve().parents[1]
exe = (root / "dist/Null404-Setup.exe").read_bytes()
html = (root / "web/index.html").read_text(encoding="utf-8")
for name in ("omggif.js","gif.js"):
    script = (root / "web" / name).read_text(encoding="utf-8")
    html = html.replace(f'<script src="{name}"></script>', f"<script>{script}</script>")
digest = hashlib.sha256(exe).hexdigest()
html = html.replace("%%SHA%%", digest)
usb = (root / "web/usb.html").read_text(encoding="utf-8-sig")
client = (root / "web/usb.js").read_text(encoding="utf-8-sig")
usb = usb.replace("/*USB_CLIENT*/", client).replace("%%SHA%%", digest).replace("%%BYTES%%", str(len(exe)))
(root / "dist/Instalar-404.html").write_text(usb, encoding="utf-8", newline="\n")
lines = [",".join(map(str, exe[n:n+32])) for n in range(0,len(exe),32)]
header = 'const uint8_t setupExe[] PROGMEM = {\n' + ',\n'.join(lines) + '\n};\n'
header += f'const char setupSha[] = "{digest}";\n'
header += 'const char panelHtml[] PROGMEM = R"null404(' + html + ')null404";\n'
(root / "firmware/Null404/assets.h").write_text(header, encoding="utf-8")
