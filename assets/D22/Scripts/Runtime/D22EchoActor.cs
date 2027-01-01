using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace D22
{
    // Each rigid joint owns a single mesh, including its clothing and accessories.
    // The pivot is at the feet when standing and just above the bench when seated.
    public sealed class D22EchoActor : MonoBehaviour
    {
        public enum Role { Guest, Keeper, Xiaoman, Drummer, OnKit }
        readonly List<Mesh> meshes = new();
        readonly Transform[] knees = new Transform[2];
        readonly Transform[] arms = new Transform[2];
        Transform head, torso;
        Material ink;
        Role role;
        bool seated;
        float phase, age, glance, gesture;
        Vector3 crown;
        public bool Listening { get; set; }
        public bool Young { get; private set; }

        public void Build(Role part, bool sitting, float height, Color tint)
        {
            role = part;
            seated = sitting;
            phase = transform.position.x * 3 + transform.position.z;
            bool elder = role == Role.Xiaoman;
            bool band = role == Role.Drummer || role == Role.OnKit;
            ink = new Material(Shader.Find("D22/Echo"));
            ink.SetColor("_Rim", elder ? new Color(1,.75f,.46f) : band ? new Color(.3f,.83f,1)
                : role == Role.Keeper ? new Color(.99f,.77f,.5f) : new Color(.48f,.61f,.7f));
            Color coat = elder ? new Color(.058f,.065f,.083f) : band ? new Color(.033f,.052f,.063f) : tint;
            Color hair = new Color(.009f,.012f,.018f);
            Color skin = new Color(.076f,.052f,.047f);
            Color denim = new Color(.017f,.024f,.036f);
            Color trim = elder ? new Color(.34f,.083f,.046f) : new Color(.12f,.15f,.16f);
            float hip = seated ? 0 : height - .86f;
            float width = elder ? .187f : .205f;
            var m = new Surface();
            // Jacket hem, waist, shoulder and collar.
            m.Lathe(coat, new(0,-.10f,0,0), new(-.012f,-.095f,width,.137f),
                new(-.012f,.078f,width*.97f,.139f), new(0,.20f,width*.86f,.123f),
                new(.012f,.395f,width,.142f), new(.008f,.511f,width*1.06f,.113f),
                new(0,.555f,.164f,.096f), new(0,.59f,.074f,.076f), new(0,.59f,0,0));
            m.Link(new(0,.51f,0),new(0,.697f,.028f),.068f,.052f,skin);
            m.Oval(new(0,.57f,0),new(.122f,.049f,.106f),trim);
            if (elder)
            {
                m.Link(new(-.048f,.553f,.096f), new(.039f,.315f,.145f),.04f,.026f,trim);
                m.Link(new(.045f,.56f,.09f),new(-.06f,.401f,.147f),.033f,.027f,trim);
            }
            if (role == Role.Keeper)
            {
                var seam = new Vector3(.046f,.402f,.15f);
                m.Link(new(.118f,.552f,.098f),seam,.018f,.018f,denim);
                m.Link(seam,new(-.128f,.024f,.119f),.018f,.018f,denim);
                m.Link(new(.076f,.397f,.142f),new(.128f,.397f,.125f),.01f,.01f,new Color(.07f,.38f,.76f));
            }
            torso = Joint("Body", Vector3.up * hip, m);
            m.Oval(Vector3.zero, new(.094f,.122f,.107f), skin);
            m.Oval(new(0,-.041f,.024f), new(.077f,.079f,.089f), skin);
            m.Oval(new(0,-.013f,.107f), new(.016f,.026f,.016f), skin);
            for (int side = -1; side <= 1; side+=2)
                m.Oval(new(.091f*side,-.018f,0),new(.015f,.031f,.022f), skin);
            m.Oval(new(0,.058f,-.012f),new(.105f,.088f,.119f),hair);
            m.Oval(new(0,.002f,-.061f),new(.099f,.10f,.067f),hair);
            if (elder)
            {
                m.Oval(new(0,.043f,-.142f),new(.065f,.064f,.064f),hair);
                m.Link(new(-.069f,.041f,-.13f),new(.069f,.082f,-.13f),.005f,.005f,trim);
            }
            if (band)
            {
                m.Oval(new(0,.094f,-.018f),new(.105f,.077f,.113f),denim);
                m.Oval(new(0,.057f,0),new(.112f,.032f,.121f),coat);
            }
            if (role == Role.Keeper)
                m.Oval(new(0,.062f,.079f), new(.112f,.018f,.095f), denim);
            crown = new Vector3(0, hip + (elder ? .689f : .72f), elder ? .073f : .026f);
            head = Joint("Head", crown, m);
            for (int i=0; i<2; i++)
            {
                int side = i==0 ? -1 : 1;
                var shoulder = new Vector3(side*width*.93f, hip+.495f, .002f);
                var elbow = new Vector3(side*.042f,-.275f,.026f);
                var wrist = seated || band ? new Vector3(-side*.067f,-.38f,.257f)
                    : new Vector3(side*.026f,-.529f,.12f);
                m.Link(Vector3.zero, elbow,.073f,.059f,coat);
                m.Link(elbow,wrist,.061f,.038f,coat);
                m.Link(wrist,wrist+(wrist-elbow).normalized*.103f,.036f,.024f,skin);
                if (band && i==1)
                    m.Link(Vector3.Lerp(wrist,elbow,.19f),wrist,.047f,.046f,new Color(.026f,.71f,1f));
                if (role == Role.OnKit)
                    m.Link(wrist+new Vector3(0,-.032f,.013f), wrist+new Vector3(-side*.15f,.14f,.38f),.007f,.004f,new Color(.62f,.44f,.24f));
                arms[i] = Joint("Sleeve", shoulder, m);

                Vector3 thigh = new(side*.098f,hip,0);
                Vector3 knee = thigh + (seated ? new Vector3(side*.028f,-.035f,.335f) :
                    new Vector3(side*.032f,-hip*.46f,side*.039f));
                m.Link(thigh,knee,.101f,.072f,denim);
                Joint("Trouser", Vector3.zero, m);
                var ankle = new Vector3(0, seated ? -.458f : .072f-knee.y, seated ? -.056f : -.037f);
                m.Link(Vector3.zero,ankle,.074f,.049f,denim);
                m.Oval(ankle+new Vector3(0,-.019f,.062f),new(.059f,.049f,.125f),elder ? new Color(.44f,.042f,.018f) : hair);
                knees[i] = Joint("Shoe",knee,m);
            }
        }

        public void TurnToWindow() => glance = 1;
        public void LiftHand() => gesture = 1;
        public void BecomeChild(bool immediate)
        {
            Young = true;
            if (immediate) age = 1;
            ApplyAge();
        }

        void ApplyAge()
        {
            transform.localScale = Vector3.one * Mathf.SmoothStep(1, .714f, age);
            head.localScale = Vector3.one * Mathf.SmoothStep(1, 1.16f, age);
        }

        void LateUpdate()
        {
            if (!head) return;
            float dt = D22GameFlow.InputBlocked ? 0 : Time.deltaTime;
            phase += dt;
            if (Young && age < 1) { age = Mathf.Min(1,age+dt/.95f); ApplyAge(); }
            float breath = Mathf.Sin(phase*1.72f);
            float nod = Listening ? Mathf.Sin(phase*8)*5 : 0;
            float turn = Mathf.SmoothStep(0, 1, Mathf.Min((1-glance)*8,glance*3));
            head.localPosition = crown + Vector3.up * (.004f*breath);
            head.localRotation = Quaternion.Euler(4 + nod - 14*turn + breath, -51*turn + 5*Mathf.Sin(phase*.75f), -4*turn);
            torso.localScale = new Vector3(1,1 + .008f*breath,1 + .012f*breath);
            for (int i=0; i<2; i++)
            {
                float swing = Mathf.Sin(phase*4.5f + i*2.5f);
                if (seated) knees[i].localRotation = Quaternion.Euler(-age*(19+21*swing) + nod, 0, 0);
                float raise = role == Role.OnKit ? -16+11*Mathf.Sin(phase*7+i*2) : 0;
                if (i == 1) raise -= 50 * Mathf.Sin(gesture*Mathf.PI);
                arms[i].localRotation = Quaternion.Euler(raise + breath,0,0);
            }
            glance = Mathf.Max(0,glance-dt/4);
            gesture = Mathf.Max(0,gesture-dt/1.45f);
        }

        Transform Joint(string label, Vector3 pos, Surface surface)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition = pos;
            Mesh mesh = surface.Finish(label);
            meshes.Add(mesh);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
            if (ink) Destroy(ink);
        }

        // The venue has a modelled kit and guitar, but no bass in the backline.
        public static Mesh BassMesh(bool release = true)
        {
            var m = new Surface();
            Color sunburst = new(.31f,.077f,.023f), ebony = new(.022f,.014f,.017f), brass = new(.6f,.39f,.16f);
            m.Lathe(sunburst, new(0,-.235f,0,0), new(0,-.208f,.119f,.03f),
                new(0,-.125f,.17f,.042f), new(0,.009f,.098f,.038f),
                new(0,.105f,.125f,.032f), new(0,.165f,.088f,.022f), new(0,.174f,0,0));
            m.Oval(new(0,.046f,-.038f), new(.072f,.106f,.01f), ebony);
            m.Link(new(0,.05f,-.024f),new(0,.843f,-.024f),.031f,.023f,ebony);
            m.Oval(new(0,.864f,-.026f),new(.043f,.105f,.021f),brass);
            m.Link(new(-.061f,-.121f,-.04f),new(.061f,-.121f,-.04f),.011f,.011f,brass);
            for (int i=0;i<4;i++)
            {
                float x = (i-1.5f)*.012f;
                m.Link(new(x,-.121f,-.056f),new(x,.856f,-.056f),.0016f,.0012f,brass);
                m.Oval(new(.048f,.807f+i*.037f,-.026f),Vector3.one*.013f,brass);
            }
            return m.Finish("Bass",release);
        }

        sealed class Surface
        {
            const int Sides = 16;
            readonly List<Vector3> points = new();
            readonly List<Color> colors = new();
            readonly List<int> indices = new();

            // A ring is (forward offset, height, half width, half depth).
            public void Lathe(Color tint, params Vector4[] profile) =>
                Sweep(tint, Vector3.zero, Quaternion.identity, profile);

            public void Oval(Vector3 origin, Vector3 radius, Color tint)
            {
                var profile = new Vector4[11];
                for (int i=0;i<profile.Length;i++)
                {
                    float a = Mathf.PI*(i/10f-.5f);
                    profile[i] = new(0, radius.y*Mathf.Sin(a),radius.x*Mathf.Cos(a),radius.z*Mathf.Cos(a));
                }
                Sweep(tint, origin, Quaternion.identity, profile);
            }

            public void Link(Vector3 a,Vector3 b,float r1,float r2,Color tint)
            {
                float d = Vector3.Distance(a,b);
                Sweep(tint,a,Quaternion.FromToRotation(Vector3.up,b-a),
                    new(0,-r1*.7f,0,0), new(0,-r1*.46f,r1*.8f,r1*.8f),new(0,0,r1,r1),
                    new(0,d,r2,r2),new(0,d+r2*.45f,r2*.76f,r2*.76f),new(0,d+r2*.65f,0,0));
            }

            void Sweep(Color tint,Vector3 origin,Quaternion frame,params Vector4[] profile)
            {
                int start = points.Count;
                foreach (var ring in profile)
                {
                    for (int i=0; i<Sides; i++)
                    {
                        float a = i*(2*Mathf.PI/Sides);
                        int p = points.Count;
                        points.Add(origin + frame * new Vector3(Mathf.Sin(a)*ring.z,ring.y,ring.x + Mathf.Cos(a)*ring.w));
                        colors.Add(tint);
                        if (p-start<Sides) continue;
                        int q = i+1==Sides ? p+1-Sides : p+1;
                        indices.Add(p-Sides); indices.Add(q-Sides); indices.Add(p);
                        indices.Add(p); indices.Add(q-Sides); indices.Add(q);
                    }
                }
            }

            public Mesh Finish(string label, bool release = true)
            {
                var mesh = new Mesh { name = label };
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                if (release) mesh.UploadMeshData(true);
                points.Clear(); colors.Clear(); indices.Clear();
                return mesh;
            }
        }
    }
}
