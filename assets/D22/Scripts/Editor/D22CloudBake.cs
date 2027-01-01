using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace D22.Editor
{
    public static class D22CloudBake
    {
        const string Output = "Assets/D22/Art/Resources/D22Clouds";
        const string Stage = "Models/D22_StageProps.fbx";

        public static void Run()
        {
            try { Bake(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [MenuItem("D22/Game/Bake Sound Clouds")]
        public static void Bake()
        {
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh();
            Model("drink","RecordShopV3/Wine/Prefabs/MeshyBeerBottle.prefab",3200);
            Model("cricket","Props/Cricket/cricket.obj",2200);
            Model("scissors","Props/Whetstone/whetstone_on_wall.obj",5200);
            Model("pigeon","Props/Pigeon/tripo_convert_24c8a29c-a4ea-40f5-b13a-fda1d5340065.fbx",1000);
            Model("drums",Stage,15000,"Drum_kit");
            Model("guitar",Stage,4500,"Guitar_beside");
            var bass = D22EchoActor.BassMesh(false);
            try { Sample("bass",bass,"Bass",3600); }
            finally { UnityEngine.Object.DestroyImmediate(bass); }
            AssetDatabase.SaveAssets();
        }

        static void Model(string id,string path,int count,string prefix = "")
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/D22/Art/" + path);
            var filters = Array.FindAll(asset.GetComponentsInChildren<MeshFilter>(true),
                f => f.name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase));
            if (filters.Length != 1)
                throw new InvalidOperationException($"{path} / {prefix} matched {filters.Length} meshes");
            Sample(id,filters[0].sharedMesh,filters[0].name,count);
        }

        // Stratified area sampling avoids clustering on dense bevels and UV seams.
        // This editor-only API also reads imports with Read/Write disabled.
        static void Sample(string id,Mesh mesh,string rendererName,int count)
        {
            if (count > 16383) throw new ArgumentOutOfRangeException(nameof(count));
            using var source = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data = source[0];
            using var vertices = new NativeArray<Vector3>(data.vertexCount,Allocator.TempJob);
            data.GetVertices(vertices);
            var indices = new System.Collections.Generic.List<int>();
            for (int i=0;i<data.subMeshCount;i++)
            {
                var sub = data.GetSubMesh(i);
                if (sub.topology != MeshTopology.Triangles) continue;
                using var block = new NativeArray<int>(sub.indexCount,Allocator.TempJob);
                data.GetIndices(block,i,true);
                indices.AddRange(block);
            }
            var area = new double[indices.Count/3];
            double total = 0;
            for (int i=0;i<area.Length;i++)
            {
                Vector3 a=vertices[indices[3*i]];
                total += .5 * Vector3.Cross(vertices[indices[3*i+1]]-a,vertices[indices[3*i+2]]-a).magnitude;
                area[i]=total;
            }
            if (!(total>0)) throw new InvalidOperationException(id+" has no surface area");
            string path = $"{Output}/{id}.asset";
            var cloud = AssetDatabase.LoadAssetAtPath<D22CloudData>(path);
            bool create = !cloud;
            if (create) cloud = ScriptableObject.CreateInstance<D22CloudData>();
            cloud.rendererName = rendererName;
            cloud.points = new Vector3[count];
            cloud.normalsAndSeeds = new Color32[count];
            cloud.spacing = Mathf.Sqrt((float)(total/count));
            var rng = new System.Random(22);
            float Next() => (float)rng.NextDouble();
            int face = 0;
            for (int i=0;i<count;i++)
            {
                double at = total*(i+rng.NextDouble())/count;
                while (face<area.Length-1 && area[face]<=at) face++;
                int k=face*3;
                var a=vertices[indices[k]];
                var ab=vertices[indices[k+1]]-a;
                var ac=vertices[indices[k+2]]-a;
                float u=Next(), v=Next();
                if (u+v>1) { u=1-u; v=1-v; }
                cloud.points[i]=a+u*ab+v*ac;
                Vector3 n=Vector3.Cross(ab,ac);
                n=.5f*(n/Mathf.Max(n.magnitude,1e-25f)+Vector3.one);
                cloud.normalsAndSeeds[i]=new Color(n.x,n.y,n.z,Next());
            }
            if (create) AssetDatabase.CreateAsset(cloud,path);
            else EditorUtility.SetDirty(cloud);
            Debug.Log($"[CloudBake] {id} {rendererName} samples={count} spacing={cloud.spacing} bounds={mesh.bounds.size}");
        }
    }
}
