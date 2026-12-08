#!/usr/bin/env python3
"""Yamalık güvenli yerel önizleme sunucusu.

`python -m http.server` varsayılan olarak gizli dosyaları (.git, .env) ve
klasör listelerini sunar. Bu betik yalnızca siteyi önizlemek için kullanılır:

  * Nokta ile başlayan yol bileşenleri (.git/..., .env) 404 döner.
  * Klasör listesi kapalıdır: index.html yoksa 404.html sunulur.
  * Bilinmeyen yollar 404.html dosyası ile 404 durumu döner.
  * GitHub Pages ile aynı MIME türleri kullanılır.

Kullanım:
  python sunucu.py            # http://127.0.0.1:8000
  python sunucu.py 8765       # başka port
"""

import os
import sys
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import unquote, urlsplit

ROOT = os.path.dirname(os.path.abspath(__file__))

EXTRA_TYPES = {
    ".webmanifest": "application/manifest+json",
    ".json": "application/json; charset=utf-8",
    ".xml": "application/xml; charset=utf-8",
    ".svg": "image/svg+xml",
    ".woff2": "font/woff2",
    ".md": "text/markdown; charset=utf-8",
}


class GuvenliHandler(SimpleHTTPRequestHandler):
    server_version = "YamalikPreview/1.0"

    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def guess_type(self, path):
        ext = os.path.splitext(path)[1].lower()
        if ext in EXTRA_TYPES:
            return EXTRA_TYPES[ext]
        return super().guess_type(path)

    def _hedef(self):
        """İstenen yolu dosya sistemindeki güvenli bir yola çevir."""
        yol = unquote(urlsplit(self.path).path).replace("\\", "/")
        parcalar = [p for p in yol.split("/") if p not in ("", ".")]
        for parca in parcalar:
            # ".git", "..", ".env" ve benzeri gizli/kaçış bileşenlerini reddet.
            if parca.startswith(".") or ":" in parca:
                return None
        tam = os.path.abspath(os.path.join(ROOT, *parcalar)) if parcalar else ROOT
        try:
            if os.path.commonpath([ROOT, tam]) != ROOT:
                return None
        except ValueError:
            return None
        return tam

    def do_GET(self):
        hedef = self._hedef()
        if hedef is None:
            self._yok()
            return
        if os.path.isdir(hedef):
            index = os.path.join(hedef, "index.html")
            if os.path.isfile(index):
                self.path = "/" + os.path.relpath(index, ROOT).replace("\\", "/")
            else:
                self._yok()
                return
        elif not os.path.isfile(hedef):
            self._yok()
            return
        super().do_GET()

    def do_HEAD(self):
        if self._hedef() is None:
            self._yok()
            return
        super().do_HEAD()

    def end_headers(self):
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("X-Frame-Options", "DENY")
        self.send_header("Referrer-Policy", "strict-origin-when-cross-origin")
        super().end_headers()

    def _yok(self):
        """404.html varsa onu 404 durumu ile sun."""
        sayfa = os.path.join(ROOT, "404.html")
        if os.path.isfile(sayfa):
            with open(sayfa, "rb") as f:
                govde = f.read()
            self.send_response(404)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.send_header("Content-Length", str(len(govde)))
            self.send_header("X-Content-Type-Options", "nosniff")
            self.end_headers()
            if self.command != "HEAD":
                self.wfile.write(govde)
        else:
            self.send_error(404, "Bulunamadi")

    def log_message(self, fmt, *args):
        sys.stderr.write("%s - %s\n" % (self.address_string(), fmt % args))


def main():
    port = 8000
    if len(sys.argv) > 1:
        try:
            port = int(sys.argv[1])
        except ValueError:
            print("Geçersiz port:", sys.argv[1])
            return 1
    print(f"Yamalık önizleme: http://127.0.0.1:{port}/  (durdurmak için Ctrl+C)")
    with ThreadingHTTPServer(("127.0.0.1", port), GuvenliHandler) as sunucu:
        try:
            sunucu.serve_forever()
        except KeyboardInterrupt:
            print("\nSunucu durduruldu.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
