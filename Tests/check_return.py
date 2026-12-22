"""Offline regression checks for the Return scene. Run with Python 3 from the repo root."""
from pathlib import Path
from math import sin
import re
from collections import deque
from struct import unpack

root = Path('Assets/Scripts/Village')
art = (root/'VillageArt.cs').read_text(encoding='utf8')
layout = (root/'VillageLayout.cs').read_text(encoding='utf8')
chapter = (root/'WuzhongVillageChapter.cs').read_text(encoding='utf8')
ground = (root/'VillageGround.cs').read_text(encoding='utf8')
def guid(file):
    return re.search('guid: ([a-f0-9]{32})', Path(str(file)+'.meta').read_text()).group(1)

scene = Path('Assets/Scenes/WuzhongVillage_Return.unity')
assert guid(root/'WuzhongVillageChapter.cs') in scene.read_text(encoding='utf8')
assert guid(scene) in Path('ProjectSettings/EditorBuildSettings.asset').read_text()
assert 'm_TagString: MainCamera' in scene.read_text(encoding='utf8')
atlas = {}
for name,w,h,body in re.findall(r'Read\("(\w+)", (\d+), (\d+), new\[\] \{(.*?)\}\);',art,re.S):
    file = Path('Assets/Resources/Wuzhong')/(name+'.png')
    with file.open('rb') as fp:
        header = fp.read(26)
    assert unpack('>II',header[16:24]) == (int(w),int(h)) and header[25] == 6
    assert 'nPOTScale: 0' in Path(str(file)+'.meta').read_text()
    rects = []
    for values in re.findall(r'new RectInt\((.*?)\)',body):
        x,y,a,b = map(int,values.split(','))
        assert 0 <= x < x+a <= int(w) and 0 <= y < y+b <= int(h)
        for u,v,c,d in rects:
            assert x+a <= u or u+c <= x or y+b <= v or v+d <= y
        rects.append((x,y,a,b))
    atlas[name] = rects
assert {n:len(r) for n,r in atlas.items()} == {'Village':6,'Cast':12,'Props':16}
print('PASS scene GUIDs, alpha and 34 non-overlapping atlas rectangles')

def num(expr):
    expr=expr.strip().replace('VillageLayout.RoomX','60').replace('RoomX','60').replace('HouseX','-8').replace('f','')
    assert re.fullmatch(r'[0-9. +\-]+',expr),expr
    return sum(float(v) for v in re.findall(r'[+-]?[0-9.]+',expr.replace(' ','')))

# Rasterize the layout at 0.1 units, conservatively approximate the foot capsule by a box.
walls = []
def barrier(x,y,w,h):
    walls.append((x-w/2-.25,x+w/2+.25,y-h/2-.27,y+h/2+.01))
def place(sheet,i,x,y,h,f,d=.38):
    _,_,w,p = atlas[sheet][i]
    barrier(x,y+d/2,w/p*h*f,d)
for line in layout.splitlines():
    m=re.search(r'House\((\d+),"[^"]+",(.*)\);',line)
    if m:
        x,y,h = map(num,m[2].split(','))
        place('Village',int(m[1]),x,y,h,.86,h*.38)
    m=re.search(r'^\s*Barrier\("(?!河道)[^"]+",(.+)\);',line)
    if m: barrier(*map(num,m[1].split(',')))
    m=re.search(r'^\s*Lantern\((.+)\);',line)
    if m: place('Props',5,*map(num,m[1].split(',')),1.68,.36,.24)
for line in (layout+'\n'+chapter).splitlines():
    m=re.search(r'^\s*(?:map\.)?Place\("(?!芦苇|引路灯)[^"]+",\s*art\.(Props|Cast)\[(\d+)\],(.*)\);',line)
    if m and m[3].count(',') >= 3: place(m[1],int(m[2]),*map(num,m[3].split(',')))
for x,y in re.findall(r'new Vector2\(([^,]*?),([^\)]*?)\)',layout.split('foreach (Vector2 pos')[1].split('}) Tree')[0]):
    place('Props',int(num(x)<-10),num(x),num(y),1.92,.26,.44)
for i in range(4): place('Props',4,-19.55+1.41*i,11.6,.96,.88)
assert 'BridgeHalfWidth = 1.35f' in ground and 'RiverHalfWidth = 1.9f' in ground
def river(y): return 11+sin(y*.26)*1.2+sin(y*.64)*.32
for side in [-1,1]:
    for i in range(42):
        y=side*(1.35+i*.55+.275)
        barrier(river(y),y,3.92,.55)
for i in range(21):
    x=-22+2.1*i
    if abs(x)>2.5 and abs(x-10)>2.6:
        place('Props',int(i%4==0),x,18.9+sin(i),1.92,.26,.44)
        place('Props',0,x,-16.25+.42*sin(i*3),1.92,.26,.44)
    place('Props',int(i%3==0),-21,i*1.75-14,1.92,.26,.44)
    place('Props',int(i%5==0),21.23,i*1.75-14,1.92,.26,.44)
    y=i*1.63-14
    if abs(y)>2.35: place('Props',3,river(y)+(-2 if i%2==0 else 2),y,.96,.54)
blocked=set()
for a,b,c,d in walls:
    for x in range(round(10*a),round(10*b)+1):
        for y in range(round(10*c),round(10*d)+1): blocked.add((x,y))
def flood(start):
    assert start not in blocked
    q=deque([start])
    seen={start}
    while q:
        x,y=q.popleft()
        assert -230<x<680 and -160<y<220,'boundary leak'
        for cell in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
            if cell in blocked or cell in seen: continue
            seen.add(cell)
            q.append(cell)
    return seen
village,room=flood((0,-106)),flood((600,-24))
assert (-80,-68) in village and not village.intersection(room)
assert (110,0) in village and (110,24) not in village
points=[(title,num(x),num(y)) for title,x,y in re.findall(r'map.Point\("([^"]+)",([^,]+),([^,]+),',chapter)]
assert len(points)==18,len(points)
for title,x,y in points:
    region=room if x>45 else village
    # Find at least one unobstructed approach directly in front of each point.
    assert any((round(x*10)+dx,round(y*10)-dy) in region
               for dx in range(-2,3) for dy in range(3,11)), title
print('PASS two spawn points, 18 interaction approaches, return, bridge and exterior boundary')
