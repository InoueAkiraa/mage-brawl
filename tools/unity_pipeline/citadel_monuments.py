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

def island(variant):
    rng=random.Random(258+variant*93);m=Mesh("Distant monumental island")
    n=31;rr=6.5+variant*1.3
    # Three-dimensional cliff profile: broad cap, fractured stratum,
    # tapering irregular hanging rock; closed, not a flat billboard.
    angular=[rng.uniform(.82,1.15) for _ in range(n)]
    rings=[]
    for j,(z,r) in enumerate([(-13.1,.58),(-11.2,1.64),(-8.5,3.15),(-5.8,4.68),(-2.5,6.0),(-.6,rr*.97),(0,rr)]):
        row=[]
        for k in range(n):
            a=k*tau/n
            radius=min(rr,r)*angular[k]*(1+.045*sin(k*1.7+j*.5))
            row.append((cos(a)*radius,sin(a)*radius*.76,z+rng.uniform(-.40,.36)*(j!=6)))
        rings.append(row)
    start=len(m.f);m.rows(rings,"Slate")
    for i in range(start,len(m.f)-2):
        layer=(i-start)//n
        m.m[i]="CitadelRecess" if layer>=4 else "Slate"
    # Angular hanging buttresses and splintered strata interrupt the core
    # silhouette: separate masses grow out of the rock, rather than a single cone.
    for k in range(9):
        a=(k+.24)*tau/9;d=rr*rng.uniform(.37,.68);x,y,_=radial(d,a,0,0);y*=.76
        width=rng.uniform(.8,1.65);depth=rng.uniform(4.6,10.8)
        m.profile((x,y,0),[(-depth,.07),(-depth*.78,width*.36),(-depth*.48,width*.81),(-2.3,width),(-.8,width*.82)],"Slate" if k%3 else "CitadelRecess",7,a,ridge=.18)
    # Stone cap, paved terrace and rubble parapet. Different silhouettes
    # alternate ruined towers, colonnades and orphaned arch.
    m.profile((0,0,0),[(0,rr*.84),(.18,rr*.86),(.40,rr*.82)],"CitadelAshlar",20,ell=(1,.76),ridge=.055)
    for k in range(18):
        a=k*tau/18;pos=radial(rr*.72,a,0,.65)
        if (k+variant)%4==1:continue
        m.block((pos[0],pos[1]*.74,pos[2]),(rng.uniform(.78,1.50),.51,.70),rng.choice(ASH),.07,angle=a+pi/2)
    for k in range(8):
        a=k*tau/8+.17;x,y,_=radial(rr*.66,a,0,0)
        if (k+2*variant)%5==2:continue
        h=rng.uniform(2.5,5.5)
        m.profile((x,y*.70,0),[(.42,.54),(.68,.62),(.91,.47),(h-.45,.39),(h-.32,.52),(h,.60)],"CitadelAshlar",8,pi/8)
        m.profile((x,y*.70,0),[(h-.30,.57),(h-.19,.61)],"Bronze",8)
        if k%3==0:m.gem((x,y*.70,h),.13,.37,"AstralCrystal",n=4)
    if variant==0 or variant==2:
        x=-.55 if variant==0 else rr*.23;d=1.45;h=5.6 if variant==0 else 4.6
        for z,w,th,mat in [(.65,3.1,.45,"CitadelRecess"),(1.16,2.73,.30,"CitadelTrim"),(2.5,2.42,2.4,"CitadelAshlar"),(h-.46,2.9,.67,"CitadelTrim")]:
            m.block((x,.4,z),(w,2.28,th),mat,.11)
        m.profile((x,.4,0),[(h-.1,1.37),(h+.12,1.45),(h+.50,.99),(h+.88,.50),(h+1.1,.10)],"Patina",12)
        m.circle((x,.4,h+1.60),1.10,.075,"Bronze",(0,1,.22),28)
        m.gem((x,.4,h+.96),.26,1.1,"AstralCrystal",n=5)
    else:
        # Open vault: original geometry on a distant ruin, never a gameplay passage.
        for x in (-2.60,2.60):
            m.profile((x,-.3,0),[(.42,.66),(.70,.79),(.95,.62),(3.51,.55),(3.78,.78),(4,.76)],"CitadelTrim",10)
        for k in range(13):
            a0=k*pi/13+.015;a1=(k+1)*pi/13-.015
            pts=[(cos(a0)*2.6,3.65+sin(a0)*2.6),(cos(a0)*3.2,3.65+sin(a0)*3.2),(cos(a1)*3.2,3.65+sin(a1)*3.2),(cos(a1)*2.6,3.65+sin(a1)*2.6)]
            panel_prism(m,-pi/2,.92,pts,1.24,"CitadelAshlar")
    for i in range(9):
        a=i*tau/9+.13;x,y,_=radial(rr*.74,a,0,0)
        h=rng.uniform(2.2,5.4)
        m.tube([(x,y*.72,-.15),(x*.94,y*.69,-1.6),(x*.77,y*.55,-h*.80),(x*.59,y*.38,-h)],[.22,.16,.075,.025],"Wood",7)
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

def staff(with_hand=True):
    m=Mesh("Carved first-person astral staff")
    # Same grip and axis as the established familiar viewmodel. The shape,
    # hardware and actual luminous gemstone now follow the concept close-up.
    m.tube([(0,0,-.37),(.005,0,-.17),(-.008,0,.07),(.007,-.003,.27),(.004,-.006,.43),(0,0,.535)],[.036,.039,.035,.032,.028,.048],"Wood",16)
    m.profile((0,0,0),[(-.38,.034),(-.365,.051),(-.334,.048),(-.30,.036)],"Bronze",14)
    m.profile((0,0,0),[(-.145,.035),(-.12,.048),(.125,.045),(.16,.036)],"Leather",16)
    for j in range(7):m.circle((0,0,-.115+j*.037),.046,.0045,"Bronze",(0,0,1),14)
    for z,r in [(.175,.053),(.365,.049),(.485,.064)]:
        m.profile((0,0,0),[(z,.035),(z+.014,r),(z+.038,r+.002),(z+.052,.038)],"Bronze",16)
        m.profile((0,0,0),[(z+.018,r+.003),(z+.033,r+.003)],"Patina",16)
        # Tiny engraved copper studs give the bands readable scale.
        for k in range(6):
            a=k*tau/6
            m.sphere((cos(a)*(r+.002),sin(a)*(r+.002),z+.025),(.008,.008,.009),"Bronze",7,4)
    # Two asymmetric swept prongs are genuine solid bronze/wood curls.
    for sign in (-1,1):
        tip=.925 if sign<0 else .888
        pts=[(0,0,.509),(sign*.047,0,.537),(sign*.091,-.007,.565),(sign*.176,0,.617),(sign*.196,.007,.689),(sign*.182,.007,.773),(sign*.139,.001,.838),(sign*.076,-.007,tip-.018),(sign*.042,-.012,tip)]
        m.tube(pts,[.037,.046,.046,.041,.033,.028,.020,.011,.004],"Wood",16)
        m.tube([(x,y-.032,z) for x,y,z in pts],[.013,.018,.019,.017,.014,.011,.008,.0045,.0028],"Bronze",10)
        m.tube([(x,y+.024,z) for x,y,z in pts],[.010,.012,.013,.013,.012,.009,.006,.004,.0025],"Patina",8)
        # Raised scroll relief curling around each horn base.
        q=[]
        for k in range(24):
            a=pi*.4+k*tau/23*1.28;r=.044*(1-k/25)
            q.append((sign*(.066+cos(a)*r),-.049,.556+sin(a)*r))
        m.tube(q,[.0073*(1-k/48) for k in range(24)],"Bronze",7)
    m.profile((0,0,0),[(.541,.056),(.557,.071),(.579,.074),(.594,.058)],"Patina",16)
    m.circle((0,0,.593),.059,.010,"Bronze",(0,0,1),24)
    # A suspended, articulated astrolabe around a larger faceted crystal.
    # Each moving object is exported at its actual center of rotation.
    core=Mesh("StaffCore");core.gem((0,0,-.135),.090,.273,"AstralCrystal",pi/6,7)
    core.circle((0,0,-.078),.064,.007,"Bronze",(0,0,1),18)
    orbit_a=Mesh("StaffOrbitA");orbit_a.circle((0,0,0),.142,.011,"Bronze",(0,1,0),40)
    orbit_b=Mesh("StaffOrbitB");orbit_b.circle((0,0,0),.165,.008,"Patina",(.25,.65,.72),36)
    for j in range(8):
        a=j*tau/8;x=.142*cos(a);z=.142*sin(a)
        orbit_a.gem((x,-.005,z-.015),.015,.030,"AstralCrystal",pi/4,4)
        orbit_a.tube([(x,0,z),(.129*cos(a),0,.129*sin(a))],.007,"Bronze",5)
    for j in range(4):
        a=j*tau/4;orbit_b.sphere((.161*cos(a),.04*sin(a),.12*sin(a)),(.011,.011,.011),"Bronze",8,5)

    # One smaller gilded bead and low cloth tassel hang below the head,
    # preserving the right-hand silhouette while adding the reference's ornament.
    m.circle((.041,-.018,.444),.028,.007,"Bronze",(0,1,0),18)
    m.tube([(.055,-.028,.421),(.075,-.034,.383),(.084,-.039,.351)],[.008,.007,.006],"Leather",8)
    m.sphere((.084,-.039,.337),(.018,.017,.025),"Bronze",10,6)
    for k in range(7):
        x=.084+(k-3)*.006
        m.tube([(x,-.040,.317),(x+.008*sin(k),-.047,.272),(x+.013*sin(k*1.2),-.044,.220-random.Random(k+13).random()*.025)],[.007,.007,.003],"Cloth",7)
    if with_hand:
        # Faithful original three-finger familiar hand; no imported humanoid or
        # skin asset and no change to the existing locomotion rig.
        m.sphere((-.050,.006,.015),(.066,.046,.070),"MineralSkin",18,10)
        for k in range(3):
            z=-.051+k*.051
            m.tube([(-.068,.002,z),(-.042,-.043,z),(.024,-.039,z),(.042,.006,z)],[.023,.024,.021,.017],"MineralSkinLight",10)
            m.sphere((.033,-.035,z+.006),(.013,.012,.009),"MineralIvory",8,5)
        m.tube([(-.074,.034,-.012),(-.035,.066,.007),(.024,.05,.039)],[.025,.024,.019],"MineralSkin",10)
        m.tube([(-.070,.008,-.025),(-.112,.041,-.091),(-.178,.094,-.171)],[.052,.071,.093],"MineralTeamWool",14)
        m.tube([(-.103,.04,-.081),(-.113,.046,-.098)],[.074,.078],"MineralBinding",14)
    return {"Sceptre and hand" if with_hand else "World sceptre":m,"StaffCore":core,"StaffOrbitA":orbit_a,"StaffOrbitB":orbit_b}

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);data=[]
    jobs=[("hero_buttress",buttress,18000),("hero_guardian_astrolabe",lambda:guardian(0),14000),("hero_guardian_crystal",lambda:guardian(1),14000),("hero_staff_fp",staff,12500),("hero_staff_world",lambda:staff(False),11000),("citadel_cliff_strata",lambda:cliff_strata(False),6000),("citadel_cliff_glyph",lambda:cliff_strata(True),6500)]
    jobs += [(f"citadel_far_monument_{i+1}",lambda i=i:island(i),14000) for i in range(3)]
    for name,fn,budget in jobs:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
        for key,src in [("CitadelAshlar","Sandstone"),("CitadelTrim","StoneLight"),("CitadelRecess","StoneDark"),("ObservatoryPanel","Bronze"),("AstralCrystal","Crystal"),("FamiliarSkin","Patina"),("FamiliarSkinLight","Patina"),("FamiliarIvory","StoneLight"),("MineralSkin","Patina"),("MineralSkinLight","Patina"),("MineralIvory","StoneLight"),("MineralTeamWool","TeamCloth"),("MineralBinding","TeamTrim"),("LibraryRockSurface","Slate"),("CitadelInlayRune","Rune")]:
            mats[key]=mats[src].copy();mats[key].name=key
        groups=fn()
        for m in groups.values():
            ob=m.obj(mats)
            if name in ("hero_staff_fp","hero_staff_world"):
                for p in ob.data.polygons:
                    if ob.data.materials[p.material_index].name.startswith("Mineral"):
                        for li in p.loop_indices:ob.data.uv_layers.active.data[li].uv*=3.0
            if m.name in ("StaffCore","StaffOrbitA","StaffOrbitB"):ob.location.z=.717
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
