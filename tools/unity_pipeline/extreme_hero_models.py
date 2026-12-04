"""Original concept-led monumental gate, geological cover and obelisk kits.
Every breakable model retains four separately named native FBX damage groups."""
from pathlib import Path
import sys,random,math,json,bpy
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/"art_pipeline"))
from models import Mesh,make_materials,panel_prism,radial
from hero_observatory import ashlar_block
from convert_models import stats
from math import pi,cos,sin,tau
GROUPS=("RuinBase","DamageLower","DamageMiddle","DamageTop")
THEMES={
 "glacier":("GlacierMasonry","GlacierTrim","GlacierRecess","TempleRuneIce","GlacialIce"),
 "volcano":("VolcanicMasonry","VolcanicTrim","VolcanicRecess","TempleRuneFire","VolcanicRock"),
 "sanctuary":("SanctuaryMasonry","SanctuaryTrim","SanctuaryRecess","TempleRuneVoid","SanctuaryMasonry")}
def gate(theme):
 rng=random.Random({"glacier":421,"volcano":729,"sanctuary":854}[theme])
 g={n:Mesh(n) for n in GROUPS};base,lo,mid,top=g.values()
 stone,trim,recess,rune,rock=THEMES[theme]
 # Broken stepped foundation and deep stone body form a fully solid cover envelope.
 for z,w,d,h,mat in [(.14,9.1,2.55,.28,recess),(.39,8.8,2.42,.22,trim),(.63,8.4,2.20,.26,stone),(.88,8.05,2.07,.22,trim)]:
  base.block((0,0,z),(w,d,h),mat,.068)
 for k,(a,b,m) in enumerate([(1.0,3.25,lo),(3.25,6.35,mid),(6.35,8.0,top)]):
  m.block((0,0,(a+b)*.5),(7.5,1.72,b-a),recess,.065)
 # Broad hand-cut ashlar courses, with a deep decorative pointed doorway.
 for j in range(12):
  z=1.17+j*.54;m=lo if z<3.25 else mid if z<6.35 else top
  count=5 if j%2==0 else 6
  for sy in [-1,1]:
   for i in range(count):
    x=-3.65+(i+.5)*7.3/count
    if abs(x)<1.8 and z<6.4:continue
    ashlar_block(m,(x,sy*.87,z),(7.3/count-.034,.43,.51),trim if (j+i)%5==0 else stone,.042,0,rng)
  for sx in [-1,1]:
   ashlar_block(m,(sx*3.76,0,z),(.38,1.80,.51),stone,.052,0,rng)
 # Monumental paired piers, cyclic banding and vertical ribs.
 for sign in [-1,1]:
  x=3.67*sign
  for z,wh,depth,h,mat in [(1.08,1.15,2.15,.48,trim),(1.54,1.03,1.98,.35,stone),(3.17,.99,1.98,.23,trim),
                            (4.67,.90,1.96,.22,trim),(6.27,1.15,2.15,.29,trim),(7.92,1.30,2.17,.38,trim)]:
   m=lo if z<3.25 else mid if z<6.35 else top
   m.block((x,0,z),(wh,depth,h),mat,.045)
  for z0,z1,m in [(1.64,3.04,lo),(3.30,4.56,mid),(4.82,6.10,mid),(6.45,7.72,top)]:
   m.block((x,0,(z0+z1)/2),(.82,1.85,z1-z0),stone,.09)
   for sy in [-1,1]:
    m.block((x+.22*sign,sy*.95,(z0+z1)/2),(.14,.18,z1-z0-.08),trim,.022)
    m.block((x-.19*sign,sy*.95,(z0+z1)/2),(.09,.17,z1-z0-.12),"Bronze",.014)
  top.profile((x,0,0),[(8.02,.62),(8.23,.53),(8.52,.43),(8.65,.50),(8.8,.31),(9.22,.07)],trim,8,pi/8)
 # Gothic lancet contour. Two stages of door never leave an unsupported floating panel.
 outline=[(1.86,1.34),(1.86,3.58),(1.73,4.43),(1.31,5.36),(.72,6.15),(0,6.97),(-.72,6.15),(-1.31,5.36),(-1.73,4.43),(-1.86,3.58),(-1.86,1.34)]
 for a in (pi/2,-pi/2):
  r=1.14
  for z0,z1,m in [(1.34,3.25,lo),(3.25,4.43,mid)]:
   panel_prism(m,a,r-.02,[(-1.64,z0),(1.64,z0),(1.64,z1),(-1.64,z1)],.10,recess)
  panel_prism(mid,a,r-.015,[(-1.65,4.43),(1.65,4.43),(1.25,5.36),(.69,6.15),(-.69,6.15),(-1.25,5.36)],.10,recess)
  panel_prism(top,a,r-.015,[(-.69,6.15),(.69,6.15),(0,6.97)],.10,recess)
  for i in range(len(outline)-1):
   p,q=outline[i],outline[i+1];z=(p[1]+q[1])*.5
   m=lo if z<3.25 else mid if z<6.35 else top
   if abs(p[0]-q[0])<.001:
    for j in range(4):
     v=p[1]+(q[1]-p[1])*(j+.5)/4
     m.block(radial(r,a,p[0]+math.copysign(.25,p[0]),v),(.48,.36,abs(q[1]-p[1])/4-.018),trim if j%3==0 else stone,.035,angle=a+pi/2)
   else:
    outward=lambda xy:(xy[0]*1.26,3.58+(xy[1]-3.58)*1.16)
    panel_prism(m,a,r+.09,[p,outward(p),outward(q),q],.32,trim if i%3==0 else stone)
  # Nested bronze lancet and emissive arcane diamond, readable at a distance.
  for j in range(len(outline)-1):
   p,q=outline[j],outline[j+1];z=(p[1]+q[1])*.5
   m=lo if z<3.25 else mid if z<6.35 else top
   m.tube([radial(r+.18,a,p[0],p[1]),radial(r+.18,a,q[0],q[1])],.036,"Bronze",6)
  c=radial(r+.20,a,0,4.84)
  mid.circle(c,.89,.036,"Bronze",(cos(a),sin(a),0),32)
  mid.circle(c,.72,.024,rune,(cos(a),sin(a),0),28)
  for j in range(4):
   ang=j*pi/2;v=radial(r+.22,a,cos(ang)*.70,4.84+sin(ang)*.70)
   mid.gem(v,.10,.24,"Bronze",n=4)
  pts=[radial(r+.245,a,x,z) for x,z in [(0,5.91),(.64,4.84),(0,3.77),(-.64,4.84)]]
  mid.tube(pts,.064,"Bronze",7,True)
  mid.gem(radial(r+.28,a,0,4.13),.34,1.43,rune,pi/4,4)
  for sx in [-1,1]:
   mid.tube([radial(r+.21,a,sx*.22,3.36),radial(r+.21,a,sx*.22,3.87)],.044,rune,6)
   lo.block(radial(r+.08,a,sx*.85,2.21),(.13,.12,1.62),"Bronze",.026,angle=a+pi/2)
   # Small recessed fire/ice lanterns, anchored to masonry.
   for z in [2.0,5.58]:
    m=lo if z<3.25 else mid
    x=sx*2.72;m.block(radial(r+.05,a,x,z-.23),(.48,.36,.22),trim,.04,angle=a+pi/2)
    m.gem(radial(r+.27,a,x,z-.18),.16,.50,rune,pi/4,4)
 # Crown with crenellations and pointed pediment, distinct from the observatory tower.
 for z,w,d,h,m in [(7.02,7.8,1.93,.24,trim),(7.39,8.1,2.04,.25,stone),(8.03,8.6,2.25,.21,trim)]:
  top.block((0,0,z),(w,d,h),m,.055)
 for i in range(7):
  x=(i-3)*1.18
  top.block((x,0,8.34),(.72,1.68,.59),stone,.055)
  top.block((x,0,8.67),(.82,1.77,.15),trim,.028)
 top.profile((0,0,0),[(8.70,.54),(8.92,.68),(9.12,.41),(9.56,.14)],trim,8,pi/8)
 top.gem((0,0,9.27),.15,.45,rune,pi/6,6)
 if theme=="glacier":
  # Icicles are real faceted hanging geometry, not a painted ice decal.
  for x in [-3.1,-2.35,-1.22,1.1,2.1,3.15]:
   h=rng.uniform(.42,1.35);top.gem((x,-.97,7.15-h),.12,h,"GlacialIce",pi/5,5)
 return g
def geological(theme):
 rng=random.Random(884 if theme=="ice" else 440)
 g={n:Mesh(n) for n in GROUPS};base,lo,mid,top=g.values()
 mat="GlacialIce" if theme=="ice" else "VolcanicRock";edge="GlacierTrim" if theme=="ice" else "VolcanicTrim"
 base.profile((0,0,0),[(0,.95),(.13,1.0),(.38,.83)],"GlacierMasonry" if theme=="ice" else "VolcanicRecess",7,pi/8,ridge=.12)
 for k in range(5):
  a=k*tau/5;xx=cos(a)*.34;yy=sin(a)*.34;r=rng.uniform(.29,.43);h=rng.uniform(3.2,5.0)
  for stage,(z0,z1,m) in enumerate([(.36,1.65,lo),(1.65,3.25,mid),(3.25,h,top)]):
   if z1<=z0+.05:continue
   m.profile((xx,yy,0),[(z0,r*(1-.06*stage)),(z1-.07,r*(1-.13*stage)),(z1,r*.64 if stage==2 else r*.94)],mat if k%3 else edge,6,a,ridge=.15)
  if theme=="ice":
   mid.gem((xx+.19,yy-.21,1.2),.13,1.85,"TempleRuneIce",a,5)
  else:
   mid.tube([(xx+.25,yy-.10,1.67),(xx+.22,yy-.065,2.28),(xx+.30,yy-.14,2.79)],.028,"TempleRuneFire",5)
 return g
def obelisk():
 m=Mesh("Obelisk reliquary")
 m.profile((0,0,0),[(0,.85),(.13,.92),(.26,.85),(.42,.66),(.50,.64)],"SanctuaryRecess",4,pi/4)
 m.profile((0,0,0),[(.51,.65),(.61,.70),(.71,.62),(.83,.54)],"SanctuaryTrim",4,pi/4)
 m.profile((0,0,0),[(.82,.49),(1.12,.47),(2.22,.36),(2.62,.17),(2.77,.035)],"SanctuaryMasonry",4,pi/4)
 for a in [i*pi/2 for i in range(4)]:
  r=.38
  pts=[(-.15,1.02),(.15,1.02),(.26,1.54),(0,2.34),(-.26,1.54)]
  panel_prism(m,a,r+.025,pts,.12,"SanctuaryRecess")
  line=[radial(r+.075,a,x,z) for x,z in [(0,1.08),(.18,1.55),(0,2.24),(-.18,1.55)]]
  m.tube(line,.031,"Bronze",5,True)
  m.gem(radial(r+.11,a,0,1.25),.12,.77,"TrapRune",pi/4,4)
 m.gem((0,0,2.38),.24,.49,"TrapCore",pi/4,4)
 for i in range(4):
  a=pi/4+i*pi/2;m.tube([(cos(a)*.50,sin(a)*.50,.88),(cos(a)*.34,sin(a)*.34,2.42)],.028,"Bronze",5)
 return {"Relic":m}
def export(out,report):
 out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
 recipes=[("damage_"+t+"_portal",lambda t=t:gate(t),24000) for t in THEMES]+[("damage_icepillar",lambda:geological("ice"),4500),("damage_basalt",lambda:geological("basalt"),4500),("hero_obelisk",obelisk,4500)]
 for key,make,budget in recipes:
  bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
  for stone,trim,recess,rune,rock in THEMES.values():
   for name,ref in [(stone,"Sandstone"),(trim,"StoneLight"),(recess,"StoneDark"),(rune,"Rune"),(rock,"Slate")]:
    if name not in mats:mats[name]=mats[ref].copy();mats[name].name=name
  for name in ["TrapRune","TrapCore"]:
   mats[name]=mats["Crystal"].copy();mats[name].name=name
  groups=make()
  for mesh in groups.values():mesh.obj(mats)
  before=stats();path=out/(key+".fbx")
  bpy.ops.export_scene.fbx(filepath=str(path),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(path));after=stats()
  if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((key,after,budget))
  assert before["triangles"]==after["triangles"]
  rows.append({"output":path.name,"groups":list(groups),"triangles":after["triangles"],"uv":after["uv"],"normals_finite":after["normals_finite"],"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
  print("EXTREME HERO PASS",key,after["triangles"],flush=True)
 Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
