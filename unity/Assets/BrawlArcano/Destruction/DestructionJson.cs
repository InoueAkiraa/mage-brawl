using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// JsonUtility helpers: Unity cannot deserialize JSON number arrays into float[] nor List&lt;T&gt;.
    /// Factory manifests / runtime plans use center/size as [x,y,z] — rewrite to {x,y,z} objects first.
    /// </summary>
    public static class DestructionJson {
        static readonly Regex Vec3Array=new Regex(
            "\"(center|size)\"\\s*:\\s*\\[\\s*([-+0-9.eE]+)\\s*,\\s*([-+0-9.eE]+)\\s*,\\s*([-+0-9.eE]+)\\s*\\]",
            RegexOptions.Compiled);

        [System.Serializable] public struct Vec3 {
            public float x,y,z;
            public float[] ToArray()=>new[]{x,y,z};
            public static Vec3 FromArray(float[] a){
                if(a==null||a.Length<3)return default;
                return new Vec3{x=a[0],y=a[1],z=a[2]};
            }
        }

        public static string NormalizeVec3Arrays(string json){
            if(string.IsNullOrEmpty(json))return json;
            return Vec3Array.Replace(json,m=>{
                string key=m.Groups[1].Value;
                string x=m.Groups[2].Value,y=m.Groups[3].Value,z=m.Groups[4].Value;
                return $"\"{key}\":{{\"x\":{x},\"y\":{y},\"z\":{z}}}";
            });
        }

        public static T FromJson<T>(string json){
            return JsonUtility.FromJson<T>(NormalizeVec3Arrays(json));
        }

        public static bool TryParseFloat(string s,out float v)=>
            float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out v);
    }
}
