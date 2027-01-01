using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace D22
{
    // A pocket cassette recorder. The casing, grille, switches and printed
    // details share one mesh. Only the hubs, lamp and meter need to move.
    public sealed class D22Recorder : MonoBehaviour
    {
        readonly List<Mesh> meshes = new();
        Material finish;
        Transform left, right, meter, lamp;
        float lift, angle;
        static readonly Color Rubber = new(.012f,.017f,.018f);
        static readonly Color Steel = new(.23f,.265f,.257f);
        static readonly Color Silver = new(.64f,.65f,.57f);
        static readonly Color Cream = new(.93f,.81f,.55f);
        static readonly Color Red = new(.91f,.065f,.025f);
        static readonly Color Mint = new(.20f,.82f,.63f);

        public void Build()
        {
            finish = new Material(Shader.Find("D22/Echo"));
            finish.SetFloat("_HardSurface",1);
            var m = new Shell();
            // Coordinates are in millimetres, with the front towards the player.
            m.Box(0,0,0,94,159,28,7,Rubber);
            m.Box(0,0,2,93,157,5,7,Steel);
            m.Box(0,0,5,90,153,5,6,new Color(.044f,.06f,.059f));
            m.Box(0,74,8,76,3,3,1,Silver);
            m.Box(-49,20,-5,6,25,10,2,Steel);
            for (int i=0;i<6;i++) m.Box(-50,10+i*4,-4,5,1,2,0,Rubber);
            for (int i=0;i<4;i++)
                m.Box(-30+20*i,80,-5,17,i==3?12:9,12,2,i==3?Red:Steel);

            // Perforated speaker grille, metal fasteners and twin stripe.
            for (int i=0;i<8;i++)
                m.Box(-9,39+3.8f*i,6,50,2,1,1,Rubber);
            for (int i=0;i<2;i++)
            {
                m.Box(23+i*6,53,6,4,31,1,0,i==0?Red:Cream);
                for (int j=0;j<2;j++)
                {
                    float x = i==0?-39:39, y = j==0?-68:68;
                    m.Disc(x,y,6,2,Steel);
                    m.Box(x,y,6.5f,2.7f,.7f,.5f,0,Rubber);
                }
            }

            // Tape door, brown ribbon and spool apertures.
            m.Box(0,4,8,78,52,4,4,Steel);
            m.Box(0,4,9,75,49,1,3,Cream);
            m.Box(0,2,10,68,29,1,4,Rubber);
            m.Box(0,-7,11,47,1.5f,1,0,new Color(.43f,.19f,.054f));
            m.Box(-19,22,10,28,3,1,0,Red);
            for (int i=0;i<7;i++) m.Box(5+i*4,22,10,2,4,1,0,Rubber);
            m.Disc(-19,2,11,13,new Color(.105f,.063f,.047f));
            m.Disc(19,2,11,11,new Color(.105f,.063f,.047f));
            m.Box(0,-36,7,73,17,2,2,Rubber);
            for (int i=0;i<16;i++) m.Box(-17+i*3,-31,8,1,i%4==0?4:2,1,0,Steel);
            m.Disc(-28,-36,8,4,new Color(.22f,.019f,.012f));
            for (int i=0;i<4;i++) m.Box(-26+i*17,-58,9,14,14,4,1,i==3?Red:Steel);
            Attach("Cassette deck",m,Vector3.zero);

            for (int i=0;i<2;i++)
            {
                m.Disc(0,0,0,8,Silver);
                m.Disc(0,0,1,5.5f,Rubber);
                for (int j=0;j<6;j++)
                {
                    float a = j*Mathf.PI/3;
                    m.Disc(4.6f*Mathf.Cos(a),4.6f*Mathf.Sin(a),2,1.35f,Cream);
                }
                var hub = Attach("Hub",m,new Vector3(i==0?-19:19,2,-12));
                if (i==0) left = hub;
                else right = hub;
            }
            m.Box(24,0,0,48,4,1,0,Mint);
            meter = Attach("Level",m,new Vector3(-17,-38,-9));
            m.Disc(0,0,0,4,new Color(3,.08f,.026f));
            m.Disc(-.5f,.5f,1,2,new Color(4,.64f,.24f));
            lamp = Attach("REC",m,new Vector3(-28,-36,-9));
        }

        public void Pose(Camera cam, float progress, bool aiming, bool reduced)
        {
            bool running = progress > 0;
            lamp.gameObject.SetActive(running);
            lift = reduced ? 0 : Mathf.MoveTowards(lift, aiming ? 1 : 0,Time.deltaTime*4);
            float rise = Mathf.SmoothStep(0,.046f,lift);
            float distance = Mathf.Max(.14f,cam.nearClipPlane*2);
            var pos = cam.ViewportToWorldPoint(new Vector3(.84f,.096f+rise,distance));
            var forward = (pos - cam.transform.position).normalized;
            var rot = Quaternion.LookRotation(forward,cam.transform.up)*Quaternion.Euler(19,-9,11);
            transform.SetPositionAndRotation(pos,rot);
            float height = 2*distance*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
            transform.localScale = Vector3.one * (height*.00132f / Mathf.Max(1,cam.aspect/1.9f));
            if (running && !reduced) angle = Mathf.Repeat(angle+Time.deltaTime*137,360);
            left.localRotation = right.localRotation = Quaternion.Euler(0,0,angle);
            meter.localScale = new Vector3(running ? progress : .05f,1,1);
        }

        Transform Attach(string label, Shell m, Vector3 local)
        {
            var part = new GameObject(label);
            part.transform.SetParent(transform,false);
            part.transform.localPosition = local;
            var mesh = m.Finish(label);
            meshes.Add(mesh);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
            if (finish) Destroy(finish);
        }

        sealed class Shell
        {
            readonly List<Vector3> vertices = new();
            readonly List<Color> colors = new();
            readonly List<int> indices = new();

            void Face(Vector3 a,Vector3 b,Vector3 c,Color color)
            {
                if (a==b || b==c || a==c) return;
                for (int i=0;i<3;i++) { indices.Add(vertices.Count+i); colors.Add(color); }
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
            }

            public void Box(float x,float y,float z,float w,float h,float thickness,float cut,Color color)
            {
                var centre = new Vector3(x,y,-z);
                float a=w*.5f, b=h*.5f;
                Vector3[] outline =
                {
                    new(-a+cut,b),new(a-cut,b),new(a,b-cut),new(a,-b+cut),
                    new(a-cut,-b),new(-a+cut,-b),new(-a,-b+cut),new(-a,b-cut)
                };
                var depth = Vector3.forward*thickness;
                for (int i=0;i<8;i++)
                {
                    var p = centre+outline[i];
                    var q = centre+outline[(i+1)%8];
                    Face(centre,p,q,color);
                    Face(q,p,p+depth,color);
                    Face(q,p+depth,q+depth,color);
                }
            }

            public void Disc(float x,float y,float z,float radius,Color color)
            {
                var c = new Vector3(x,y,-z);
                Vector3 p = c+Vector3.up*radius;
                for (int i=1;i<=24;i++)
                {
                    float a = i*Mathf.PI/12;
                    var q = c + new Vector3(Mathf.Sin(a),Mathf.Cos(a))*radius;
                    Face(c,p,q,color);
                    p=q;
                }
            }

            public Mesh Finish(string label)
            {
                var mesh = new Mesh { name = label };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                vertices.Clear(); colors.Clear(); indices.Clear();
                return mesh;
            }
        }
    }
}
