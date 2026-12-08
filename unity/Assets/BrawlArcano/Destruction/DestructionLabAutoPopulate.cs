using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// When the laboratory scene has no pre-placed DestructibleBuilding children,
    /// spawn a minimal A–M harness from primitives (no Editor menu / FBX import required).
    /// DestructionLabBuilder still creates the rich FBX scene when a licensed Editor is available.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DestructionLabAutoPopulate : MonoBehaviour {
        [SerializeField] bool populateIfEmpty=true;

        void Awake(){
            if(!populateIfEmpty)return;
            if(FindObjectsByType<DestructibleBuilding>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Length>0)return;
            BuildMinimalHarness();
            var lab=GetComponent<DestructionLaboratory>()??gameObject.AddComponent<DestructionLaboratory>();
            _=lab;
        }

        public static void BuildMinimalHarness(){
            var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name="LabGround";
            ground.transform.position=Vector3.zero;
            ground.transform.localScale=new Vector3(3,1,3);
            Object.Destroy(ground.GetComponent<Collider>());

            PlaceWall("LabWall",new Vector3(-4,0,0),5,3);
            PlacePillar("LabPillar",new Vector3(2,0,0),6);
            PlaceTower("LabTower",new Vector3(6,0,3),4);
            PlaceWall("LabBridgeDeck",new Vector3(-2,0,6),6,2);

            if(!Camera.main){
                var camGo=new GameObject("LabCamera");
                var cam=camGo.AddComponent<Camera>();
                cam.tag="MainCamera";
                camGo.transform.position=new Vector3(0,7,-12);
                camGo.transform.rotation=Quaternion.Euler(28,0,0);
            }
            if(!Object.FindFirstObjectByType<Light>()){
                var lightGo=new GameObject("LabLight");
                var light=lightGo.AddComponent<Light>();
                light.type=LightType.Directional;
                light.color=new Color(1f,.95f,.88f);
                light.intensity=1.1f;
                lightGo.transform.rotation=Quaternion.Euler(50,-30,0);
            }
        }

        static void PlaceWall(string name,Vector3 pos,int cols,int rows){
            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
            var chunks=new Transform[cols*rows];
            int n=0;
            for(int row=0;row<rows;row++)
            for(int col=0;col<cols;col++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{n:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(col-(cols-1)*.5f,row+.5f,0);
                g.transform.localScale=new Vector3(.9f,.9f,.5f);
                chunks[n++]=g.transform;
            }
            building.BindChunks(chunks);
            root.AddComponent<DestructionDebugDraw>();
        }

        static void PlacePillar(string name,Vector3 pos,int height){
            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
            var chunks=new Transform[height];
            for(int i=0;i<height;i++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{i:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(0,i+.5f,0);
                chunks[i]=g.transform;
            }
            building.BindChunks(chunks);
            root.AddComponent<DestructionDebugDraw>();
        }

        static void PlaceTower(string name,Vector3 pos,int floors){
            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
            var list=new System.Collections.Generic.List<Transform>();
            int id=0;
            for(int y=0;y<floors;y++)
            for(int x=0;x<2;x++)
            for(int z=0;z<2;z++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{id:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(x-.5f,y+.5f,z-.5f);
                g.transform.localScale=new Vector3(.9f,.9f,.9f);
                list.Add(g.transform);
                id++;
            }
            building.BindChunks(list.ToArray());
            root.AddComponent<DestructionDebugDraw>();
        }
    }
}
