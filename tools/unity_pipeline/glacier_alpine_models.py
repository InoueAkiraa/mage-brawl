"""Real-elevation alpine massifs + original glacial seracs and icicle curtains.
Blender FBX roundtrip with source height, topology, vertex snow mask and UV tests.
"""
from pathlib import Path
import sys,math,random,json,bpy
from math import pi,tau,cos,sin,sqrt
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/'art_pipeline'))
from models import Mesh,make_materials
from convert_models import stats
def sample(values,n,x,y):
    x=max(0,min(n-1,x));y=max(0,min(n-1,y))
    i=int(x);j=int(y);u=x-i;v=y-j;i1=min(i+1,n-1);j1=min(j+1,n-1)
    return (values[j*n+i]*(1-u)+values[j*n+i1]*u)*(1-v)+(values[j1*n+i]*(1-u)+values[j1*n+i1]*u)*v
def massif(field,detail):
    n=field['size'];m=Mesh('SRTM relief '+field['region']);verts=[];snow=[]
    # North-up DEM, converted to Z-up mesh. No texture pasted on heightfield.
    for j in range(detail):
        for i in range(detail):
            x=i/(detail-1);y=j/(detail-1)
            h=sample(field['heights'],n,x*(n-1),y*(n-1))
            cov=sample(field['snow'],n,x*(n-1),y*(n-1))
            verts.append((2*x-1,1-2*y,h));snow.append(cov)
    faces=[]
    for j in range(detail-1):
        for i in range(detail-1):
            a=j*detail+i;b=a+1;c=a+detail;d=c+1
            if (i+j)%2:faces.extend([(a,d,b),(a,c,d)])
            else:faces.extend([(a,c,b),(b,c,d)])
    m.add(verts,faces,'GlacierAlpineRock',True)
    return {'SRTM terrain':m},snow
def serac(variant):
    rng=random.Random(62481+variant*193);m=Mesh('Closed glacier headwall');w=8.5;N=19
    xs=[-w*.5+i*w/(N-1)+rng.uniform(-.09,.09) for i in range(N)]
    crest=[]
    for i,x in enumerate(xs):
        end=(abs(x)/(w*.5))**2
        h=5.8+1.25*sin(i*.68+variant)+.96*cos(i*1.65+variant*.9)+rng.uniform(-.38,.38)-1.65*end
        crest.append(max(2.7,h))
    rows=[]
    for side in (-1,1):
        for k in range(7):
            t=k/6;pts=[]
            for i,x in enumerate(xs):
                # Alternating broad fractured columnar spines and grooves;
                # real front/back relief with a taper to jagged crest.
                fold=.26*sin(i*1.62+variant)+.17*cos(i*.58+variant)
                y=side*(1.20-.34*t+.48*fold)+.23*sin(i*.26+k*.48)
                xx=x+.11*sin(i*1.1+k*.7)+t*.21*sin(i*.52+variant)
                z=crest[i]*t+.105*sin(i*1.7+k*1.6)*sin(t*pi)
                pts.append((xx,y,z))
            rows.append(pts)
    v=[p for r in rows for p in r];faces=[];mats=[];smooth=[]
    def quad(a,b,c,d,mat,sm=False):
        faces.extend([(a,b,c),(a,c,d)]);mats.extend([mat,mat]);smooth.extend([sm,sm])
    for side in range(2):
        start=side*7*N
        for k in range(6):
            for i in range(N-1):
                a=start+k*N+i;b=a+1;c=a+N;d=c+1
                mat='GlacierDeepIce' if k==0 or (i+variant)%7==3 else 'GlacierFrostEdge' if k==5 and (i+variant)%3==0 else 'GlacierStratifiedIce'
                quad(a,b,d,c,mat)
    # Seal top, base and both ends. Top snow cap is its own solid layer.
    for k in (0,6):
        for i in range(N-1):
            a=k*N+i;b=a+1;c=7*N+a;d=c+1
            quad(a,b,d,c,'GlacierSnow' if k==6 else 'GlacierDeepIce')
    for i in (0,N-1):
        for k in range(6):
            a=k*N+i;b=a+N;c=7*N+a;d=c+N
            quad(a,b,d,c,'GlacierStratifiedIce')
    m.add(v,faces,'GlacierStratifiedIce')
    m.m[:]=mats;m.sm[:]=smooth
    # Broad isolated broken ice columns along the wall face, not uniformly
    # needle-like crystals. Their height and lean vary across the ridge.
    for i in range(9):
        x=-3.75+i*.94+rng.uniform(-.22,.22);y=-1.05+rng.uniform(-.25,.28)
        h=(crest[min(N-1,round((x+w*.5)/w*(N-1)))]+rng.uniform(-1.8,.72))*.95
        r=rng.uniform(.40,.79);n=7;rr=[]
        lean=rng.uniform(-.38,.38)
        for k,(t,scale) in enumerate([(0,1.12),(.25,1.03),(.56,.88),(.78,.82),(.93,.63),(1,.26)]):
            ring=[]
            for j in range(n):
                a=tau*j/n+.23*i
                rad=r*scale*(1+.10*sin(j*2.8+i)+rng.uniform(-.055,.055))
                ring.append((x+cos(a)*rad+t*lean,y+sin(a)*rad*.82+t*.09,t*h+.07*sin(j*2+i)*t))
            rr.append(ring)
        m.rows(rr,'GlacierStratifiedIce')
        # Asymmetric real snow mantle above the exposed pale ice.
        cap=rr[-2];cap2=rr[-1];snow=[]
        for k in range(3):
            t=k/2
            snow.append([(px*(1-t)+qx*t,py*(1-t)+qy*t,pz*(1-t)+qz*t+.055+.09*sin(t*pi)) for (px,py,pz),(qx,qy,qz) in zip(cap,cap2)])
        m.rows(snow,'GlacierSnow',smooth=True)
    # Draped snow lip following the true uneven crest.
    capfront=rows[6];capback=rows[-1];cv=[];cf=[]
    for j in range(3):
        t=j/2
        for i in range(N):
            a=capfront[i];b=capback[i]
            cv.append((a[0]*(1-t)+b[0]*t,a[1]*(1-t)+b[1]*t,
                       a[2]*(1-t)+b[2]*t+.10+.16*sin(t*pi)+.045*cos(i*2)))
    for j in range(2):
        for i in range(N-1):
            a=j*N+i;cf.append((a,a+1,a+N+1,a+N))
    m.add(cv,cf,'GlacierSnow',True)
    return {'Serac cliff':m}
def curtain(variant):
    rng=random.Random(723+variant*11);m=Mesh('Hanging fractured ice curtain')
    for j in range(11):
        x=(j-5)*.23+rng.uniform(-.07,.06);y=rng.uniform(-.22,.22);h=rng.uniform(.53,2.30)
        r=rng.uniform(.09,.21)
        m.profile((x,y,0),[(-h,.012),(-h*.76,r*.41),(-h*.38,r*.73),(-.07,r*1.1),(0,r*.89)],
                  'GlacierFrostEdge' if j%3 else 'GlacierStratifiedIce',6,.31*j,ridge=.15)
    m.profile((0,0,0),[(-.22,1.19),(-.11,1.32),(.02,1.26)],'GlacierSnow',18,ell=(1,.18),ridge=.08,smooth=True)
    return {'Hanging ice':m}
def apply_snow(ob,snow):
    me=ob.data;attribute=me.color_attributes.new(name='SnowCover',type='FLOAT_COLOR',domain='CORNER')
    for p in me.polygons:
        for li in p.loop_indices:
            s=snow[me.loops[li].vertex_index];attribute.data[li].color=(s,1-s,0,1)
    me.color_attributes.active_color=attribute
def main(out,report,fields):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);data=json.loads(Path(fields).read_text());rows=[]
    jobs=[]
    for i,field in enumerate(data):
        jobs.extend([(f'glacier_massif_{i+1}',field,97,None),(f'glacier_massif_low_{i+1}',field,49,None)])
    for i in range(3):jobs.append((f'glacier_serac_{i+1}',None,0,lambda i=i:serac(i)))
    for i in range(2):jobs.append((f'glacier_icicle_curtain_{i+1}',None,0,lambda i=i:curtain(i)))
    for name,field,detail,fn in jobs:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
        for key,src in [('GlacierAlpineRock','Slate'),('GlacierSnow','IceLight'),('GlacierStratifiedIce','Ice'),('GlacierDeepIce','Slate'),('GlacierFrostEdge','Crystal')]:
            mats[key]=mats[src].copy();mats[key].name=key
        if field:gs,snow=massif(field,detail)
        else:gs=fn();snow=None
        for m in gs.values():
            ob=m.obj(mats)
            if snow is not None:apply_snow(ob,snow)
        before=stats();dest=out/(name+'.fbx')
        bpy.ops.export_scene.fbx(filepath=str(dest),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest));after=stats()
        assert before['triangles']==after['triangles'] and after['uv'] and after['normals_finite'] and after['degenerate_triangles']==0,(name,after)
        row={'output':dest.name,'triangles':after['triangles'],'uv':after['uv'],'normals_finite':after['normals_finite'],'degenerate_triangles':0,'materials':after['materials'],'roundtrip':'pass'}
        if field:
            ob=next(o for o in bpy.context.scene.objects if o.type=='MESH');attr=ob.data.color_attributes.active_color
            assert attr is not None and len(attr.data)>0
            vals=[v.color[0] for v in attr.data]
            assert max(vals)-min(vals)>.25,(name,min(vals),max(vals))
            row.update({'region':field['region'],'source_base_m':field['base_m'],'source_peak_m':field['peak_m'],'snow_vertex_mean':round(sum(vals)/len(vals),4),'snow_vertex_mask':True,'grid':detail})
        rows.append(row);print('ALPINE MODEL PASS',name,after['triangles'],flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+'\n')
if __name__=='__main__':main(*sys.argv[sys.argv.index('--')+1:])
