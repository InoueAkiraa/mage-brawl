using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>JSON companion to factory FBX (destruction.manifest.v1).</summary>
    [Serializable] public sealed class DestructibleManifest {
        public int schema_version=1;
        public string schema="destruction.manifest.v1";
        public string generator;
        public int generator_version;
        public string input_hash;
        public ManifestParams @params;
        public List<ManifestChunk> chunks=new List<ManifestChunk>();
        public List<ManifestBond> bonds=new List<ManifestBond>();
        public List<string> anchors=new List<string>();
        public List<string> materials=new List<string>();

        [Serializable] public sealed class ManifestParams {
            public string type;public int seed;public float width,height,thickness;public string profile;
        }
        [Serializable] public sealed class ManifestChunk {
            public string id,name,role,material,parent;
            public bool structural,anchored,expanded,shell;
            public int level;
            public float strength,density;
            public float[] center,size;
        }
        [Serializable] public sealed class ManifestBond {
            public string a,b,kind;public float strength,area;
        }

        public static bool TryParse(string json,out DestructibleManifest manifest){
            manifest=null;
            if(string.IsNullOrEmpty(json))return false;
            try{manifest=JsonUtility.FromJson<DestructibleManifest>(Wrap(json));return manifest!=null&&manifest.chunks!=null;}
            catch{return false;}
        }

        // Unity JsonUtility needs root object; factory JSON already is one.
        static string Wrap(string json)=>json;
    }
}
