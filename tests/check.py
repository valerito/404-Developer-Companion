"""Check both ESP images, flash layout and the actual embedded Windows payload."""
from pathlib import Path
import struct
import hashlib
import re
import subprocess
import sys

repo = Path(__file__).resolve().parents[1]
dist = repo / 'dist'
image = (dist / 'Null404.bin').read_bytes()
setup = (dist / 'Null404-Setup.exe').read_bytes()
assert len(image) <= 4 * 1024**2
assert setup.startswith(b'MZ')
assert (dist/'Desinstalar-404.exe').read_bytes() in setup
assert b'Null404.exe' in setup
if (repo/'build/Null404.exe').exists():
    assert (repo/'build/Null404.exe').read_bytes() in setup
assert image[0x8000:0x8002] == b'\xaa\x50'

def verify(start, limit):
    assert image[start] == 0xe9 and image[start+12:start+14] == b'\r\x00'
    assert image[start+23] == 1
    pos = start+24
    checksum = 0xef
    for _ in range(image[start+1]):
        length = struct.unpack_from('<I',image,pos+4)[0]
        pos += 8
        assert pos+length < limit
        for b in image[pos:pos+length]:
            checksum ^= b
        pos += length
    end = (pos//16+1)*16
    assert image[end-1] == checksum
    assert image[end:end+32] == hashlib.sha256(image[start:end]).digest()
    assert end+32 <= limit
    print(hex(start), 'ESP32-C6 checksum and validation hash OK')
    return image[start:end+32]

verify(0,0x8000)
app = verify(0x10000,0x310000)
assert (dist / "Null404-app.bin").read_bytes() == app
assert setup in app
local = (dist / 'Instalar-404.html').read_text(encoding='utf-8')
assert (repo / 'web/usb.js').read_text(encoding='utf-8-sig') in local
assert "size:%d,sha:'%s'" % (len(setup), hashlib.sha256(setup).hexdigest()) in local
assert "connect-src 'none'" in local and '<script src' not in local
assert '%%' not in local and 'navigator.serial.requestPort' in local
assert b'SETUP1 ' in app and b'PART1 ' in app
url = 'https://nullusb.compsaonline-3283.chatgpt.site'
assert url in local and url.encode() in app
assert url in (repo / 'tarjeta.html').read_text(encoding='utf-8')
lcd = (repo / 'firmware/Null404/art.h').read_text(encoding='utf-8').split('case INSTALL:')[1].split('break;')[0]
rows = re.findall(r'label\(26,\d+,"([^"]+)",MINT\)', lcd)
assert ''.join(rows) == url and all(len(row) <= 21 and row.encode() in app for row in rows)
assert 'noindex' in local and 'github.com' not in local.lower()
for payload in (image, local.encode(), setup, (repo / 'tarjeta.html').read_bytes()):
    clean = payload.lower().replace(bytes([0]), b'')
    assert b'/404-developer-companion' not in clean and b'.github.io/' not in clean
    assert not re.search(rb'[a-z]:[\\/]users[\\/]', clean)
print("Installation URL, LCD layout and privacy checks OK")
print("Web Serial client, installer size and SHA-256 OK")
# Check the actual shipped payload, including the .NET UTF-16 string table.
for label in ("Probar animaciones", "Detener prueba", "Probar permiso con BOOT",
              "Cancelar prueba", "Probar subida en Null", "PRUEBA LOCAL"):
    assert label.encode("utf-16-le") not in setup, label
for label in (b"levelDemo", b"DEMO / SUBES DE NIVEL", b"Prueba sin guardar",
              b"Doble clic: demo nivel", b"En GUIA hay una demo"):
    assert label not in app, label
assert b"SUBES DE NIVEL!" in app and b"Revisa detalles en PC" in app
print("Release UI and live notifications OK")
assert hashlib.sha256(setup).hexdigest().encode() in app
assert b'%%SHA%%' not in app
assert b'function GifReader' in app
if sys.platform == 'win32':
    subprocess.run([dist/'Null404-Setup.exe','--test'],check=True,timeout=10)
print('Embedded Windows executable and panel digest OK')
