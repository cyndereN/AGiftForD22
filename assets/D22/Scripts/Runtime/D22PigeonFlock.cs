using UnityEngine;

namespace D22
{
    public sealed class D22PigeonFlock : MonoBehaviour
    {
        // Imported mesh faces -X, with Z up. Use the same local axes for the
        // flying triangles and the samples baked from them.
        static readonly Quaternion Basis = Quaternion.LookRotation(Vector3.up, Vector3.left);
        static readonly int Wing = Shader.PropertyToID("_Wing");
        readonly System.Collections.Generic.Dictionary<Material,Material> flightMaterials = new();
        Vector3 home;
        Transform[] birds;
        Vector3[] offsets;
        float elapsed;

        public Vector3 Center => transform.position;

        void Awake()
        {
            home = transform.position;
            var meshes = GetComponentsInChildren<MeshRenderer>();
            birds = new Transform[meshes.Length];
            offsets = new Vector3[meshes.Length];
            Shader surface = Resources.Load<Shader>("D22Clouds/Surface");
            var state = new MaterialPropertyBlock();
            for (int i=0; i<meshes.Length; i++)
            {
                var mesh = meshes[i];
                birds[i] = mesh.transform;
                offsets[i] = transform.InverseTransformPoint(mesh.transform.position);
                if (!surface || !surface.isSupported) continue;
                var original = mesh.sharedMaterial;
                if (!flightMaterials.TryGetValue(original, out Material flying))
                {
                    flying = new Material(surface);
                    flying.CopyPropertiesFromMaterial(original);
                    flying.SetVector("_Sweep",new Vector4(0,1,1,0));
                    flightMaterials.Add(original,flying);
                }
                mesh.sharedMaterial = flying;
                // Downstrokes travel below the imported, wings-up bounding box.
                mesh.localBounds = new Bounds(new Vector3(0,0,.29f), new Vector3(.72f,1.55f,1.34f));
                mesh.GetPropertyBlock(state);
                state.SetVector(Wing, new Vector4(1, i*2.39f, 28.5f + 1.6f*Mathf.Sin(i*4.7f), 0));
                mesh.SetPropertyBlock(state);
            }
            Fly(0);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            Fly(elapsed);
        }

        void Fly(float t)
        {
            // One closed orbit. Compute the tangent analytically, including the
            // climb, so a long frame or re-entering shadow cannot reverse a bird.
            float a = .48f*t;
            float s = Mathf.Sin(a), c = Mathf.Cos(a);
            var center = home + new Vector3(3.85f*s, .65f + .4f*Mathf.Sin(2*a), 2.95f*c);
            var tangent = new Vector3(3.85f*c,.8f*Mathf.Cos(2*a),-2.95f*s);
            transform.SetPositionAndRotation(center, Quaternion.LookRotation(tangent));
            for (int i=0; i<birds.Length; i++)
            {
                float p = t*1.12f + i*2.39f;
                float drift = Mathf.Sin(p);
                float bank = 9 + 6*s*s + 4*drift;
                var bob = new Vector3(.18f*drift, .11f*Mathf.Sin(p*1.53f), .23f*Mathf.Cos(p*.81f));
                var turn = Quaternion.Euler(-3*Mathf.Cos(1.53f*p), 6*Mathf.Cos(p), -bank);
                birds[i].SetPositionAndRotation(transform.TransformPoint(offsets[i]+bob), transform.rotation*turn*Basis);
            }
        }

        void OnDestroy()
        {
            foreach (var material in flightMaterials.Values) Destroy(material);
        }

    }
}
