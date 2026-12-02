# Logo de CastilFootball: genera los SVG y PNG de la marca a partir de formas geométricas.
# Redibujado en vectorial a partir de la propuesta generada con Gemini (referencia-gemini.png).
# Uso, desde docs/marca: python3 logo.py   (necesita fonttools y cairosvg; escribe en ./salida)
import math, os
ROJO, BLANCO, NEGRO = '#FF4B44', '#FFFFFF', '#0A0A0A'
CX, CY = 292, 300

def arco(r, a0=40, a1=320):
    x0, y0 = CX + r*math.cos(math.radians(a0)), CY + r*math.sin(math.radians(a0))
    x1, y1 = CX + r*math.cos(math.radians(a1)), CY + r*math.sin(math.radians(a1))
    return f'M{x0:.1f} {y0:.1f} A{r} {r} 0 1 1 {x1:.1f} {y1:.1f}'

def pent(cx, cy, r, rot=-90):
    pts = [(cx + r*math.cos(math.radians(rot + 72*i)), cy + r*math.sin(math.radians(rot + 72*i))) for i in range(5)]
    return 'M' + ' L'.join(f'{x:.1f} {y:.1f}' for x, y in pts) + ' Z'

def simbolo(fondo_c=NEGRO, color=ROJO, claro=BLANCO, id_='b'):
    rb = 116  # radio del balón
    parches = ''.join(f'<path d="{pent(CX + 106*math.cos(math.radians(-90+72*i)), CY + 106*math.sin(math.radians(-90+72*i)), 36, -90+72*i+180)}" fill="{color}"/>' for i in range(5))
    return f'''<g transform="translate(256 256) scale(0.84) skewX(-8) translate(-282 -250)">
    <!-- torre: almenas, muro superior y pilar -->
    <path d="M96 0h54v40h36v-40h54v40h36v-40h54v40h64v60H176v397H96Z" fill="{color}"/>
    <!-- la C: anillo claro y anillo de color, abiertos a la derecha -->
    <path d="{arco(188)}" fill="none" stroke="{claro}" stroke-width="14"/>
    <path d="{arco(158)}" fill="none" stroke="{color}" stroke-width="30"/>
    <!-- balón -->
    <clipPath id="{id_}"><circle cx="{CX}" cy="{CY}" r="{rb}"/></clipPath>
    <circle cx="{CX}" cy="{CY}" r="{rb+9}" fill="{fondo_c}"/>
    <circle cx="{CX}" cy="{CY}" r="{rb}" fill="{claro}"/>
    <g clip-path="url(#{id_})">{parches}</g>
    <path d="{pent(CX, CY, 44)}" fill="{color}"/>
  </g>'''

def svg(cuerpo, fondo=None, vb='0 0 512 512', w=512, h=512, rx=0):
    bg = f'<rect width="{w}" height="{h}" rx="{rx}" fill="{fondo}"/>' if fondo else ''
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{vb}" width="{w}" height="{h}">{bg}{cuerpo}</svg>\n'


open('simbolo.svg','w').write(svg(simbolo()))
open('icono.svg','w').write(svg(simbolo(), fondo=NEGRO, rx=96))
# favicon: sin fondo y con el símbolo ocupando todo el cuadrado (a 16-32 px cada píxel cuenta)
open('favicon.svg','w').write(svg(simbolo(id_='bf').replace('scale(0.84)', 'scale(0.98)', 1)))
import re
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen

FUENTE = TTFont('/usr/share/fonts/truetype/liberation/LiberationSans-BoldItalic.ttf')
GS = FUENTE.getGlyphSet(); CMAP = FUENTE.getBestCmap(); UPM = FUENTE['head'].unitsPerEm
KERN_ESPACIADO = 20  # unidades de fuente entre letras

def texto_a_path(texto, x, y_base, alto_mayus):
    escala = alto_mayus / FUENTE['OS/2'].sCapHeight
    d = []; cursor = 0
    for ch in texto:
        g = CMAP[ord(ch)]
        pen = SVGPathPen(GS)
        GS[g].draw(TransformPen(pen, (escala, 0, 0, -escala, x + cursor*escala, y_base)))
        d.append(pen.getCommands())
        cursor += GS[g].width + KERN_ESPACIADO
    return ' '.join(d), cursor*escala

def horizontal(color_castil=BLANCO, fondo=None, w_extra=0):
    alto = 512
    sim = simbolo(id_='bh')
    tam = 150  # alto de mayúsculas
    x0 = 480
    d1, a1 = texto_a_path('CASTIL', x0, 256 + tam/2, tam)
    d2, a2 = texto_a_path('FOOTBALL', x0 + a1, 256 + tam/2, tam)
    ancho = int(x0 + a1 + a2 + 30)
    bg = f'<rect width="{ancho}" height="{alto}" fill="{fondo}"/>' if fondo else ''
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {ancho} {alto}" width="{ancho}" height="{alto}">{bg}{sim}<path d="{d1}" fill="{color_castil}"/><path d="{d2}" fill="{ROJO}"/></svg>\n', ancho

h, ancho = horizontal()
open('logo-horizontal.svg','w').write(h)
h, _ = horizontal(color_castil=NEGRO)
open('logo-horizontal-claro.svg','w').write(h)

# imagen para redes (1200x630): símbolo + nombre + lema
def og():
    W, H = 1200, 630
    sim = simbolo(id_='bo').replace('translate(256 256)', 'translate(290 305) scale(0.92)', 1)
    x0 = 540
    d1, a1 = texto_a_path('CASTIL', x0, 262, 72)
    d2, a2 = texto_a_path('FOOTBALL', x0 - 12, 356, 72)
    d3, a3 = texto_a_path('PORRAS DE LALIGA', x0 - 20, 426, 28)
    print('og ancho texto', max(a1, a2) + x0)
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}">
  <rect width="{W}" height="{H}" fill="{NEGRO}"/>
  <rect y="{H-14}" width="{W}" height="14" fill="{ROJO}"/>
  {sim}
  <path d="{d1}" fill="{BLANCO}"/><path d="{d2}" fill="{ROJO}"/>
  <path d="{d3}" fill="#BBBBBB"/>
</svg>
'''
open('og.svg','w').write(og())
print('ancho horizontal', ancho)

import cairosvg
from PIL import Image
os.makedirs('salida', exist_ok=True)
for nombre in ('simbolo', 'icono', 'favicon', 'logo-horizontal', 'logo-horizontal-claro', 'og'):
    os.replace(f'{nombre}.svg', f'salida/{nombre}.svg')
cairosvg.svg2png(url='salida/og.svg', write_to='salida/og.png', output_width=1200)
for n in (180, 192, 512):
    cairosvg.svg2png(url='salida/icono.svg', write_to=f'salida/icono-{n}.png', output_width=n)
# favicon en PNG con transparencia (y el mismo dibujo en favicon.ico, que piden los navegadores por defecto)
for n in (16, 32, 48, 192):
    cairosvg.svg2png(url='salida/favicon.svg', write_to=f'salida/favicon-{n}.png', output_width=n)
Image.open('salida/favicon-48.png').save('salida/favicon.ico', sizes=[(16, 16), (32, 32), (48, 48)])
