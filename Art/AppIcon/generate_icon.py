"""Generates the Bottle Battle app icon SVG. Usage: python generate_icon.py blue|cream"""
import os, sys
OUT="#0F2A44"
BODY="M72,58 L128,58 L128,94 C128,124 190,132 190,184 L190,300 C183,320 183,342 190,362 L190,440 C190,472 178,490 160,496 C140,502 120,489 100,496 C80,489 60,502 40,496 C22,490 10,472 10,440 L10,362 C17,342 17,320 10,300 L10,184 C10,132 72,124 72,94 Z"
def bottle(i, liquid, shade, cap, capd, label, wave1, wave2):
    c=f"b{i}"
    return f'''
  <clipPath id="{c}"><path d="{BODY}"/></clipPath>
  <g>
    <path d="{BODY}" fill="#EAF6FB"/>
    <g clip-path="url(#{c})">
      <rect x="0" y="128" width="200" height="380" fill="{liquid}"/>
      <path d="M0,128 Q50,118 100,128 T200,128 L200,140 L0,140Z" fill="{liquid}"/>
      <rect x="138" y="100" width="70" height="420" fill="{shade}" opacity="0.55"/>
      <rect x="0" y="238" width="200" height="104" fill="{label}"/>
      <path d="M0,320 C50,300 80,250 140,262 C170,268 185,250 200,244 L200,342 L0,342Z" fill="{wave1}"/>
      <path d="M90,342 C110,300 150,290 200,300 L200,342Z" fill="{wave2}"/>
      <rect x="0" y="236" width="200" height="7" fill="{OUT}"/>
      <rect x="0" y="337" width="200" height="7" fill="{OUT}"/>
      <rect x="28" y="150" width="20" height="78" rx="10" fill="#fff" opacity="0.55"/>
      <rect x="28" y="356" width="20" height="96" rx="10" fill="#fff" opacity="0.45"/>
      <rect x="80" y="62" width="12" height="40" rx="6" fill="#fff" opacity="0.8"/>
      <circle cx="120" cy="190" r="7" fill="#fff" opacity="0.45"/>
      <circle cx="96" cy="214" r="4.5" fill="#fff" opacity="0.45"/>
      <circle cx="148" cy="392" r="6" fill="#fff" opacity="0.35"/>
      <circle cx="112" cy="430" r="4.5" fill="#fff" opacity="0.35"/>
      <circle cx="80" cy="384" r="3.5" fill="#fff" opacity="0.35"/>
    </g>
    <path d="{BODY}" fill="none" stroke="{OUT}" stroke-width="9" stroke-linejoin="round"/>
    <rect x="62" y="44" width="76" height="16" rx="6" fill="#DCEBF2" stroke="{OUT}" stroke-width="8"/>
    <rect x="64" y="0" width="72" height="48" rx="11" fill="{cap}" stroke="{OUT}" stroke-width="9"/>
    <rect x="72" y="8" width="56" height="10" rx="5" fill="#fff" opacity="0.35"/>
    <path d="M82,24 V42 M100,24 V42 M118,24 V42" stroke="{capd}" stroke-width="6" stroke-linecap="round"/>
  </g>'''

def star(x,y,r,fill):
    k=r*0.28
    return f'<path d="M{x},{y-r} Q{x+k},{y-k} {x+r},{y} Q{x+k},{y+k} {x},{y+r} Q{x-k},{y+k} {x-r},{y} Q{x-k},{y-k} {x},{y-r}Z" fill="{fill}"/>'

def icon(variant="blue"):
    if variant=="blue":
        bg=f'''<linearGradient id="bg" x1="0" y1="0" x2="0.35" y2="1"><stop offset="0" stop-color="#3CC8F0"/><stop offset="0.55" stop-color="#1A7FB8"/><stop offset="1" stop-color="#123E64"/></linearGradient>
  <radialGradient id="glow" cx="512" cy="430" r="330" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#FFF8E8" stop-opacity="0.75"/><stop offset="0.5" stop-color="#FFF1CC" stop-opacity="0.25"/><stop offset="1" stop-color="#FFF1CC" stop-opacity="0"/></radialGradient>'''
        deco='<circle cx="80" cy="120" r="150" fill="#fff" opacity="0.08"/><circle cx="980" cy="960" r="190" fill="#fff" opacity="0.05"/>'
        spark1, spark2 = "#FFB817", "#FFFFFF"
    else:
        bg=f'''<linearGradient id="bg" x1="0" y1="0" x2="0.35" y2="1"><stop offset="0" stop-color="#FFFCF3"/><stop offset="1" stop-color="#F5E5C2"/></linearGradient>
  <radialGradient id="glow" cx="512" cy="430" r="330" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#FFF1CC" stop-opacity="1"/><stop offset="1" stop-color="#FFF1CC" stop-opacity="0"/></radialGradient>'''
        deco='<circle cx="60" cy="900" r="170" fill="#EADBB8" opacity="0.5"/><circle cx="990" cy="110" r="150" fill="#EADBB8" opacity="0.5"/>'
        spark1, spark2 = "#FFB817", "#15AFE0"
    s=0.9
    shelf_y=800
    def place(i, cx, bottom, args):
        return f'<g transform="translate({cx-100*s},{bottom-500*s}) scale({s})">{bottle(i,*args)}</g>'
    lime=("#84C62D","#5E9418","#123E64","#0B2A45","#FFF8E8","#15AFE0","#123E64")
    coral=("#FF5266","#C93246","#FFB817","#C98A00","#FFF8E8","#FFB817","#15AFE0")
    gold=("#FFB817","#C98A00","#FF5266","#C93246","#123E64","#84C62D","#FFF8E8")
    raise_=104
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">
<defs>
  {bg}
  <filter id="soft" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="14"/></filter>
</defs>
<rect width="1024" height="1024" fill="url(#bg)"/>
{deco}
<rect width="1024" height="1024" fill="url(#glow)"/>
<ellipse cx="512" cy="{shelf_y+40}" rx="420" ry="34" fill="#0B2238" opacity="0.30" filter="url(#soft)"/>
<rect x="96" y="{shelf_y+14}" width="832" height="62" rx="31" fill="#8B5222" stroke="{OUT}" stroke-width="9"/>
<rect x="96" y="{shelf_y-8}" width="832" height="58" rx="29" fill="#C88538" stroke="{OUT}" stroke-width="9"/>
<rect x="130" y="{shelf_y+2}" width="764" height="10" rx="5" fill="#E7A95C"/>
<path d="M200,{shelf_y+30} h120 M420,{shelf_y+26} h90 M640,{shelf_y+32} h150" stroke="#A86A28" stroke-width="6" stroke-linecap="round"/>
<ellipse cx="512" cy="{shelf_y-6}" rx="70" ry="10" fill="#0B2238" opacity="0.28" filter="url(#soft)"/>
{place(1, 250, shelf_y-4, lime)}
{place(3, 774, shelf_y-4, gold)}
{place(2, 512, shelf_y-4-raise_, coral)}
{star(322,232,48,spark1)}
{star(706,200,36,spark2)}
{star(660,318,22,spark1)}
{star(368,345,18,spark2)}
</svg>'''

v=sys.argv[1]
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), f"bottle-battle-icon-{v}.svg"),"w").write(icon(v))
