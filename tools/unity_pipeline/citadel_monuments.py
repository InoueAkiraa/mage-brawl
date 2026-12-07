"""Original Citadel monument and distant-world kit, built from the approved concept.
Every gameplay monument has the four damage groups used by StructureView.
Distant islands are expressly non-gameplay silhouettes, not walkable platforms.
All geometry is Z-up in metres, exported/reimported as actual FBX."""
from pathlib import Path
import sys, random, math, json, bpy
from math import pi,tau,sin,cos
from mathutils import Vector,Matrix,Euler
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/"art_pipeline"))
from models import Mesh,make_materials,radial,panel_prism,arched_panel,facade_arch,stone_arch,lantern,rosette,append_part,wizard_head,wizard_hat_tip
from hero_observatory import ashlar_block,star
from convert_models import stats
from staged_blocks import StagedMasonry, export_staged

STAGES=("RuinBase","DamageLower","DamageMiddle","DamageTop")
ASH=["CitadelAshlar"]*5+["CitadelTrim","CitadelRecess"]

def stages():return {name:Mesh(name) for name in STAGES}

def rect_course(m,z,w,d,h,mat):
    m.block((0,0,z+h*.5),(w,d,h),mat,.05)

def buttress():
    rng=random.Random(7149);gs=stages();base,low,mid,top=[gs[n] for n in STAGES]
    # The box envelope is solid. Layered plinths, narrow recessed lancets,
    # broad moulded ledges and real stone courses frame the central observatory.
    for z,w,d,h,mat in [(0,2.74,2.18,.22,"CitadelRecess"),(.22,2.66,2.12,.18,"CitadelTrim"),(.40,2.46,1.94,.44,"CitadelAshlar"),(.84,2.56,2.02,.14,"CitadelTrim")]:
        rect_course(base,z,w,d,h,mat)
    for m,z0,z1 in ((low,.96,2.45),(mid,2.45,5.43),(top,5.43,6.17)):
        rect_course(m,z0,2.12,1.63,z1-z0,"CitadelRecess")
    # Each face has staggered masonry. The thin backing core means no hollow-looking
    # door or invented traversable passage on a solid collider.
    for j in range(10):
        z=.98+j*.455;g=low if z<2.40 else mid if z<5.40 else top
        for side in range(4):
            a=side*pi/2
            r=1.055 if side%2==0 else .815
            span=1.60 if side%2==0 else 2.08
            widths=[span/3]*3 if j%2==0 else [span/4,span/2,span/4]
            t=-span*.5
            for w in widths:
                ashlar_block(g,radial(r+.055,a,t+w*.5,z+.220),(w-.021,.18,.416),rng.choice(ASH),.037,a+pi/2,rng);t+=w
    for x in (-1,1):
        for y in (-.76,.76):
            base.profile((x,y,0),[(.65,.18),(.79,.245),(.97,.21)],"CitadelTrim",8,pi/8)
            low.profile((x,y,0),[(.94,.205),(1.18,.23),(1.30,.18),(2.48,.16)],"CitadelAshlar",8,pi/8)
            mid.profile((x,y,0),[(2.43,.16),(4.80,.165),(4.95,.24),(5.14,.25),(5.30,.19)],"CitadelAshlar",8,pi/8)
            top.profile((x,y,0),[(5.25,.20),(5.60,.27),(5.75,.28),(5.94,.22)],"CitadelTrim",8,pi/8)
    for side in range(4):
        a=side*pi/2;r=1.16 if side%2==0 else .92
        w=.45 if side%2==0 else .61
        arched_panel(mid,a,r+.012,1.88,w,3.15,"ObservatoryPanel" if side%2 else "Patina")
        stone_arch(mid,a,r+.065,1.88,w,3.15,.14)
        facade_arch(mid,a,r+.123,2.02,w-.09,2.92,"Bronze",.024)
        star(mid,a,r+.14,3.46,w*.70)
        mid.tube([radial(r+.15,a,0,2.32),radial(r+.15,a,w*.21,2.66),radial(r+.15,a,0,2.91),radial(r+.15,a,-w*.21,2.66),radial(r+.15,a,0,2.32)],.017,"Bronze",5)
        mid.gem(radial(r+.13,a,0,4.99),.092,.24,"AstralCrystal",n=4)
        # Small carved consoles under the cornice.
        for k in (-1,0,1):
            top.block(radial(r-.024,a,k*span/4,5.47),(.29,.24,.26),"CitadelTrim",.035,angle=a+pi/2)
    for z,w,d,h,mat in [(5.68,2.36,1.95,.20,"CitadelRecess"),(5.88,2.62,2.12,.20,"CitadelTrim"),(6.08,2.68,2.15,.16,"Bronze"),(6.24,2.48,1.98,.14,"CitadelTrim")]:
        rect_course(top,z,w,d,h,mat)
    # Curved low dome, gold finial and corner merlons create a tiered silhouette.
    top.profile((0,0,0),[(6.34,.79),(6.47,.83),(6.65,.70),(6.82,.47),(6.93,.26)],"Patina",16,ell=(1,.80))
    top.profile((0,0,0),[(6.83,.29),(6.95,.29),(7.02,.15),(7.16,.04)],"Bronze",8)
    for x,y in [(-1,.69),(1,.69),(-1,-.69),(1,-.69)]:
        top.profile((x,y,0),[(6.32,.19),(6.48,.23),(6.61,.15),(6.78,.04)],"CitadelTrim",6)
    return gs

def column():
    """Staged, sculpted astrolabe pier as discrete Block_* stones (sheet masonry)."""
    rng=random.Random(7318);staged=StagedMasonry()
    # Core rings stay as single solids per stage so the pier reads solid when intact;
    # the breakaway look comes from the voussoir wedges authored as separate blocks.
    for stage,rows,mat in [
        ("RuinBase",[(0,.84),(.11,.88),(.22,.88),(.26,.81)],"CitadelRecess"),
        ("RuinBase",[(.24,.82),(.30,.86),(.43,.86),(.49,.76)],"CitadelTrim"),
        ("RuinBase",[(.48,.75),(.61,.80),(.68,.74)],"CitadelAshlar"),
        ("DamageLower",[(.66,.61),(.73,.68),(.83,.69),(1.45,.67)],"CitadelRecess"),
        ("DamageMiddle",[(1.43,.67),(2.02,.66),(2.77,.68)],"CitadelRecess"),
        ("DamageTop",[(2.75,.67),(3.15,.69),(3.31,.72)],"CitadelRecess")]:
        staged.profile(stage,(0,0,0),rows,mat,12,pi/12,ridge=.016)
    courses=[(.74,1.08),(1.09,1.44),(1.45,1.87),(1.88,2.30),(2.31,2.77),(2.78,3.15)]
    for j,(z0,z1) in enumerate(courses):
        stage="DamageLower" if j<2 else "DamageMiddle" if j<5 else "DamageTop"
        n=8
        for k in range(n):
            a=(k+.50*(j%2))*tau/n
            r=.698+rng.uniform(-.014,.024)
            staged.wedge(stage,a+.012,a+tau/n-.012,.58,r,z0,z1,rng.choice(ASH),.028)
    for stage,z0,z1 in [("DamageLower",.82,1.42),("DamageMiddle",1.45,2.75),("DamageTop",2.78,3.14)]:
        for side in range(2):
            points=[]
            for j in range(17):
                z=z0+(z1-z0)*j/16;a=z*2.10+side*pi
                points.append((.714*cos(a),.714*sin(a),z))
            staged.tube(stage,points,.027 if side==0 else .017,"Bronze" if side==0 else "Patina",5)
    staged.profile("DamageTop",(0,0,0),[(3.12,.70),(3.19,.75),(3.26,.79),(3.32,.79)],"CitadelTrim",12,pi/12)
    staged.profile("DamageTop",(0,0,0),[(3.31,.72),(3.40,.82),(3.44,.85),(3.67,.85),(3.72,.81)],"CitadelAshlar",8,pi/8)
    staged.profile("DamageTop",(0,0,0),[(3.71,.81),(3.78,.88),(3.91,.88),(3.98,.83)],"CitadelTrim",8,pi/8)
    for k in range(4):
        a=k*pi/2
        staged.block("DamageTop",radial(.765,a,0,3.53),(.36,.13,.30),"CitadelRecess",.033,angle=a+pi/2)
        pts=[radial(.845,a,x,z) for x,z in [(0,3.66),(.105,3.53),(0,3.40),(-.105,3.53),(0,3.66)]]
        staged.tube("DamageTop",pts,.017,"Bronze",6)
        staged.gem("DamageTop",radial(.793,a,0,3.47),.049,.12,"AstralCrystal",n=4)
        staged.block("DamageTop",radial(.72,a,.22,3.33),(.19,.23,.19),"CitadelTrim",.035,angle=a+pi/2)
        staged.block("DamageTop",radial(.72,a,-.22,3.33),(.19,.23,.19),"CitadelTrim",.035,angle=a+pi/2)
    for z,r in [(.69,.765),(3.27,.80),(3.74,.835)]:
        stage="RuinBase" if z<1 else "DamageTop"
        staged.profile(stage,(0,0,0),[(z,r),(z+.035,r+.005)],"Bronze",12,pi/12)
    return staged

def robe(m,rings,material,seed=0,n=44):
    # Continuous carved fabric with changing asymmetric folds; not rings of
    # stacked primitive cones. Folds run from hip to hem, bending with weight.
    out=[]
    for j,(cx,cy,z,rx,ry,depth,twist) in enumerate(rings):
        row=[]
        for i in range(n):
            a=i*tau/n
            fold=.55*sin(a*7+twist)+.30*cos(a*11-twist*.6)+.15*sin(a*15+seed)
            f=1+depth*fold
            row.append((cx+cos(a)*rx*f,cy+sin(a)*ry*f,z+.035*sin(a*4+twist)))
        out.append(row)
    m.rows(out,material,smooth=True)

def sleeve(m,points,radii,mat,n=20):
    # Tube section with hewn fabric folds and changing cross section.
    pts=[Vector(v) for v in points];rings=[]
    for k,p in enumerate(pts):
        direction=(pts[min(k+1,len(pts)-1)]-pts[max(k-1,0)]).normalized()
        u=direction.cross(Vector((0,0,1)))
        if u.length<.001:u=direction.cross(Vector((0,1,0)))
        u.normalize();v=direction.cross(u).normalized()
        rings.append([tuple(p+(u*cos(i*tau/n)+v*sin(i*tau/n))*radii[k]*(1+.09*sin(i*tau/n*5+.7*k))) for i in range(n)])
    m.rows(rings,mat,smooth=True)

def guardian(variant):
    gs=stages();base,low,mid,top=[gs[n] for n in STAGES];rng=random.Random(241+variant)
    base.profile((0,0,0),[(0,1.08),(.13,1.15),(.28,1.15),(.38,1.04),(.50,.93),(.76,.87),(.87,.97),(1.00,1.04),(1.12,.89)],"CitadelRecess",8,pi/8)
    for i in range(4):
        a=i*pi/2
        base.block(radial(.82,a,0,.66),(.79,.13,.43),"CitadelAshlar",.045,angle=a+pi/2)
        star(base,a,.94,.66,.255)
        for t in (-.41,.41):
            base.gem(radial(.96,a,t,.98),.055,.13,"AstralCrystal",n=4)
    # Monument is carved all in one mineral family. Vary face/robe roughness
    # subtly, never use active player cloth or realistic skin colour.
    robe(low,[(0,0,1.09,.75,.53,.12,0),(-.05,.00,1.23,.72,.51,.17,.22),(.035,.03,1.48,.65,.48,.20,.40),(.065,.025,1.81,.56,.41,.19,.59),(.045,-.01,2.12,.43,.35,.15,.7),(.02,-.02,2.36,.41,.33,.08,.9)],"CitadelAshlar",variant)
    # Long hanging front scarf with layered sculpted seams.
    for s in (-1,1):
        low.tube([(s*.12,-.34,2.32),(s*.18,-.40,2.02),(s*.22,-.45,1.66),(s*.30,-.49,1.37),(s*.34,-.49,1.18)],[.039,.042,.052,.045,.020],"CitadelTrim",8)
    # Hip and waist gently twist towards the raised arm.
    robe(mid,[(.02,-.02,2.28,.40,.33,.08,.8),(.01,-.03,2.47,.39,.32,.11,1.0),(-.06,-.04,2.70,.43,.34,.09,1.3),(-.14,-.03,2.93,.51,.36,.075,1.48),(-.10,0,3.10,.31,.28,.09,1.6)],"CitadelAshlar",variant+2)
    # Broad sculpted cloak over both shoulders with asymmetrical drape.
    rows=[]
    for j,(z,w,y) in enumerate([(1.25,.70,.40),(1.59,.66,.44),(1.95,.61,.42),(2.33,.52,.35),(2.72,.56,.26),(2.99,.52,.18),(3.10,.30,.16)]):
        pts=[]
        for i in range(23):
            a=pi*i/22
            pts.append((cos(a)*w-.08*sin(j*.35),y+sin(a)*(.29+.033*cos(i*.9+j*.6))+.045*cos(a*7+j*.5),z+.038*sin(a*5+j*.5)))
        rows.append(pts)
    # Cloak is an actual double-sided solid shell; split by damage into lower
    # and upper connected portions rather than leaving an orphaned cape.
    def cape(dest,rows):
        front=[p for row in rows for p in row];n=23;N=len(front);faces=[]
        for j in range(len(rows)-1):
            for i in range(n-1):
                f=(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i);faces+=[f,tuple(N+k for k in reversed(f))]
        boundary=list(range(n))+[j*n+n-1 for j in range(1,len(rows))]+list(range(N-2,N-n-1,-1))+[j*n for j in range(len(rows)-2,0,-1)]
        for i,k in enumerate(boundary):
            l=boundary[(i+1)%len(boundary)];faces.append((k,l,l+N,k+N))
        dest.add(front+[(x,y-.040,z) for x,y,z in front],faces,"CitadelRecess",True)
        for col in (0,n-1):dest.tube([r[col] for r in rows],.029,"CitadelTrim",7)
    cape(low,rows[:4]);cape(mid,rows[3:])
    mid.circle((-.14,-.314,2.86),.092,.021,"Bronze",(0,1,0),20)
    # The two monuments have different readable gestures. Stone hands and
    # cuffs keep them recognisable at a distance without disconnected fingers.
    if variant==0:
        points=[(-.40,-.01,2.94),(-.61,-.11,2.73),(-.78,-.25,2.87),(-.79,-.28,3.12)]
        other=[(.28,-.01,2.91),(.50,-.05,2.73),(.43,-.34,2.55),(.18,-.40,2.58)]
        hand=Vector(points[-1]);staff=hand+Vector((-.035,0,.025));tip=staff+Vector((-.07,.04,.75))
        mid.tube([(staff.x+.15,staff.y+.16,1.14),(staff.x,staff.y,staff.z),(tip.x,tip.y,tip.z-.22)],.062,"CitadelRecess",10)
        # The raised armillary belongs to the upper stage.
        top.circle(tip,.34,.048,"Bronze",(0,1,0),28)
        top.circle(tip,.32,.032,"Patina",(.68,.30,.52),24)
        top.circle(tip,.25,.026,"Bronze",(1,.05,.30),24)
        top.gem((tip.x,tip.y,tip.z-.18),.105,.36,"AstralCrystal",n=5)
    else:
        points=[(-.40,0,2.94),(-.60,-.08,2.77),(-.80,-.31,3.15),(-.83,-.34,3.30)]
        other=[(.28,0,2.93),(.49,-.03,2.70),(.38,-.29,2.46),(.06,-.40,2.45)]
        hand=Vector(points[-1]);top.gem((hand.x,hand.y-.035,hand.z+.10),.16,.48,"AstralCrystal",n=5)
        top.circle((hand.x,hand.y,hand.z+.15),.23,.019,"Bronze",(0,0,1),20)
    for pts in (points,other):
        sleeve(mid,pts,[.205,.225,.18,.13],"CitadelAshlar")
        end=Vector(pts[-1]);prev=Vector(pts[-2]);dir=(end-prev).normalized()
        sleeve(mid,[tuple(end-dir*.09),tuple(end+dir*.035)],[.164,.146],"CitadelTrim",16)
        mid.sphere(tuple(end+dir*.085),(.13,.10,.14),"CitadelTrim",14,9)
        # Curved thumb and fingers cut as subtle raised ridges in the sculpt.
        for k in range(3):
            q=end+dir*.17+Vector(((k-1)*.045,-.075,0))
            mid.tube([tuple(q-dir*.065),tuple(q),tuple(q+Vector((0,.040,.025)))],[.019,.020,.012],"CitadelTrim",6)
    # The head reuses the original project's sculpted wizard head, transformed
    # into a stone guardian with a raised face and swept hat tip.
    matmap={"Skin":"CitadelTrim","Hair":"CitadelAshlar","TeamCloth":"CitadelAshlar","TeamTrim":"CitadelTrim","Leather":"CitadelRecess","Eye":"CitadelRecess","Sclera":"CitadelTrim","Rune":"CitadelTrim","Bronze":"CitadelRecess"}
    center=Vector((-.15,-.015,3.00))
    rotation=Euler((-.06,-.09, -.23 if variant==0 else .34),"XYZ").to_matrix().to_4x4()
    xf=Matrix.Translation(center)@rotation@Matrix.Diagonal((1.33,1.33,1.33,1))
    append_part(top,wizard_head(),xf,matmap)
    append_part(top,wizard_hat_tip(),xf@Matrix.Translation(Vector((0,0,.49))),matmap)
    return gs

def terrain_mass(m,rng,profile,n=28):
    """Closed, faulted strata. Each level has independent horizontal
    extent and center, so the result is a fractured piece of terrain,
    rather than a radial cone with a castle stuck on its top."""
    shape=[rng.uniform(.86,1.13) for _ in range(n)]
    phase=rng.uniform(-.22,.22);rings=[]
    for j,(z,rx,ry,cx,cy) in enumerate(profile):
        row=[]
        for k in range(n):
            a=k*tau/n+phase;h=shape[k]*(1+.065*sin(k*1.48+j*.51))
            wobble=0 if j==len(profile)-1 else rng.uniform(-.30,.30)
            row.append((cx+cos(a)*rx*h,cy+sin(a)*ry*h,z+wobble))
        rings.append(row)
    start=len(m.f);m.rows(rings,"LibraryRockSurface")
    for j in range(len(rings)-1):
        for k in range(n):
            # Two mineral beds and interspersed fracture faces, no stripes
            # painted in screen space. The narrow ledges have real thickness.
            m.m[start+j*n+k]="Slate" if j in (0,2) or (j+k)%8==0 else "LibraryRockSurface"

def hanging_stratum(m,rng,x,y,w,d,depth,slant):
    # Irregular vertical fracture slab, offset at its bottom. Some are broad
    # enough to interrupt the underside silhouette; none have zero-area tips.
    n=9;phase=rng.uniform(0,tau);rnd=[rng.uniform(.73,1.20) for _ in range(n)]
    rings=[]
    for z,scale,dx in [(-depth,.075,slant),(-depth*.84,.40,slant*.83),(-depth*.54,.68,slant*.56),
                       (-2.4,1.0,0),(-.55,.86,0)]:
        rings.append([(x+dx+cos(phase+tau*k/n)*w*scale*rnd[k],
                       y+sin(phase+tau*k/n)*d*scale*rnd[k],z+rng.uniform(-.13,.13)) for k in range(n)])
    m.rows(rings,"LibraryRockSurface" if rng.random()>.3 else "Slate")

def ruined_pier(m,x,y,h,width=.55):
    m.profile((x,y,0),[(.36,width*1.18),(.56,width*1.23),(.78,width*.92),
        (.98,width*.80),(h-.46,width*.70),(h-.34,width*1.05),(h-.14,width*1.08),(h,width*.94)],
        "CitadelAshlar",8,pi/8)
    m.profile((x,y,0),[(h-.36,width*1.06),(h-.25,width*1.08)],"CitadelTrim",8,pi/8)

def distant_arch(m,cx,y,spring,inner,thick,depth=.76,broken=False):
    for k in range(13):
        if broken and k in (5,6,7,8):continue
        a0=k*pi/13+.012;a1=(k+1)*pi/13-.012;outer=inner+thick+(.08 if k==6 else 0)
        pts=[(cx+cos(a0)*inner,spring+sin(a0)*inner),
             (cx+cos(a0)*outer,spring+sin(a0)*outer),
             (cx+cos(a1)*outer,spring+sin(a1)*outer),
             (cx+cos(a1)*inner,spring+sin(a1)*inner)]
        # Negative Y-facing carved voussoirs; the masonry has volume.
        panel_prism(m,-pi/2,-y+depth*.5,pts,depth,"CitadelTrim" if k in (0,6,12) else "CitadelAshlar")

def ruin_tower(m,rng,x,y,r,h):
    m.profile((x,y,0),[(.32,r*1.16),(.58,r*1.23),(.78,r*1.02),(.98,r*.97),
        (h-.64,r*.89),(h-.48,r*1.04),(h-.28,r*1.10),(h,r*.98)],"CitadelAshlar",12,pi/12)
    m.profile((x,y,0),[(.57,r*1.22),(.69,r*1.16)],"CitadelTrim",12,pi/12)
    m.profile((x,y,0),[(h-.46,r*1.07),(h-.28,r*1.12)],"CitadelTrim",12,pi/12)
    for i in range(6):
        a=tau*i/6;px=x+cos(a)*r*.87;py=y+sin(a)*r*.87
        if rng.random()<.24:continue
        m.block((px,py,h+.20),(.46,.47,.45),"CitadelTrim",.06,angle=a+pi/2)
    # Recessed-looking mineral panels at the four principal faces.
    for i in range(4):
        a=pi*.5*i;px=x+cos(a)*r*.94;py=y+sin(a)*r*.94
        m.block((px,py,h*.55),(.60,.11,h*.42),"CitadelRecess",.04,angle=a+pi/2)
        m.block((px+cos(a)*.07,py+sin(a)*.07,h*.79),(.76,.20,.22),"CitadelTrim",.03,angle=a+pi/2)

def island(variant):
    rng=random.Random(258+variant*93);m=Mesh("Distant district • ruin and faulted terrain")
    # Concept silhouettes: a broad observatory district, a fractured
    # aqueduct shelf and a ruined bastion. Distinct profiles deliberately
    # avoid the same downward-pointing cone.
    if variant==0:
        rx,ry=7.3,5.0
        profile=[(-10.4,1.15,.77,-2.25,.33),(-8.1,2.4,1.75,-1.55,.24),(-6.6,4.4,3.1,-.85,.15),
                 (-5.8,5.0,3.7,-.56,.08),(-3.4,6.1,4.4,-.40,0),(-2.85,7.1,4.8,-.20,0),
                 (-1.55,7.0,4.73,0,0),(-.55,7.45,5.15,0,0),(0,rx,ry,0,0)]
    elif variant==1:
        rx,ry=10.05,4.25
        profile=[(-7.95,1.45,.72,3.4,-.5),(-6.5,3.8,1.55,2.25,-.15),(-5.8,6.3,2.45,1.3,0),
                 (-4.15,8.15,3.0,.44,0),(-3.6,8.9,3.55,.15,0),(-2.1,9.38,3.78,0,0),
                 (-1.55,10.05,4.14,0,0),(-.48,10.2,4.33,0,0),(0,rx,ry,0,0)]
    else:
        rx,ry=6.85,5.75
        profile=[(-12.0,1.25,.95,1.9,1.55),(-9.2,2.6,2.05,1.30,1.05),(-8.3,3.4,3.38,1.0,.7),
                 (-6.0,4.45,4.2,.68,.48),(-4.9,5.8,4.5,.3,.16),(-2.65,6.5,5.0,.1,.1),
                 (-1.6,6.7,5.4,0,0),(-.52,7.1,5.86,0,0),(0,rx,ry,0,0)]
    terrain_mass(m,rng,profile)
    # A shattered mass of sedimentary projections, not repeated round peaks.
    for k in range(12):
        a=(k+.20)*tau/12;rad=rng.uniform(.54,.82)
        x=cos(a)*rx*rad;y=sin(a)*ry*rad
        depth=rng.uniform(5.2,10.8) if variant!=1 else rng.uniform(4.2,8.8)
        if k in (2+variant,7):depth+=1.55
        hanging_stratum(m,rng,x,y,rng.uniform(.92,1.95),rng.uniform(.55,1.32),depth,rng.uniform(-1.4,1.2))
    # The old city rests on a true masonry shelf, with a weathered retaining
    # course, missing parapet blocks, and localized roots.
    m.profile((0,0,0),[(0,rx*.85),(.15,rx*.88),(.36,rx*.86)],"CitadelAshlar",28,ell=(1,ry/rx),ridge=.04)
    for k in range(20):
        a=k*tau/20;pos=(cos(a)*rx*.77,sin(a)*ry*.77,.57)
        if (k+variant)%5==1:continue
        m.block(pos,(rng.uniform(.70,1.28),.62,rng.uniform(.36,.70)),rng.choice(ASH),.061,angle=a+pi/2)
        if k%4==0:
            x,y,z=pos
            m.block((x*.99,y*.99,-.42),(.72,.82,1.24),"CitadelRecess",.075,angle=a+pi/2)
    if variant==0:
        # Circular astronomical district with two lower ruined galleries
        # flanking its small surviving tower.
        ruin_tower(m,rng,-.65,.35,1.60,5.05)
        m.profile((-.65,.35,0),[(5.06,1.43),(5.28,1.58),(5.54,1.20),(5.92,.62),(6.02,.24)],"Patina",16)
        m.circle((-.65,.35,6.46),.96,.087,"Bronze",(0,1,.19),24)
        m.gem((-.65,.35,5.87),.25,1.00,"AstralCrystal",n=5)
        for sign in (-1,1):
            for x in (sign*2.65,sign*4.90):ruined_pier(m,x,-1.70,3.0,.44)
            distant_arch(m,sign*3.77,-1.70,2.70,1.10,.34,.67,broken=sign==1)
            m.block((sign*3.77,1.91,.68),(2.30,1.24,.60),"CitadelRecess",.075)
    elif variant==1:
        # A long, irregular aqueduct fragment with two intact bays and a
        # missing center of a third, on the surviving stone retaining shelf.
        for x in (-6.4,-2.1,2.2,6.5):
            ruined_pier(m,x,-.35,3.85,.62)
        for j,cx in enumerate((-4.25,.05,4.35)):
            distant_arch(m,cx,-.35,3.57,1.86,.43,.86,broken=j==2)
        for x in (-4.25,.05):
            m.block((x,-.35,6.00),(4.0,.96,.39),"CitadelTrim",.057)
            m.block((x,-.35,6.43),(3.85,.66,.45),"CitadelRecess",.065)
        for x in (-7.35,7.62):
            m.block((x,1.15,1.15),(1.18,1.3,1.8),"CitadelAshlar",.08)
        # Paved channels terminate abruptly at the fractured edge.
        m.block((0,1.80,.48),(14.9,1.48,.35),"CitadelTrim",.047)
    else:
        # Bastion silhouette: stepped curtain wall, open gate and one
        # higher surviving turret. The broken outer wall reveals its core.
        ruin_tower(m,rng,-3.75,1.1,1.26,5.85)
        ruin_tower(m,rng,3.6,1.4,1.12,3.56)
        for x,h in [(-4.45,3.1),(-2.9,2.8),(-1.4,2.35),(1.4,2.5),(3.05,3.12),(4.75,2.15)]:
            m.block((x,2.9,.48+h*.5),(1.53,1.09,h),"CitadelAshlar",.07)
            m.block((x,2.9,.5+h),(1.57,1.19,.24),"CitadelTrim",.04)
        for x in (-2.32,2.32):ruined_pier(m,x,-2.1,3.62,.57)
        distant_arch(m,0,-2.1,3.28,2.0,.47,.97)
        m.gem((0,-2.61,5.6),.17,.43,"AstralCrystal",n=4)
    # Sparse, rock-embedded roots and small displaced masonry.
    for i in range(8):
        a=i*tau/8+.13;x=cos(a)*rx*.78;y=sin(a)*ry*.78;h=rng.uniform(2.1,4.65)
        m.tube([(x,y,-.12),(x*.97,y*.95,-1.34),(x*.85,y*.79,-h*.72),(x*.64,y*.60,-h)],
            [.19,.13,.065,.022],"Wood",7,False,False)
    return {"Rock and distant architecture":m}

def cliff_strata(glyph=False):
    rng=random.Random(1147 if glyph else 1146);m=Mesh("Layered Citadel escarpment")
    n=19;shape=[rng.uniform(.87,1.13) for _ in range(n)]
    rings=[]
    for j,(z,rx,ry) in enumerate([(-8.6,.70,.62),(-7.2,2.10,.92),(-5.1,3.02,1.40),(-3.2,3.62,1.73),(-1.35,3.93,2.06),(-.46,4.13,2.16),(0,4.08,2.10)]):
        row=[]
        for k in range(n):
            a=k*tau/n;r=shape[k]*(1+.04*sin(k*1.7+j*.6))
            row.append((cos(a)*rx*r,sin(a)*ry*r,z+rng.uniform(-.22,.25)*(j!=6)))
        rings.append(row)
    start=len(m.f);m.rows(rings,"LibraryRockSurface")
    for i in range(start,len(m.f)-2):
        layer=(i-start)//n
        if layer==4 or layer==5:m.m[i]="CitadelRecess"
    # Lower rock spurs with independent taper; every upper ring is embedded
    # in the body. Continuous dark mineral family avoids the old patchwork.
    for k in range(7):
        x=(k-3)*1.03+rng.uniform(-.18,.18);y=rng.uniform(-.92,.82)
        h=rng.uniform(4.8,7.5);r=rng.uniform(.58,.94)
        m.profile((x,y,0),[(-h-.8,.06),(-h*.85,r*.29),(-h*.60,r*.68),(-2.1,r),(-.72,r*.90)],"LibraryRockSurface",7,rng.uniform(0,pi),ell=(1,.86),ridge=.19)
    # Broken upper masonry course and rock shelf; not an exposed flat triangle.
    for k in range(7):
        x=(k-3)*1.13
        for j in range(2):
            z=-1.02+j*.45
            m.block((x,-1.73+.10*cos(k),z),(1.06,.58,.40),"CitadelAshlar" if (k+j)%4 else "CitadelRecess",.09,angle=.04*sin(k+j))
    # Strong roots descend along the actual outside rock face and fork into
    # strata. A few attached root tendrils replace open, stretched scan shells.
    for k in range(4):
        x=(k-1.5)*1.58+rng.uniform(-.23,.23);z0=-.20
        path=[(x,-1.86,z0),(x-.12,-1.98,-.88),(x+.17,-1.86,-1.86),(x+.26,-1.72,-2.90),(x-.11,-1.49,-4.10),(x+.16,-1.10,-5.00)]
        m.tube(path,[.145,.122,.096,.070,.039,.012],"Wood",8)
        m.tube([path[2],(x+.55,-1.77,-2.30),(x+.74,-1.62,-3.15)],[.065,.048,.018],"Wood",7)
    if glyph:
        # Faceted monolith set into the cliff surface. The luminous mark is a
        # shallow physical inlay on its front plane, not a floating billboard.
        a=-pi/2;r=2.12;z=-2.76
        pts=[(-.69,z-1.28),(.08,z-1.56),(.68,z-.96),(.71,z+.72),(.22,z+1.14),(-.54,z+.92)]
        panel_prism(m,a,r,pts,.80,"LibraryRockSurface")
        q=r+.025
        def line(points,t=.032):m.tube([radial(q,a,x,y) for x,y in points],t,"CitadelInlayRune",6)
        line([(0,z+1.03),(.34,z+.32),(0,z-.37),(-.34,z+.32),(0,z+1.03)])
        line([(0,z-.37),(0,z-1.20)],.027)
        line([(-.20,z-.65),(0,z-.94),(.20,z-.65)],.022)
        line([(-.42,z+.31),(.42,z+.31)],.022)
    return {"Rock foundation and roots":m}

def _citadel_mats():
    mats=make_materials()
    for key,src in [("CitadelAshlar","Sandstone"),("CitadelTrim","StoneLight"),("CitadelRecess","StoneDark"),("ObservatoryPanel","Bronze"),("AstralCrystal","Crystal"),("FamiliarSkin","Patina"),("FamiliarSkinLight","Patina"),("FamiliarIvory","StoneLight"),("MineralSkin","Patina"),("MineralSkinLight","Patina"),("MineralIvory","StoneLight"),("MineralTeamWool","TeamCloth"),("MineralBinding","TeamTrim"),("LibraryRockSurface","Slate"),("CitadelInlayRune","Rune")]:
        mats[key]=mats[src].copy();mats[key].name=key
    return mats

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);data=[]
    # Column uses authored Block_* children for elemental breakaway.
    aliases={"CitadelAshlar":"Sandstone","CitadelTrim":"StoneLight","CitadelRecess":"StoneDark","AstralCrystal":"Crystal"}
    col=column()
    row=export_staged(col,out/"hero_column.fbx",material_aliases=aliases,budget=7000)
    data.append(row);print("CITADEL MONUMENT BLOCKS",row["output"],row["blocks"],row["triangles"],flush=True)
    jobs=[("hero_buttress",buttress,18000),("hero_guardian_astrolabe",lambda:guardian(0),14000),("hero_guardian_crystal",lambda:guardian(1),14000),("citadel_cliff_strata",lambda:cliff_strata(False),6000),("citadel_cliff_glyph",lambda:cliff_strata(True),6500)]
    jobs += [(f"citadel_far_monument_{i+1}",lambda i=i:island(i),14000) for i in range(3)]
    for name,fn,budget in jobs:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=_citadel_mats()
        groups=fn()
        for m in groups.values():
            ob=m.obj(mats)
        before=stats();dest=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(dest),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest))
        after=stats()
        if after["triangles"]>budget or after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"]:raise ValueError((name,after))
        assert before["triangles"]==after["triangles"]
        data.append({"output":dest.name,"groups":list(groups),"triangles":after["triangles"],"uv":after["uv"],"normals_finite":after["normals_finite"],"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("CITADEL MONUMENT PASS",name,after["triangles"],flush=True)
    Path(report).write_text(json.dumps(data,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
