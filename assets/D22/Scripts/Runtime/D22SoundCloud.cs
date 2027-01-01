using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace D22
{
    // One recording can have several independently moving targets (the pigeons).
    // The scene owns this component, the cloud meshes and the temporary materials.
    public sealed class D22SoundCloud : MonoBehaviour
    {
        static readonly int Sweep = Shader.PropertyToID("_Sweep");
        static readonly int Spacing = Shader.PropertyToID("_Spacing");
        static readonly int Motion = Shader.PropertyToID("_Motion");
        static readonly int Pulse = Shader.PropertyToID("_Pulse");
        readonly float[] buffer = new float[256];
        readonly List<Part> parts = new();
        readonly Dictionary<Material,Material> surfaces = new();
        Mesh dots;
        Material ink;
        AudioSource voice;
        D22GameFlow flow;
        bool visible;
        float level;
        public float Progress { get; private set; }
        public int SampleCount => dots ? dots.vertexCount / 4 * parts.Count : 0;

        sealed class Part
        {
            public MeshRenderer solid, cloud;
            public Material[] original, temporary;
            public readonly MaterialPropertyBlock state = new();
            public readonly MaterialPropertyBlock previous = new();
            public bool hidden;
        }

        internal static D22SoundCloud Attach(GameObject body,string id,AudioSource audio,D22GameFlow flow)
        {
            var data = Resources.Load<D22CloudData>("D22Clouds/"+id);
            var points = Resources.Load<Shader>("D22Clouds/Points");
            var surface = Resources.Load<Shader>("D22Clouds/Surface");
            if (!data || !points || !surface || !points.isSupported || !surface.isSupported)
            {
                Debug.LogWarning("[SoundCloud] Missing or unsupported cloud for " + id);
                return null;
            }
            var targets = body.GetComponentsInChildren<MeshRenderer>(true);
            if (id=="drums" || id=="guitar")
            {
                // The recording anchor sits closer to the audience than the instrument.
                var stage = GameObject.Find("D22_StageProps");
                if (stage) targets = Array.FindAll(stage.GetComponentsInChildren<MeshRenderer>(true),
                    r => r.name == data.rendererName);
            }
            if (targets.Length == 0)
            {
                Debug.LogWarning("[SoundCloud] No model for " + id);
                return null;
            }
            var effect = body.AddComponent<D22SoundCloud>();
            effect.voice = audio;
            effect.flow = flow;
            effect.dots = data.BuildMesh();
            effect.ink = new Material(points);
            foreach (var target in targets) effect.Add(target,data,surface);
            return effect;
        }

        void Add(MeshRenderer target,D22CloudData data,Shader surface)
        {
            var p = new Part { solid = target, hidden = target.forceRenderingOff, original = target.sharedMaterials };
            target.GetPropertyBlock(p.previous);
            target.GetPropertyBlock(p.state); // retain each pigeon's flight phase
            p.temporary = new Material[p.original.Length];
            for (int i=0;i<p.original.Length;i++)
            {
                Material src = p.original[i];
                if (!src) continue;
                if (!surfaces.TryGetValue(src,out var replacement))
                {
                    replacement = new Material(surface);
                    replacement.CopyPropertiesFromMaterial(src);
                    replacement.SetFloat("_VertexInk",src.shader.name == "D22/Echo" ? 1 : 0);
                    surfaces.Add(src,replacement);
                }
                p.temporary[i]=replacement;
            }
            var obj = new GameObject("Sound points");
            obj.transform.SetParent(target.transform,false);
            obj.layer = target.gameObject.layer;
            obj.AddComponent<MeshFilter>().sharedMesh = dots;
            p.cloud = obj.AddComponent<MeshRenderer>();
            p.cloud.sharedMaterial = ink;
            var bounds = target.localBounds;
            bounds.Encapsulate(dots.bounds);
            p.cloud.localBounds = bounds;
            p.cloud.shadowCastingMode = ShadowCastingMode.Off;
            p.cloud.receiveShadows = false;
            p.cloud.enabled = false;
            p.state.SetFloat(Spacing,data.spacing * target.transform.lossyScale.magnitude / Mathf.Sqrt(3));
            target.forceRenderingOff = true;
            parts.Add(p);
        }

        internal void Sight(bool shadow)
        {
            visible = shadow;
            if (!visible) level = 0;
            foreach (var p in parts) p.cloud.enabled = visible;
            UpdateTake(0);
        }

        internal void UpdateTake(float take)
        {
            bool filling = take > 0;
            if (filling != (Progress > 0))
            {
                foreach (var p in parts)
                {
                    p.solid.sharedMaterials = filling ? p.temporary : p.original;
                    p.solid.forceRenderingOff = !filling;
                    if (!filling) RestoreBlock(p);
                }
            }
            Progress = take;
        }

        void LateUpdate()
        {
            if (!visible) return;
            bool move = !flow.ReducedMotion && !D22GameFlow.InputBlocked;
            float energy = 0;
            if (!D22GameFlow.InputBlocked && voice && voice.isPlaying)
            {
                // Read this emitter only. Music and neighbouring loops must not move this cloud.
                voice.GetOutputData(buffer,0);
                foreach (float s in buffer) energy += s*s;
                energy = Mathf.Clamp01(9 * Mathf.Sqrt(energy/buffer.Length));
            }
            level = Mathf.MoveTowards(level,energy,Time.deltaTime*(energy>level ? 12 : 4));
            foreach (var p in parts)
            {
                var bounds = p.solid.bounds;
                var sweep = new Vector4(bounds.min.y,1/Mathf.Max(.001f,bounds.size.y),Progress,move?level:0);
                p.state.SetVector(Sweep,sweep);
                p.state.SetFloat(Motion,move?1:0);
                p.state.SetFloat(Pulse,level);
                p.cloud.SetPropertyBlock(p.state);
                if (Progress > 0) p.solid.SetPropertyBlock(p.state);
            }
        }

        static void RestoreBlock(Part p) => p.solid.SetPropertyBlock(p.previous.isEmpty ? null : p.previous);

        internal void Finish()
        {
            visible = false;
            foreach (var p in parts)
            {
                if (p.cloud) { p.cloud.enabled = false; Destroy(p.cloud.gameObject); }
                if (!p.solid) continue;
                p.solid.sharedMaterials = p.original;
                p.solid.forceRenderingOff = p.hidden;
                RestoreBlock(p);
            }
            parts.Clear();
            Destroy(this);
        }

        void OnDestroy()
        {
            if (dots) Destroy(dots);
            if (ink) Destroy(ink);
            foreach (var material in surfaces.Values) Destroy(material);
        }
    }
}
