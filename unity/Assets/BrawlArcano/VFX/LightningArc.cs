using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.VFX {
    /// <summary>Jittered, branching lightning with a soft outer sheath and narrow
    /// incandescent core; endpoint locations are cosmetic and never do damage.</summary>
    public sealed class LightningArc:MonoBehaviour {
        LineRenderer[] glow,core;Vector3[][] nodes;Vector3 from,to;
        float width,interval,timer;int seed,count;Color tint;
        public void Configure(Material mat,Vector3 from,Vector3 to,Color color,float width,int branches=3,int segments=10,float duration=0){
            this.from=from;this.to=to;this.width=width;tint=color;
            count=1+Mathf.Clamp(branches,0,6);seed=Random.Range(1,10000);interval=.052f;
            glow=new LineRenderer[count];core=new LineRenderer[count];nodes=new Vector3[count][];
            for(int i=0;i<count;i++){
                nodes[i]=new Vector3[Mathf.Max(4,i==0?segments:segments/2+2)];
                float w=width*(i==0?1:.57f);
                glow[i]=Line("Electric corona",mat,w*2.6f,new Color(color.r*1.9f,color.g*1.9f,color.b*1.9f,.43f),nodes[i].Length);
                core[i]=Line("Hot lightning filament",mat,w,new Color(4.3f,4.05f,2.65f,.95f),nodes[i].Length);
            }
            Refresh();if(duration>0)Destroy(gameObject,duration);
        }
        LineRenderer Line(string name,Material mat,float w,Color c,int n){
            var g=new GameObject(name);g.transform.SetParent(transform,false);var l=g.AddComponent<LineRenderer>();
            l.sharedMaterial=mat;l.useWorldSpace=false;l.positionCount=n;l.startColor=l.endColor=c;l.widthMultiplier=w;
            l.widthCurve=AnimationCurve.Linear(0,1,1,.22f);l.numCapVertices=2;l.shadowCastingMode=ShadowCastingMode.Off;return l;
        }
        void Refresh(){
            if(nodes==null)return;
            var rng=new System.Random(seed++);var dir=(to-from).normalized;float dist=Vector3.Distance(from,to);var left=Vector3.Cross(dir,Vector3.up);
            if(left.sqrMagnitude<.02f)left=Vector3.right;left.Normalize();var up=Vector3.Cross(dir,left).normalized;
            for(int k=0;k<count;k++){
                var points=nodes[k];Vector3 a=from,b=to;
                if(k>0){int i=Mathf.Clamp((int)((.20f+k*.13f)*(nodes[0].Length-1)),1,nodes[0].Length-2);a=nodes[0][i];b=Vector3.Lerp(a,to,.40f)+left*dist*((float)rng.NextDouble()-.5f)*.56f+up*dist*((float)rng.NextDouble()-.5f)*.46f;}
                float amplitude=dist*(k==0?.065f:.045f);
                for(int i=0;i<points.Length;i++){
                    float t=i/(float)(points.Length-1),envelope=Mathf.Sin(t*Mathf.PI);
                    points[i]=Vector3.Lerp(a,b,t)+left*((float)rng.NextDouble()-.5f)*amplitude*2*envelope+up*((float)rng.NextDouble()-.5f)*amplitude*2*envelope;
                }
                glow[k].SetPositions(points);core[k].SetPositions(points);
            }
        }
        void Update(){timer+=Time.deltaTime;if(timer<interval)return;timer=0;Refresh();}
    }
}
