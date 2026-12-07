using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace D22
{
    // Two platforms, a gap, and a bridge that phantom sight can bring back.
    public sealed class D22BridgeBlockout : MonoBehaviour
    {
        public const string SceneName = "D22_Bridge";

        public Transform Bridge { get; private set; }
        public AudioClip Tone { get; private set; }

        void Awake()
        {
            if (!transform.Find("Plane")) Build();
            Bridge = transform.Find("Bridge");
            Tone = MakeTone();
        }

        public void Build()
        {
            if (transform.Find("Plane")) return;
            var floor = MakeMat(new Color(0.72f, 0.72f, 0.7f));
            var block = MakeMat(new Color(0.93f, 0.93f, 0.91f));
            var span = MakeMat(new Color(0.86f, 0.9f, 0.93f));

            Block("Plane", PrimitiveType.Plane, new Vector3(0f, -2f, 4f), new Vector3(6f, 1f, 6f), floor);
            Block("Box A", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(4f, 1f, 4f), block);
            Block("Box B", PrimitiveType.Cube, new Vector3(0f, 0.5f, 8f), new Vector3(4f, 1f, 4f), block);
            Block("Bridge", PrimitiveType.Cube, new Vector3(0f, 0.5f, 4f), new Vector3(1.6f, 1f, 4.5f), span);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.98f, 0.94f);
            sun.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

            var player = new GameObject("Player");
            player.transform.SetParent(transform, false);
            player.transform.SetPositionAndRotation(new Vector3(0f, 1.02f, -0.4f), Quaternion.identity);
            var body = player.AddComponent<CharacterController>();
            body.height = 1.7f;
            body.radius = 0.25f;
            body.center = new Vector3(0f, 0.85f, 0f);
            body.stepOffset = 0.2f;
            body.skinWidth = 0.03f;

            var view = new GameObject("View");
            view.transform.SetParent(player.transform, false);
            view.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            view.tag = "MainCamera";
            var camera = view.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.82f, 0.83f, 0.84f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            camera.fieldOfView = 60f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            view.AddComponent<AudioListener>();
            player.AddComponent<D22Walkthrough>().SetView(view.transform);
        }

        GameObject Block(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return go;
        }

        static Material MakeMat(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
            return material;
        }

        static AudioClip MakeTone()
        {
            const int rate = 22050;
            int frames = rate;
            var data = new float[frames];
            for (int i = 0; i < frames; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(t * 196f * Mathf.PI * 2f) * 0.22f * env;
            }
            var clip = AudioClip.Create("Bridge tone", frames, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
