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

        [Serializable] sealed class ManifestDto {
            public int schema_version=1;
            public string schema;
            public string generator;
            public int generator_version;
            public string input_hash;
            public ManifestParams @params;
            public ChunkDto[] chunks;
            public BondDto[] bonds;
            public string[] anchors;
            public string[] materials;
        }
        [Serializable] sealed class ChunkDto {
            public string id,name,role,material,parent;
            public bool structural,anchored,expanded,shell;
            public int level;
            public float strength,density;
            public DestructionJson.Vec3 center,size;
        }
        [Serializable] sealed class BondDto {
            public string a,b,kind;public float strength,area;
        }

        public static bool TryParse(string json,out DestructibleManifest manifest){
            manifest=null;
            if(string.IsNullOrEmpty(json))return false;
            try{
                // JsonUtility bool defaults to false when the key is omitted — inject true so
                // legacy ashlar without `structural` still binds; explicit false stays false.
                json=DestructionJson.DefaultMissingStructuralTrue(json);
                var dto=DestructionJson.FromJson<ManifestDto>(json);
                if(dto==null||dto.chunks==null||dto.chunks.Length==0)return false;
                manifest=new DestructibleManifest{
                    schema_version=dto.schema_version,
                    schema=string.IsNullOrEmpty(dto.schema)?"destruction.manifest.v1":dto.schema,
                    generator=dto.generator,
                    generator_version=dto.generator_version,
                    input_hash=dto.input_hash,
                    @params=dto.@params,
                };
                for(int i=0;i<dto.chunks.Length;i++){
                    var c=dto.chunks[i];
                    if(c==null)continue;
                    manifest.chunks.Add(new ManifestChunk{
                        id=c.id,name=c.name,role=c.role,material=c.material,parent=c.parent,
                        structural=c.structural,anchored=c.anchored,expanded=c.expanded,shell=c.shell,
                        level=c.level,strength=c.strength,density=c.density,
                        center=c.center.ToArray(),size=c.size.ToArray()
                    });
                }
                if(dto.bonds!=null){
                    for(int i=0;i<dto.bonds.Length;i++){
                        var b=dto.bonds[i];
                        if(b==null)continue;
                        manifest.bonds.Add(new ManifestBond{a=b.a,b=b.b,kind=b.kind,strength=b.strength,area=b.area});
                    }
                }
                if(dto.anchors!=null)manifest.anchors.AddRange(dto.anchors);
                if(dto.materials!=null)manifest.materials.AddRange(dto.materials);
                return manifest.chunks.Count>0;
            }catch{
                return false;
            }
        }
    }
}
