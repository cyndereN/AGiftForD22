using UnityEngine;

namespace D22
{
    // Local coordinates keep the same samples attached to every moving instance.
    [PreferBinarySerialization]
    public sealed class D22CloudData : ScriptableObject
    {
        public string rendererName;
        public Vector3[] points;
        public Color32[] normalsAndSeeds;
        public float spacing;

        public Mesh BuildMesh()
        {
            // One billboard per sample. SV_VertexID selects the four corners in the shader.
            int n = points.Length;
            var verts = new Vector3[n*4];
            var colors = new Color32[n*4];
            var indices = new int[n*6];
            for (int i=0;i<n;i++)
            {
                int v=i*4, t=i*6;
                for (int j=0;j<4;j++) { verts[v+j]=points[i]; colors[v+j]=normalsAndSeeds[i]; }
                indices[t]=v; indices[t+1]=v+1; indices[t+2]=v+2;
                indices[t+3]=v+2; indices[t+4]=v+1; indices[t+5]=v+3;
            }
            var mesh = new Mesh { name = name + " · samples" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            var bounds=mesh.bounds;
            bounds.Expand(bounds.size.magnitude*.25f);
            mesh.bounds=bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
