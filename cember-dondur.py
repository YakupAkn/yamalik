#!/usr/bin/env python3
"""Ekrana bir çember çiz, fare imleci o çemberin etrafında dönsün.

Kullanım:
    python cember-dondur.py

1. Açılan yarı saydam pencerede fareyle merkezden dışa doğru sürükle: çember çiz.
2. Alt panelden hızı (0.1x - 100x, tur/saniye) seç.
3. "Başlat" ile imleç çemberin etrafında dönmeye başlar.
4. Durdurmak için "Durdur" ya da Esc. Esc (durmuyorken) uygulamayı kapatır.
"""

import math
import threading
import time

import tkinter as tk
from tkinter import ttk

from pynput import keyboard
from pynput.mouse import Controller as FareKontrolu

try:  # Windows'ta Tk koordinatlarını fiziksel piksele hizala
    import ctypes
    ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception:
    pass

HIZ_MIN, HIZ_MAX = 0.1, 100.0
HEDEF_FPS = 300
CERCEVE_RENK = "#00ff99"


def slider_to_hiz(deger):
    """0..1000 kaydırıcı değerini 0.1..100 tur/saniyeye logaritmik eşle."""
    return 10 ** (-1 + 3 * (float(deger) / 1000.0))


def hiz_to_slider(hiz):
    hiz = max(HIZ_MIN, min(HIZ_MAX, hiz))
    return int(round((math.log10(hiz) + 1) / 3.0 * 1000))


class CemberDondur:
    def __init__(self, root):
        self.root = root
        self.mod = "ciz"          # ciz | hazir | calisiyor
        self.ciziliyor = False
        self.cx = self.cy = 0
        self.r = 0
        self.hiz = 1.0
        self.ters = tk.BooleanVar(value=False)
        self.durdur_event = threading.Event()
        self.thread = None

        self._pencere_kur()
        self._araclar_kur()
        self._ipucu(True)

        self._tus_dinleyici = keyboard.Listener(on_press=self._tus_basildi)
        self._tus_dinleyici.daemon = True
        self._tus_dinleyici.start()

    # ------------------------------------------------------------ pencere
    def _pencere_kur(self):
        self.root.title("Çember Etrafında Döndür")
        self.root.overrideredirect(True)
        gen = self.root.winfo_screenwidth()
        yuk = self.root.winfo_screenheight()
        self.root.geometry(f"{gen}x{yuk}+0+0")
        self.root.attributes("-topmost", True)
        self.root.attributes("-alpha", 0.45)
        self.root.configure(bg="#0b0b0b")

        self.canvas = tk.Canvas(self.root, bg="#0b0b0b",
                                highlightthickness=0, cursor="crosshair")
        self.canvas.pack(fill="both", expand=True)
        self.canvas.bind("<ButtonPress-1>", self._bas)
        self.canvas.bind("<B1-Motion>", self._surukle)
        self.canvas.bind("<ButtonRelease-1>", self._birak)
        self.root.bind("<Escape>", lambda _e: self._esc())

    # ------------------------------------------------------------- araçlar
    def _araclar_kur(self):
        # Çok küçük, ayrı, her zaman üstte kalan kontrol penceresi.
        self.panel = tk.Toplevel(self.root)
        self.panel.overrideredirect(True)
        self.panel.attributes("-topmost", True)
        self.panel.configure(bg="#141414",
                             highlightbackground="#2a2a2a", highlightthickness=1)

        self.hiz_var = tk.StringVar(value="1")

        ust = tk.Frame(self.panel, bg="#141414")
        ust.pack(fill="x", padx=8, pady=(6, 2))
        tk.Label(ust, text="Hız", bg="#141414", fg="#cfcfcf",
                 font=("Segoe UI", 9)).pack(side="left")
        self.slider = tk.Scale(
            ust, from_=0, to=1000, orient="horizontal", showvalue=0,
            length=110, bg="#141414", fg="#e8e8e8", troughcolor="#2c2c2c",
            highlightthickness=0, command=self._slider_degisti)
        self.slider.set(hiz_to_slider(1.0))
        self.slider.pack(side="left", padx=4)
        giris = tk.Entry(ust, textvariable=self.hiz_var, width=4,
                         justify="center", bg="#222", fg="#e8e8e8",
                         insertbackground="#e8e8e8", relief="flat",
                         font=("Segoe UI", 9, "bold"))
        giris.pack(side="left")
        giris.bind("<Return>", self._giris_degisti)
        giris.bind("<FocusOut>", self._giris_degisti)
        tk.Label(ust, text="tur/sn", bg="#141414", fg="#9a9a9a",
                 font=("Segoe UI", 8)).pack(side="left", padx=(3, 0))
        tk.Checkbutton(
            ust, text="Ters", variable=self.ters,
            bg="#141414", fg="#cfcfcf", selectcolor="#222",
            activebackground="#141414", activeforeground="#e8e8e8",
            highlightthickness=0, font=("Segoe UI", 8)
        ).pack(side="left", padx=(8, 0))

        alt = tk.Frame(self.panel, bg="#141414")
        alt.pack(fill="x", padx=8, pady=(0, 6))
        self.bas_btn = tk.Button(
            alt, text="Başlat (F)", command=self._baslat_durdur,
            bg="#0a7d4f", fg="white", activebackground="#0b9a60",
            activeforeground="white", relief="flat", padx=10, pady=3,
            font=("Segoe UI", 9, "bold"))
        self.bas_btn.pack(side="left")
        tk.Button(
            alt, text="Yeniden Çiz", command=self._yeniden_ciz,
            bg="#333", fg="#e8e8e8", activebackground="#444",
            activeforeground="white", relief="flat", padx=8, pady=3,
            font=("Segoe UI", 9)
        ).pack(side="left", padx=4)
        tk.Button(
            alt, text="✕", command=self._cik,
            bg="#7d1f1f", fg="white", activebackground="#9a2525",
            activeforeground="white", relief="flat", padx=8, pady=3,
            font=("Segoe UI", 9, "bold")
        ).pack(side="right")

        self.panel.withdraw()

    def _panel_konumla(self):
        self.panel.update_idletasks()
        gen = self.panel.winfo_reqwidth()
        yuk = self.panel.winfo_reqheight()
        g = self.root.winfo_screenwidth()
        y = self.root.winfo_screenheight()
        self.panel.geometry(f"+{g - gen - 16}+{y - yuk - 16}")

    def _panel_goster(self):
        self._panel_konumla()
        self.panel.deiconify()
        self.panel.attributes("-topmost", True)

    def _panel_gizle(self):
        self.panel.withdraw()

    # ------------------------------------------------------------- ipucu
    def _ipucu(self, goster):
        self.canvas.delete("ipucu")
        if goster:
            self.canvas.create_text(
                self.root.winfo_screenwidth() / 2,
                self.root.winfo_screenheight() / 2,
                text="Merkezden dışa doğru sürükle: çember çiz\n"
                     "F: başlat / durdur    Esc: çıkış",
                fill="#9fffd6", font=("Segoe UI", 20, "bold"),
                justify="center", tags="ipucu")

    # ------------------------------------------------------------- çizim
    def _bas(self, olay):
        if self.mod != "ciz":
            return
        self.cx, self.cy = olay.x, olay.y
        self.r = 0
        self.ciziliyor = True
        self.canvas.delete("ipucu")
        self._ciz()

    def _surukle(self, olay):
        if self.mod != "ciz" or not self.ciziliyor:
            return
        self.r = math.hypot(olay.x - self.cx, olay.y - self.cy)
        self._ciz()

    def _birak(self, _olay):
        if self.mod != "ciz":
            return
        self.ciziliyor = False
        if self.r < 10:
            self.r = 0
            self.canvas.delete("cizim")
            self._ipucu(True)
            return
        self._ciz()
        self.mod = "hazir"
        self._panel_goster()

    def _ciz(self):
        self.canvas.delete("cizim")
        if self.r <= 0:
            return
        self.canvas.create_oval(
            self.cx - self.r, self.cy - self.r, self.cx + self.r, self.cy + self.r,
            outline=CERCEVE_RENK, width=2, tags="cizim")
        self.canvas.create_line(self.cx - 8, self.cy, self.cx + 8, self.cy,
                                fill=CERCEVE_RENK, tags="cizim")
        self.canvas.create_line(self.cx, self.cy - 8, self.cx, self.cy + 8,
                                fill=CERCEVE_RENK, tags="cizim")
        self.canvas.create_text(self.cx, self.cy - self.r - 16,
                                text=f"r = {int(self.r)} px",
                                fill="#bfffe0", font=("Segoe UI", 11),
                                tags="cizim")

    # ------------------------------------------------------------- hız
    def _slider_degisti(self, deger):
        h = slider_to_hiz(deger)
        self.hiz = h
        self.hiz_var.set(f"{h:.2f}".rstrip("0").rstrip("."))

    def _giris_degisti(self, _olay=None):
        metin = self.hiz_var.get().strip().lower().rstrip("x").replace(",", ".")
        try:
            h = float(metin)
        except ValueError:
            h = self.hiz
        h = max(HIZ_MIN, min(HIZ_MAX, h))
        self.hiz = h
        self.hiz_var.set(f"{h:g}")
        self.slider.set(hiz_to_slider(h))

    # ------------------------------------------------------------- çalışma
    def _baslat_durdur(self):
        if self.mod == "calisiyor":
            self._durdur()
        else:
            self._baslat()

    def _baslat(self):
        if self.mod != "hazir" or self.r <= 0:
            return
        self.mod = "calisiyor"
        self.root.attributes("-alpha", 0.18)  # dönerken masaüstünü daha çok göster
        self.bas_btn.config(text="Durdur (F)", bg="#8a3a00")
        self.durdur_event.clear()
        self.thread = threading.Thread(target=self._don, daemon=True)
        self.thread.start()

    def _don(self):
        fare = FareKontrolu()
        ekran_g = self.root.winfo_screenwidth()
        ekran_y = self.root.winfo_screenheight()
        aci = -math.pi / 2  # üstten başla
        onceki = time.perf_counter()
        adim = 1.0 / HEDEF_FPS
        while not self.durdur_event.is_set():
            simdi = time.perf_counter()
            dt = simdi - onceki
            onceki = simdi
            if dt > 0.1:
                dt = 0.02
            yon = -1.0 if self.ters.get() else 1.0
            aci += yon * 2.0 * math.pi * self.hiz * dt
            x = self.cx + self.r * math.cos(aci)
            y = self.cy + self.r * math.sin(aci)
            x = max(0, min(ekran_g - 1, int(round(x))))
            y = max(0, min(ekran_y - 1, int(round(y))))
            try:
                fare.position = (x, y)
            except Exception:
                break
            time.sleep(adim)

    def _durdur(self):
        self.durdur_event.set()
        if self.thread is not None:
            self.thread.join(timeout=1.0)
            self.thread = None
        self.mod = "hazir"
        self.root.attributes("-alpha", 0.45)
        self.bas_btn.config(text="Başlat (F)", bg="#0a7d4f")

    # ------------------------------------------------------------- çıkış
    def _yeniden_ciz(self):
        if self.mod == "calisiyor":
            self._durdur()
        self.mod = "ciz"
        self.r = 0
        self.ciziliyor = False
        self.canvas.delete("cizim")
        self._panel_gizle()
        self._ipucu(True)

    def _tus_basildi(self, key):
        if key == keyboard.Key.esc:
            try:
                self.root.after(0, self._esc)
            except Exception:
                pass
        else:
            karakter = getattr(key, "char", None)
            if karakter and karakter.lower() == "f":
                try:
                    self.root.after(0, self._f_toggle)
                except Exception:
                    pass
        return True

    def _f_toggle(self):
        if self.mod == "calisiyor":
            self._durdur()
        elif self.mod == "hazir":
            self._baslat()

    def _esc(self):
        if self.mod == "calisiyor":
            self._durdur()
        else:
            self._cik()

    def _cik(self):
        try:
            self.durdur_event.set()
            self._tus_dinleyici.stop()
        except Exception:
            pass
        try:
            self.root.destroy()
        except Exception:
            pass


def main():
    root = tk.Tk()
    CemberDondur(root)
    root.mainloop()


if __name__ == "__main__":
    main()
