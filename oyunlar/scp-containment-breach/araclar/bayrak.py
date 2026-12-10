from PIL import Image, ImageDraw

W, H = 60, 40
img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

# Türk bayrağı: kırmızı zemin
d.rectangle([0, 0, W - 1, H - 1], fill=(227, 10, 23, 255))

# Beyaz hilal: büyük daire - kaydırılmış daire
cx, cy = 23, 20
r = 12
d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(255, 255, 255, 255))
r2 = 9.6
d.ellipse([cx - r2 + 3, cy - r2, cx + r2 + 3, cy + r2], fill=(227, 10, 23, 255))

# Beş köşeli yıldız
import math
sx, sy = 44, 20
outer, inner = 5.5, 2.2
pts = []
for i in range(10):
    ang = -math.pi / 2 + i * math.pi / 5
    rr = outer if i % 2 == 0 else inner
    pts.append((sx + rr * math.cos(ang), sy + rr * math.sin(ang)))
d.polygon(pts, fill=(255, 255, 255, 255))

img.save(r'C:\Users\yakup\AppData\Local\Temp\opencode\tr.png')
print('tr.png', img.size)
