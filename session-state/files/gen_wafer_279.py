# -*- coding: utf-8 -*-
# 產生 200mm wafer + 279 chips 平面圖 SVG（網格 Y 平移 3.8mm）
import math

R = 100.0
p = 10.0
h = 5.0
ox = 0.0
oy = 3.8

# 收集合法晶片
rows = {}   # cy -> sorted list of cx
for j in range(-12, 13):
	cy = oy + p * j
	xs = []
	for i in range(-12, 13):
		cx = ox + p * i
		corners = ((cx - h, cy - h), (cx + h, cy - h), (cx - h, cy + h), (cx + h, cy + h))
		if all(a*a + b*b <= R*R for a, b in corners):
			xs.append(cx)
	if xs:
		rows[cy] = sorted(xs)

scale = 3.6
Cx = 410.0
Cy = 460.0

def px(x_mm, y_mm):
	return (Cx + x_mm * scale, Cy - y_mm * scale)

parts = []
def add(s):
	parts.append(s)

W = 1260
H = 940
add(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="Segoe UI, Microsoft JhengHei, sans-serif">')
add('<rect width="100%" height="100%" fill="#ffffff"/>')

add('<text x="20" y="34" font-size="22" font-weight="bold" fill="#111">200 mm Wafer · Stamp 10×10 · 279 CHIP 平面圖（網格 Y+3.8 mm）</text>')
add('<text x="20" y="56" font-size="13" fill="#555">晶圓中心 (0,0)、半徑 100 mm；每格 = 一顆 CHIP。此排法把整張網格向上平移 3.8 mm，上下不對稱（下 7 顆、上 3 顆），比中心對稱的 277 多 2 顆。</text>')

cxpx, cypx = px(0, 0)
rpx = R * scale
add(f'<circle cx="{cxpx:.1f}" cy="{cypx:.1f}" r="{rpx:.1f}" fill="#f6f8fa" stroke="#333" stroke-width="2"/>')

add(f'<line x1="{cxpx-8}" y1="{cypx}" x2="{cxpx+8}" y2="{cypx}" stroke="#999" stroke-width="1"/>')
add(f'<line x1="{cxpx}" y1="{cypx-8}" x2="{cxpx}" y2="{cypx+8}" stroke="#999" stroke-width="1"/>')
add(f'<text x="{cxpx+6}" y="{cypx+14}" font-size="11" fill="#999">(0,0)</text>')

# 中心水平虛線（顯示平移後的中心列位於 Y=3.8）
for (cy, xs) in rows.items():
	for xc in xs:
		x0, y0 = px(xc - h, cy + h)
		x1, y1 = px(xc + h, cy - h)
		w = x1 - x0
		hh = y1 - y0
		add(f'<rect x="{x0:.2f}" y="{y0:.2f}" width="{w:.2f}" height="{hh:.2f}" fill="#dbeafe" stroke="#3b82f6" stroke-width="0.9"/>')

# 各列左上角（紅）與右上角（橙）
for (cy, xs) in rows.items():
	xc_l = xs[0] - h
	xc_r = xs[-1] + h
	yc = cy + h
	lx, ly = px(xc_l, yc)
	rx, ry = px(xc_r, yc)
	add(f'<circle cx="{lx:.2f}" cy="{ly:.2f}" r="3.2" fill="#ef4444" stroke="#7f1d1d" stroke-width="0.8"/>')
	add(f'<circle cx="{rx:.2f}" cy="{ry:.2f}" r="3.2" fill="#f59e0b" stroke="#7c2d12" stroke-width="0.8"/>')

# 列 Y 標籤
for (cy, xs) in rows.items():
	lx = Cx - rpx - 16
	ly = Cy - cy * scale
	add(f'<text x="{lx:.1f}" y="{ly+4:.1f}" font-size="11" fill="#333" text-anchor="end">Y={cy:.1f}</text>')

# 圖例
lgx = 20
lgy = H - 96
add(f'<rect x="{lgx}" y="{lgy}" width="14" height="14" fill="#dbeafe" stroke="#3b82f6"/>')
add(f'<text x="{lgx+20}" y="{lgy+12}" font-size="12" fill="#333">一顆 CHIP (10×10 mm)</text>')
add(f'<circle cx="{lgx+7}" cy="{lgy+40}" r="4" fill="#ef4444"/>')
add(f'<text x="{lgx+20}" y="{lgy+44}" font-size="12" fill="#333">各列左上角</text>')
add(f'<circle cx="{lgx+7}" cy="{lgy+64}" r="4" fill="#f59e0b"/>')
add(f'<text x="{lgx+20}" y="{lgy+68}" font-size="12" fill="#333">各列右上角</text>')

# 右下細節圖：最緊的 Y=93.80 右上角
dpx0 = 850.0
dpy0 = 140.0
add(f'<rect x="{dpx0}" y="{dpy0}" width="380" height="300" fill="#ffffff" stroke="#ccc" stroke-width="1" rx="6"/>')
add(f'<text x="{dpx0+16}" y="{dpy0+30}" font-size="15" font-weight="bold" fill="#111">間隙定義（例：Y=93.8 右上角）</text>')

occ_x = dpx0 + 200.0
occ_y = dpy0 + 210.0
rad = 150.0
add(f'<path d="M {occ_x} {occ_y} L {occ_x+rad} {occ_y} A {rad} {rad} 0 0 1 {occ_x} {occ_y-rad} Z" fill="#f6f8fa" stroke="#333" stroke-width="1.5"/>')
pdx = occ_x + 90.0
pdy = occ_y - 90.0
hdx = occ_x + math.sqrt(rad*rad - (pdy - occ_y)**2)
vdy = occ_y - math.sqrt(rad*rad - (pdx - occ_x)**2)
add(f'<line x1="{pdx}" y1="{pdy}" x2="{hdx}" y2="{pdy}" stroke="#2563eb" stroke-width="2" stroke-dasharray="5,3"/>')
add(f'<line x1="{pdx}" y1="{pdy}" x2="{pdx}" y2="{vdy}" stroke="#dc2626" stroke-width="2" stroke-dasharray="5,3"/>')
add(f'<rect x="{pdx-14}" y="{pdy-14}" width="14" height="14" fill="#dbeafe" stroke="#3b82f6"/>')
add(f'<circle cx="{pdx}" cy="{pdy}" r="4" fill="#f59e0b"/>')
add(f'<text x="{pdx+6}" y="{pdy-8}" font-size="11" fill="#111">角點 P</text>')
add(f'<text x="{(pdx+hdx)/2}" y="{pdy-6}" font-size="11" fill="#2563eb" text-anchor="middle">ΔX=0.445</text>')
add(f'<text x="{pdx-8}" y="{(pdy+vdy)/2}" font-size="11" fill="#dc2626" text-anchor="end">ΔY=0.069</text>')
add(f'<text x="{occ_x}" y="{occ_y+20}" font-size="11" fill="#333" text-anchor="middle">wafer edge（圓）</text>')
add(f'<text x="{dpx0+16}" y="{dpy0+288}" font-size="12" fill="#444">ΔX：同一 Y 到圓周的水平間隙；ΔY：同一 X 的垂直間隙。</text>')
add(f'<text x="{dpx0+16}" y="{dpy0+300-2}" font-size="12" fill="#444">此角最貼邊：ΔY 僅 0.069 mm。</text>')

add('</svg>')

svg = "\n".join(parts)
out = r"C:\cs_projects\SimpleSuperBIN_20261204\session-state\files\wafer_279_plan.svg"
with open(out, "w", encoding="utf-8") as f:
	f.write(svg)
print("written", out)
print("chips", sum(len(v) for v in rows.values()))
print("rows", [(round(k,1), len(v)) for k, v in sorted(rows.items())])
