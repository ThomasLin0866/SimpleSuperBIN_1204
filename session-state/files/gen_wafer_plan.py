# -*- coding: utf-8 -*-
# 產生 200mm wafer + 277 chips 平面圖 SVG
import math

rows = [(-90,2),(-80,4),(-70,6),(-60,7),(-50,7),(-40,8),(-30,8),(-20,9),(-10,9),
		(0,9),(10,9),(20,9),(30,8),(40,8),(50,7),(60,7),(70,6),(80,4),(90,2)]

scale = 3.6          # px / mm
Cx = 410.0           # wafer center in px
Cy = 460.0
R_mm = 100.0

def px(x_mm, y_mm):
	return (Cx + x_mm * scale, Cy - y_mm * scale)

parts = []
def add(s):
	parts.append(s)

W = 1260
H = 940
add(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="Segoe UI, Microsoft JhengHei, sans-serif">')
add('<rect width="100%" height="100%" fill="#ffffff"/>')

# 標題
add('<text x="20" y="34" font-size="22" font-weight="bold" fill="#111">200 mm Wafer · Stamp 10×10 · 277 CHIP 平面圖</text>')
add('<text x="20" y="56" font-size="13" fill="#555">晶圓中心 (0,0)、半徑 100 mm；每格 = 一顆 CHIP (10×10 mm)。紅點 = 各列左上角、橙點 = 各列右上角（最外側 CHIP）。</text>')

# wafer 圓
cxpx, cypx = px(0, 0)
rpx = R_mm * scale
add(f'<circle cx="{cxpx:.1f}" cy="{cypx:.1f}" r="{rpx:.1f}" fill="#f6f8fa" stroke="#333" stroke-width="2"/>')

# 中心十字
add(f'<line x1="{cxpx-8}" y1="{cypx}" x2="{cxpx+8}" y2="{cypx}" stroke="#999" stroke-width="1"/>')
add(f'<line x1="{cxpx}" y1="{cypx-8}" x2="{cxpx}" y2="{cypx+8}" stroke="#999" stroke-width="1"/>')
add(f'<text x="{cxpx+6}" y="{cypx+14}" font-size="11" fill="#999">(0,0)</text>')

# CHIP 方格
for (y, m) in rows:
	for xi in range(-m, m+1):
		xc = xi * 10.0
		x0, y0 = px(xc - 5.0, y + 5.0)
		x1, y1 = px(xc + 5.0, y - 5.0)
		w = x1 - x0
		h = y1 - y0
		add(f'<rect x="{x0:.2f}" y="{y0:.2f}" width="{w:.2f}" height="{h:.2f}" fill="#dbeafe" stroke="#3b82f6" stroke-width="0.9"/>')

# 各列左上角（紅）與右上角（橙）
for (y, m) in rows:
	xc_l = -(10*m + 5.0)
	xc_r =  (10*m + 5.0)
	yc = y + 5.0
	lx, ly = px(xc_l, yc)
	rx, ry = px(xc_r, yc)
	add(f'<circle cx="{lx:.2f}" cy="{ly:.2f}" r="3.4" fill="#ef4444" stroke="#7f1d1d" stroke-width="0.8"/>')
	add(f'<circle cx="{rx:.2f}" cy="{ry:.2f}" r="3.4" fill="#f59e0b" stroke="#7c2d12" stroke-width="0.8"/>')

# 列 Y 標籤（左側）
for (y, m) in rows:
	lx = Cx - rpx - 16
	ly = Cy - y * scale
	add(f'<text x="{lx:.1f}" y="{ly+4:.1f}" font-size="11" fill="#333" text-anchor="end">Y={y}</text>')

# 圖例
lgx = 20
lgy = H - 96
add(f'<rect x="{lgx}" y="{lgy}" width="14" height="14" fill="#dbeafe" stroke="#3b82f6"/>')
add(f'<text x="{lgx+20}" y="{lgy+12}" font-size="12" fill="#333">一顆 CHIP (10×10 mm)</text>')
add(f'<circle cx="{lgx+7}" cy="{lgy+40}" r="4" fill="#ef4444"/>')
add(f'<text x="{lgx+20}" y="{lgy+44}" font-size="12" fill="#333">各列左上角（最左顆 CHIP 的左上角）</text>')
add(f'<circle cx="{lgx+7}" cy="{lgy+64}" r="4" fill="#f59e0b"/>')
add(f'<text x="{lgx+20}" y="{lgy+68}" font-size="12" fill="#333">各列右上角（最右顆 CHIP 的右上角）</text>')

# ── 右側細節圖：間隙定義（以最緊的 Y=60 為例）──
dpx0 = 850.0
dpy0 = 140.0
add(f'<rect x="{dpx0}" y="{dpy0}" width="380" height="300" fill="#ffffff" stroke="#ccc" stroke-width="1" rx="6"/>')
add(f'<text x="{dpx0+16}" y="{dpy0+30}" font-size="15" font-weight="bold" fill="#111">間隙定義（例：Y=60 右上角）</text>')

# 小示意：quarter circle（wafer edge）+ 角點
occ_x = dpx0 + 200.0
occ_y = dpy0 + 210.0
rad = 150.0
# 四分圓弧（右下）
add(f'<path d="M {occ_x} {occ_y} L {occ_x+rad} {occ_y} A {rad} {rad} 0 0 1 {occ_x} {occ_y-rad} Z" fill="#f6f8fa" stroke="#333" stroke-width="1.5"/>')
# 角點 P（放在弧內，靠近弧）
pdx = occ_x + 90.0
pdy = occ_y - 90.0
# 水平間隙線（P 到圓，同一 Y）
# 圓上與 P 同 Y 的點：x = occ_x + sqrt(rad^2 - (pdy-occ_y)^2)
hdx = occ_x + math.sqrt(rad*rad - (pdy - occ_y)**2)
add(f'<line x1="{pdx}" y1="{pdy}" x2="{hdx}" y2="{pdy}" stroke="#2563eb" stroke-width="2" stroke-dasharray="5,3"/>')
# 垂直間隙線（P 到圓，同一 X）
vdy = occ_y - math.sqrt(rad*rad - (pdx - occ_x)**2)
add(f'<line x1="{pdx}" y1="{pdy}" x2="{pdx}" y2="{vdy}" stroke="#dc2626" stroke-width="2" stroke-dasharray="5,3"/>')
# 角點 dot + CHIP 角示意
add(f'<rect x="{pdx-14}" y="{pdy-14}" width="14" height="14" fill="#dbeafe" stroke="#3b82f6"/>')
add(f'<circle cx="{pdx}" cy="{pdy}" r="4" fill="#f59e0b"/>')
add(f'<text x="{pdx+6}" y="{pdy-8}" font-size="11" fill="#111">角點 P</text>')
add(f'<text x="{(pdx+hdx)/2}" y="{pdy-6}" font-size="11" fill="#2563eb" text-anchor="middle">ΔX=0.993</text>')
add(f'<text x="{pdx-8}" y="{(pdy+vdy)/2}" font-size="11" fill="#dc2626" text-anchor="end">ΔY=1.144</text>')
add(f'<text x="{occ_x}" y="{occ_y+20}" font-size="11" fill="#333" text-anchor="middle">wafer edge（圓）</text>')

add(f'<text x="{dpx0+16}" y="{dpy0+300-16}" font-size="12" fill="#444">ΔX：同一 Y，角點到圓周的水平間隙。</text>')
# 補一行解釋在下方
add(f'<text x="{dpx0+16}" y="{dpy0+300-2}" font-size="12" fill="#444">ΔY：同一 X，角點到圓周的垂直間隙。</text>')

add('</svg>')

svg = "\n".join(parts)
out = r"C:\cs_projects\SimpleSuperBIN_20261204\session-state\files\wafer_277_plan.svg"
with open(out, "w", encoding="utf-8") as f:
	f.write(svg)
print("written", out)
print("chips", sum(2*m+1 for _, m in rows))
