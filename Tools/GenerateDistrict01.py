"""Build a compact, static low-poly district inside the existing sandbox ring.

Run once against the project before importing the generated assets into Unity.
The output is ordinary Unity meshes, materials, transforms and colliders.
"""
import math
import random
import re
import struct
import sys
import uuid
from pathlib import Path
from collections import defaultdict

root = Path(sys.argv[1]).resolve()
assets = root / "Assets/_Project"
scene_path = root / "Assets/Scenes/Sandbox_Drive.unity"
scene = scene_path.read_text(encoding="utf-8-sig")
if "m_Name: District 01 - Bay Quarter" in scene:
    raise SystemExit("District already exists.")
out = assets / "District01"
if out.exists():
    raise SystemExit("District asset directory already exists.")

mesh_template = (assets / "Night/GuardrailMesh.asset").read_text()
lit_template = (assets / "Night/Concrete.mat").read_text()
glow_template = (assets / "Night/Retro/SignPanel.mat").read_text()
pending = {}
materials = {}
batches = defaultdict(lambda: ([], []))
rng = random.Random(3861)
colliders = []
lights = []


def guid_for(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, "papercup/district01/" + name).hex


def guid_of(path):
    return re.search(r"^guid: ([0-9a-f]{32})", Path(str(path) + ".meta").read_text(), re.M)[1]


def save_asset(name, content, object_id):
    path = out / name
    guid = guid_for(name)
    pending[path] = content
    pending[Path(str(path) + ".meta")] = (
        f"fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n"
        f"  externalObjects: {{}}\n  mainObjectFileID: {object_id}\n"
        "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    )
    return guid


def color_yaml(color):
    return "{r: %.5f, g: %.5f, b: %.5f, a: 1}" % color


def new_mat(name, color, glow=False):
    data = glow_template if glow else lit_template
    data = re.sub(r"(?m)^  m_Name: .+$", "  m_Name: " + name, data)
    if glow:
        data = re.sub(r"(?m)^    - _EmissionColor: .+$", "    - _EmissionColor: " + color_yaml(color), data)
    else:
        for key in ("_BaseColor", "_Color"):
            data = re.sub(rf"(?m)^    - {key}: .+$", f"    - {key}: " + color_yaml(color), data)
        data = re.sub(r"(?m)^    - _Smoothness: .+$", "    - _Smoothness: 0.18", data)
    materials[name] = save_asset(name + ".mat", data, 2100000)


materials["Asphalt"] = guid_of(assets / "Night/Retro/Road.mat")
materials["Pavement"] = guid_of(assets / "Night/Concrete.mat")
materials["White paint"] = guid_of(assets / "Driving/Ivory.mat")
materials["Yellow paint"] = guid_of(assets / "Driving/Amber.mat")
materials["Steel"] = guid_of(assets / "Night/Galvanized.mat")
for name, color in {
    "Plaster": (.48,.44,.38), "Brick": (.36,.18,.13), "Slate": (.25,.29,.34),
    "Cream tile": (.48,.48,.42), "Muted blue": (.19,.30,.39),
    "Shop glass": (.09,.15,.18), "Roof tar": (.075,.08,.105),
    "Roller shutter": (.28,.30,.32), "Plant": (.10,.19,.12),
    "Dark sign": (.055,.065,.09), "Road sign green": (.045,.20,.17),
    "Red awning": (.45,.12,.08)
}.items():
    new_mat(name,color)
for name,color in {
    "Warm window": (1.3,.77,.35), "Cool window": (.36,.66,.8),
    "White sign": (2.1,1.87,1.5), "Amber sign": (2.4,.74,.18),
    "Red sign": (2.3,.18,.10), "Green sign": (.18,1.2,.69)
}.items():
    new_mat(name,color,True)


def quad(mat, points, normal, uv=None):
    vertices, indices = batches[mat]
    offset = len(vertices)
    uv = uv or [(0,0),(0,1),(1,1),(1,0)]
    # 56-byte Unity vertex layout: position, normal, tangent, uv0, uv1.
    for p,t in zip(points,uv):
        tangent = (1,0,0,1) if abs(normal[0]) < .9 else (0,0,1,1)
        vertices.append((*p,*normal,*tangent,*t,*t))
    indices.extend((offset,offset+1,offset+2,offset,offset+2,offset+3))


def slab(mat,x0,x1,z0,z1,y):
    if x1<=x0 or z1<=z0: return
    pts=[(x0,y,z0),(x0,y,z1),(x1,y,z1),(x1,y,z0)]
    quad(mat,pts,(0,1,0),[(x/6,z/6) for x,_,z in pts])


def box(mat,x,y,z,w,h,d,collision=False):
    a,b=x-w/2,x+w/2
    c,e=y-h/2,y+h/2
    f,g=z-d/2,z+d/2
    quad(mat,[(a,e,f),(a,e,g),(b,e,g),(b,e,f)],(0,1,0))
    quad(mat,[(a,c,g),(b,c,g),(b,e,g),(a,e,g)],(0,0,1))
    quad(mat,[(b,c,f),(a,c,f),(a,e,f),(b,e,f)],(0,0,-1))
    quad(mat,[(b,c,g),(b,c,f),(b,e,f),(b,e,g)],(1,0,0))
    quad(mat,[(a,c,f),(a,c,g),(a,e,g),(a,e,f)],(-1,0,0))
    quad(mat,[(a,c,f),(b,c,f),(b,c,g),(a,c,g)],(0,-1,0))
    if collision: colliders.append((x,y,z,w,h,d))


# Two east-west connections to the old loop, linked by a smaller north-south street.
for z in (-90,30):
    slab("Asphalt",0,130,z-6,z+6,.028)
    for x0,x1 in ((9,59),(71,121)):
        for side in (-1,1):
            zz=z+side*7.7
            box("Pavement",(x0+x1)/2,.06,zz,x1-x0,.12,3.4)
            slab("White paint",x0,x1,z+side*5.45-.055,z+side*5.45+.055,.038)
        for x in range(x0+3,x1,8):
            slab("Yellow paint",x-1.6,x+1.6,z-.085,z+.085,.038)
    for x in (4,60,70,126):
        for i in range(7):
            zz=z-4.8+i*1.55
            slab("White paint",x-.8,x+.8,zz-.33,zz+.33,.039)
slab("Asphalt",59,71,-84,24,.028)
for side in (-1,1):
    box("Pavement",65+side*7.7,.06,-30,3.4,.12,104)
    slab("White paint",65+side*5.45-.06,65+side*5.45+.06,-81,21,.037)
for z in range(-78,20,8):
    slab("Yellow paint",64.91,65.09,z-1.5,z+1.5,.038)
for z in (-79,19):
    for i in range(7):
        xx=60.3+i*1.55
        slab("White paint",xx-.34,xx+.34,z-.75,z+.75,.04)

# Simple pixel-letter plates, authored as mesh faces so they stay crisp at 400p.
FONT = {
    "A":("01110","11011","11011","11111","11011"),
    "B":("11110","11011","11110","11011","11110"),
    "C":("01111","11000","11000","11000","01111"),
    "D":("11110","11011","11011","11011","11110"),
    "E":("11111","11000","11110","11000","11111"),
    "F":("11111","11000","11110","11000","11000"),
    "G":("01111","11000","11011","11011","01111"),
    "H":("11011","11011","11111","11011","11011"),
    "I":("111","010","010","010","111"),
    "J":("00111","00011","00011","11011","01110"),
    "K":("11011","11110","11100","11110","11011"),
    "L":("11000","11000","11000","11000","11111"),
    "M":("11011","11111","11111","11011","11011"),
    "N":("11011","11111","11111","11011","11011"),
    "O":("01110","11011","11011","11011","01110"),
    "P":("11110","11011","11110","11000","11000"),
    "R":("11110","11011","11110","11011","11011"),
    "S":("01111","11000","01110","00011","11110"),
    "T":("11111","00100","00100","00100","00100"),
    "U":("11011","11011","11011","11011","01110"),
    "V":("11011","11011","11011","01010","00100"),
    "W":("11011","11011","11111","11111","11011"),
    "Y":("11011","11011","01110","00100","00100"),
    "0":("01110","11011","11011","11011","01110"),
    "1":("010","110","010","010","111"),
    "2":("11110","00011","01110","11000","11111"),
    "4":("11011","11011","11111","00011","00011"),
    "8":("01110","11011","01110","11011","01110"),
    " ":("00",)*5,
    "-":("000","000","111","000","000"),
}


def sign_text(text,x,y,z,facing,mat,pixel=.12):
    width=sum(len(FONT[ch][0])+1 for ch in text)-1
    pos=-width*pixel*.5
    # Looking at a -Z-facing wall (positive Z driving direction), left-to-right is +X.
    direction=-facing
    normal=(0,0,facing)
    for ch in text:
        for row,line in enumerate(FONT[ch]):
            for col,bit in enumerate(line):
                if bit=="0": continue
                xa=x+direction*(pos+col*pixel)
                xb=xa+direction*pixel*.88
                ya=y+(2.5-row)*pixel
                yb=ya-pixel*.87
                if facing<0: pts=[(xa,yb,z),(xa,ya,z),(xb,ya,z),(xb,yb,z)]
                else: pts=[(xa,yb,z),(xa,ya,z),(xb,ya,z),(xb,yb,z)]
                quad(mat,pts,normal)
        pos+=(len(FONT[ch][0])+1)*pixel


def shop(x,z,w,d,h,facing,wall,name,accent):
    box(wall,x,h*.5,z,w,h,d,True)
    box("Roof tar",x,h+.14,z,w+.28,.28,d+.28)
    # Parapet, roof plant, facade recess strips and bands.
    box(wall,x,h+.5,z-d/2,w,.75,.22)
    box(wall,x,h+.5,z+d/2,w,.75,.22)
    box("Steel",x+w*.21,h+.68,z+d*.19,2.1,1.1,1.55)
    front=z+facing*d*.5
    box("Roof tar",x,3.48,front+facing*.1,w+.05,.32,.2)
    if name:
        box("Dark sign",x,3.13,front+facing*.13,w*.78,.9,.22)
        sign_text(name,x,3.07,front+facing*.26,facing,accent,.13)
        box("Red awning" if accent=="Red sign" else "Steel",x,2.58,front+facing*.58,w*.81,.18,1.1)
        for j in range(3):
            xx=x+(j-1)*w*.29
            box("Steel",xx,1.37,front+facing*.07,w*.23,2.4,.13)
            surface="Roller shutter" if name in ("GARAGE","PARK") and j!=1 else "Shop glass"
            box(surface,xx,1.37,front+facing*.15,w*.21,2.18,.06)
            if surface=="Shop glass":
                box("Warm window" if j%2==0 else "Cool window",xx,1.5,front+facing*.192,w*.19,.96,.035)
                box("Dark sign",xx,1.5,front+facing*.225,.07,1.12,.025)
            else:
                for k in range(9): box("Steel",xx,.48+k*.21,front+facing*.19,w*.20,.025,.02)
    for y in range(5,int(h-1),3):
        box("Steel",x,y-1.28,front+facing*.13,w,.10,.26)
        for i in range(max(2,int(w/2.5))):
            xx=x-w*.39+i*(w*.78/max(1,int(w/2.5)-1))
            box("Steel",xx,y,front+facing*.05,1.52,1.3,.1)
            shade=rng.choice(["Shop glass","Shop glass","Warm window","Cool window"])
            box(shade,xx,y,front+facing*.115,1.3,1.1,.035)
            box("Steel",xx,y,front+facing*.145,.065,1.11,.02)
    for side in (-1,1):
        for y in range(5,int(h-1),3):
            for k in range(3):
                zz=z+(k-1)*d*.28
                box("Steel",x+side*(w*.5+.055),y,zz,.11,1.3,1.45)
                box(rng.choice(["Shop glass","Shop glass","Cool window","Warm window"]),
                    x+side*(w*.5+.12),y,zz,.035,1.1,1.22)


# Primary commercial street, with distinctive storefronts and interruptions between lots.
names=["GARAGE","RAMEN","MOTEL","PARK","STORE","HOTEL"]
walls=["Brick","Plaster","Slate","Cream tile","Muted blue","Plaster"]
accents=["White sign","Red sign","Amber sign","Green sign","White sign","Amber sign"]
for facing,z in ((-1,-73),(1,-107)):
    for i,x in enumerate((21,35.6,49.8,80.2,94.4,109)):
        k=i if facing<0 else (i+3)%6
        width=12.4+(i%2)*.7
        depth=12+(i%3)*1.5
        # Frontages stay behind the pavement edge (9.4 metres from centre).
        building_z = -90-facing*(10+depth*.5)
        height=(8,11,14,9,16,12)[k]
        shop(x,building_z,width,depth,height,facing,walls[k],names[k],accents[k])

# Quieter blocks along the linking street and secondary road.
for x in (23,43,87,107):
    for z in (-42,-11,48):
        h=rng.choice((11,14,17,20))
        wall=rng.choice(("Slate","Plaster","Brick","Muted blue"))
        shop(x,z,15.2,18,h,-1 if z>0 else 1,wall,"","White sign")

# Street lights staggered on both sides. Cover carriageway with modest warm pools.
def lamp(x,z,side,along_x=True):
    box("Steel",x,3.25,z,.14,6.5,.14)
    if along_x:
        lx,lz=x,z-side*1.8
        box("Steel",x,6.4,z-side*.9,.12,.12,1.8)
        box("Roof tar",lx,6.39,lz,.42,.19,.92)
        box("Warm window",lx,6.27,lz,.36,.065,.75)
    else:
        lx,lz=x-side*1.8,z
        box("Steel",x-side*.9,6.4,z,1.8,.12,.12)
        box("Roof tar",lx,6.39,lz,.92,.19,.42)
        box("Warm window",lx,6.27,lz,.75,.065,.36)
    lights.append((lx,6.25,lz))


for z in (-90,30):
    for x,side in ((17,-1),(37,1),(53,-1),(77,1),(93,-1),(113,1)):
        lamp(x,z+side*7.7,side)
for z,side in ((-63,-1),(-32,1),(0,-1)):
    lamp(65+side*7.7,z,side,False)

# Roadside furniture. Keep the actual carriageway and turning radii clear.
for x,z,face in [(14,-79,-1),(55,-101,1),(77,-79,-1),(116,-101,1)]:
    box("Muted blue",x,.95,z,.75,1.9,.55,True)
    box("Cool window",x,1.26,z+face*.30,.56,.63,.035)
    box("White sign",x,.62,z+face*.3,.40,.09,.04)
for x in (29,47,83,103):
    for z in (-78,18):
        box("Pavement",x,.23,z,1.1,.46,1.1)
        box("Brick",x,.78,z,.22,.85,.23)
        box("Plant",x,1.86,z,1.2,1.45,1.1)
for x,z,facing,words in ((12,-81,-1,"BAY 01"),(118,-99,1,"BAY 01"),(56,21,1,"PARK")):
    box("Steel",x,1.8,z,.12,3.6,.12)
    box("Road sign green",x,3.05,z,2.55,.61,.12)
    sign_text(words,x,3.04,z+facing*.069,facing,"White sign",.058)


def vec(values):
    return "{x: %.6g, y: %.6g, z: %.6g}" % tuple(values)


def replace_field(data, pattern, replacement, count=1):
    result,n=re.subn(pattern,replacement,data,count=count,flags=re.M)
    if n==0: raise ValueError(f"Missing field {pattern}")
    return result


def write_mesh(name, vertices, indices):
    n=len(vertices)
    if n>65535: raise ValueError(f"{name}: index overflow")
    if not indices or max(indices)>=n: raise ValueError(name)
    data=mesh_template
    data=replace_field(data,r"^  m_Name: .+$","  m_Name: "+name)
    data=replace_field(data,r"^    indexCount: \d+$","    indexCount: "+str(len(indices)))
    data=replace_field(data,r"^    vertexCount: \d+$","    vertexCount: "+str(n))
    data=replace_field(data,r"^    m_VertexCount: \d+$","    m_VertexCount: "+str(n))
    centres=[];extents=[]
    for axis in range(3):
        low=min(v[axis] for v in vertices);high=max(v[axis] for v in vertices)
        centres.append((low+high)*.5);extents.append(max(.001,(high-low)*.5))
    data=replace_field(data,r"^(\s*)m_Center: \{[^\n]+\}$",lambda m:m[1]+"m_Center: "+vec(centres),2)
    data=replace_field(data,r"^(\s*)m_Extent: \{[^\n]+\}$",lambda m:m[1]+"m_Extent: "+vec(extents),2)
    raw=b"".join(struct.pack("<14f",*v) for v in vertices)
    data=replace_field(data,r"^    m_DataSize: \d+$","    m_DataSize: "+str(len(raw)))
    data=replace_field(data,r"^    _typelessdata: [0-9a-f]+$","    _typelessdata: "+raw.hex())
    data=replace_field(data,r"^  m_IndexBuffer: [0-9a-f]+(y?)$",lambda m:"  m_IndexBuffer: "+struct.pack("<"+"H"*len(indices),*indices).hex()+m[1])
    return save_asset(name+".asset",data,4300000)


# Open the inner rails at the four T-junctions. Remove whole original cube elements.
def open_barrier(name):
    p=assets/"Night"/(name+".asset")
    data=p.read_text()
    n=int(re.search(r"m_VertexCount: (\d+)",data)[1])
    stride=int(re.search(r"m_DataSize: (\d+)",data)[1])//n
    raw=bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)",data)[1])
    pos=[struct.unpack_from("<fff",raw,k*stride) for k in range(n)]
    removed=set()
    if n%24: raise ValueError("Unexpected primitive batch layout: "+name)
    for start in range(0,n,24):
        centre=[sum(v[i] for v in pos[start:start+24])/24 for i in range(3)]
        x,y,z=centre
        if (7<x<11 or 119<x<123) and min(abs(z+90),abs(z-30))<9 and y<1.6:
            removed.update(range(start,start+24))
    if not removed: print(name,"no pieces at junction");return
    raw=bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)",data)[1])
    indices=struct.unpack("<"+"H"*(len(raw)//2),raw)
    kept=[]
    for i in range(0,len(indices),3):
        tri=indices[i:i+3]
        if not any(j in removed for j in tri):kept.extend(tri)
    new_index=struct.pack("<"+"H"*len(kept),*kept).hex()
    data=replace_field(data,r"^    indexCount: \d+$","    indexCount: "+str(len(kept)))
    data=replace_field(data,r"^  m_IndexBuffer: [0-9a-f]+(y?)$",lambda m:"  m_IndexBuffer: "+new_index+m[1])
    pending[p]=data
    print(name, "removed", (len(indices)-len(kept))//3, "triangles")


for name in ("GuardrailMesh","Guardrail trimMesh","ConcreteMesh","GalvanizedMesh","PorcelainMesh","SignalMesh"):
    open_barrier(name)


# Serialize normal scene objects using the existing project's component format.
docs=[]
children=[]
used={int(v) for v in re.findall(r"^--- !u!\d+ &(-?\d+)",scene,re.M)}
next_id=1914000000
def alloc():
    global next_id
    while next_id in used:next_id+=1
    result=next_id;used.add(result);next_id+=1
    return result


def object_doc(go, name, components, layer=0):
    return f"""--- !u!1 &{go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
"""+''.join(f"  - component: {{fileID: {c}}}\n" for c in components)+f"""  m_Layer: {layer}
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
"""


def transform_doc(tr,go,position,parent,child_ids=(),rotation=(0,0,0,1)):
    child_yaml="\n"+"".join(f"  - {{fileID: {i}}}\n" for i in child_ids) if child_ids else " []\n"
    return f"""--- !u!4 &{tr}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  serializedVersion: 2
  m_LocalRotation: {{x: {rotation[0]}, y: {rotation[1]}, z: {rotation[2]}, w: {rotation[3]}}}
  m_LocalPosition: {vec(position)}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:{child_yaml}  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
"""


def template_doc(type_id,file_id):
    return re.search(rf"(?ms)^--- !u!{type_id} &{file_id}\n.*?(?=^--- !u!|\Z)",scene)[0]


def rebind(doc,typ,new_id,go):
    doc=replace_field(doc,rf"^--- !u!{typ} &-?\d+$",f"--- !u!{typ} &{new_id}")
    return replace_field(doc,r"^  m_GameObject: \{fileID: -?\d+\}$",f"  m_GameObject: {{fileID: {go}}}")


root_go,root_tr=alloc(),alloc()
renderer_template=template_doc(23,1777164721)
filter_template=template_doc(33,1777164722)
collider_template=template_doc(65,896836067)
light_template=template_doc(108,6312316)
urp_light_template=template_doc(114,6312317)

for name,(vertices,indices) in batches.items():
    if not vertices:continue
    mesh_guid=write_mesh(name.replace(" ","")+"Mesh",vertices,indices)
    go,tr,mr,mf=alloc(),alloc(),alloc(),alloc()
    children.append(tr)
    docs.append(object_doc(go,name+" geometry",[tr,mr,mf]))
    docs.append(transform_doc(tr,go,(0,0,0),root_tr))
    renderer=rebind(renderer_template,23,mr,go)
    renderer=replace_field(renderer,r"^  - \{fileID: 2100000, guid: [0-9a-f]{32}, type: 2\}$",
        f"  - {{fileID: 2100000, guid: {materials[name]}, type: 2}}")
    if name not in ("Asphalt","Yellow paint","White paint") and not name.endswith(("sign","window")):
        renderer=replace_field(renderer,r"^  m_CastShadows: 0$","  m_CastShadows: 1")
    docs.append(renderer)
    filt=rebind(filter_template,33,mf,go)
    docs.append(replace_field(filt,r"^  m_Mesh: .+$",f"  m_Mesh: {{fileID: 4300000, guid: {mesh_guid}, type: 2}}"))
    print(name,len(vertices),"vertices",len(indices)//3,"triangles")

for i,(x,y,z,w,h,d) in enumerate(colliders):
    go,tr,col=alloc(),alloc(),alloc();children.append(tr)
    docs.append(object_doc(go,f"Building boundary {i+1:02d}",[tr,col]))
    docs.append(transform_doc(tr,go,(x,y,z),root_tr))
    box_doc=rebind(collider_template,65,col,go)
    docs.append(replace_field(box_doc,r"^  m_Size: .+$","  m_Size: "+vec((w,h,d))))

for i,pos in enumerate(lights):
    go,tr,lt,extra=alloc(),alloc(),alloc(),alloc();children.append(tr)
    docs.append(object_doc(go,f"District street lamp {i+1:02d}",[tr,lt,extra]))
    docs.append(transform_doc(tr,go,pos,root_tr,rotation=(.7071068,0,0,.7071068)))
    l=rebind(light_template,108,lt,go)
    l=replace_field(l,r"^  m_Intensity: .+$","  m_Intensity: 175")
    l=replace_field(l,r"^  m_Range: .+$","  m_Range: 17")
    l=replace_field(l,r"^  m_SpotAngle: .+$","  m_SpotAngle: 133")
    docs.append(l);docs.append(rebind(urp_light_template,114,extra,go))

docs.insert(0,object_doc(root_go,"District 01 - Bay Quarter",[root_tr]))
docs.insert(1,transform_doc(root_tr,root_go,(0,0,0),0,children))
roots_header=re.search(r"(?ms)^SceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n(?:  - \{fileID: \d+\}\n)+",scene)
if not roots_header:raise ValueError("Scene roots not found")
scene=scene[:roots_header.end()]+f"  - {{fileID: {root_tr}}}\n"+scene[roots_header.end():]
scene += "\n" + "".join(docs)
scene = replace_field(scene,r"^  mapRange: 155$","""  mapRange: 155
  extraRoadSegments:
  - {x: 0, y: 0, z: -90}
  - {x: 130, y: 0, z: -90}
  - {x: 0, y: 0, z: 30}
  - {x: 130, y: 0, z: 30}
  - {x: 65, y: 0, z: -90}
  - {x: 65, y: 0, z: 30}""")
pending[scene_path]=scene

hud=assets/"Driving/DriveHud.cs"
code=hud.read_text(encoding="utf-8-sig")
code=code.replace("    Vector3[] route;","    [SerializeField] Vector3[] extraRoadSegments;\n    Vector3[] route;")
old="""                    previous=next;
                }
            }
            Vector2 north"""
new="""                    previous=next;
                }
                if (extraRoadSegments != null)
                {
                    for (int i=0; i+1<extraRoadSegments.Length; i+=2)
                    {
                        Vector2 a=Project(extraRoadSegments[i]);
                        Vector2 b=Project(extraRoadSegments[i+1]);
                        if (Clip(ref a,ref b,67f))
                            Stroke(vh,pass==0?RoadEdge:RoadFill,centre+a,centre+b,pass==0?11:7);
                    }
                }
            }
            Vector2 north"""
if old not in code:raise ValueError("Radar code changed")
pending[hud]=code.replace(old,new)

out.mkdir()
pending[Path(str(out)+".meta")]="fileFormatVersion: 2\nguid: "+guid_for("folder")+"\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
for p,data in pending.items():
    p.write_text(data,encoding="utf-8",newline="\n")
print("District assets:",len(pending),"files; scene objects:",len(children),"children; buildings and props:",len(colliders),"colliders; street lamps:",len(lights))
