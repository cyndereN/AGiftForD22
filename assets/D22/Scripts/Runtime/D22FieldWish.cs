using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace D22
{
    public interface ID22WishView
    {
        D22Wish Progress { get; }
        string Title { get; }
        string Request { get; }
        void ToggleNote();
        string Next { get; }
        string Subtitle { get; }
        bool Note { get; }
        bool Talking { get; }
        bool Leaving { get; }
        D22EchoLine Line { get; }
        void Answer(int choice = -1);
    }

    // Persistent story facts. Scene objects and temporary sounds never go here.
    public sealed class D22Journey
    {
        public readonly D22Wish Lane = new("cricket", "scissors", "pigeon");
        public readonly D22Wish Band = new("guitar", "bass", "drums");
        public bool ReadNote;
        public int Seat = -1;
    }

    public abstract class D22FieldWish : MonoBehaviour, ID22WishView
    {
        protected D22GameFlow flow;
        protected D22PhantomShop shadow;
        protected D22Journey journey;
        D22EchoDialogue dialogue;
        readonly Queue<(float delay, Action play)> beats = new();
        readonly Dictionary<Color, Material> materials = new();
        readonly Dictionary<string, Light> lights = new();
        float remaining, subtitleLife;
        public D22Wish Progress { get; private set; }
        public abstract string Title { get; }
        public abstract string Request { get; }
        public void ToggleNote()
        {
            if (Talking || (!Note && D22GameFlow.InputBlocked)) return;
            Note = !Note;
            flow.WishModal(Note);
        }
        public abstract string Next { get; }
        public string Subtitle { get; private set; }
        public bool Note { get; private set; }
        public bool Talking { get; private set; }
        public bool Leaving => false;
        public bool Playing => beats.Count > 0;
        public D22EchoLine Line => dialogue.Current;

        internal void Bind(D22GameFlow host, D22PhantomShop sight, D22Wish wish, D22EchoLine[] lines)
        {
            flow = host;
            journey = flow.Journey;
            shadow = sight;
            Progress = wish;
            dialogue = new D22EchoDialogue(lines, wish);
            Build();
        }

        protected abstract void Build();
        protected abstract void OnReply(string result);
        protected abstract string ActionAt(Camera camera, bool door, bool use);
        protected virtual void Animate() { }
        public virtual void Recorded(string id)
        {
            if (!Progress.Record(id)) return;
            if (lights.TryGetValue(id, out var light)) StartCoroutine(Rise(light));
            if (Progress.Phase == WishPhase.Ready) Say(Next, 4f);
        }

        protected Light MemoryLight(string id, Vector3 position, Color color, float power, float range)
        {
            var light = Group("Restored " + id, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.range = range;
            light.color = color;
            light.intensity = power;
            light.enabled = Progress.Recorded(id);
            lights.Add(id, light);
            return light;
        }

        static System.Collections.IEnumerator Rise(Light light)
        {
            float power = light.intensity;
            light.enabled = true;
            for (float t = 0; t < 1;)
            {
                if (!D22GameFlow.InputBlocked) t = Mathf.Min(1, t + Time.deltaTime / 1.35f);
                light.intensity = power * Mathf.SmoothStep(0, 1, t*2) * (1 + .32f*Mathf.Sin(t*Mathf.PI));
                yield return null;
            }
            light.intensity = power;
        }

        protected void Talk(string first)
        {
            if (Line == null) dialogue.Start(first);
            Talking = true;
            Subtitle = null;
            flow.WishModal(true);
        }

        public void Answer(int choice = -1)
        {
            if (!Talking) return;
            string result = dialogue.Advance(choice);
            if (Line != null) return;
            Talking = false;
            flow.WishModal(false);
            OnReply(result);
        }

        internal bool Overlay(Keyboard keys)
        {
            if (keys == null) return Talking || Note;
            bool esc = keys.escapeKey.wasPressedThisFrame;
            bool tab = keys.tabKey.wasPressedThisFrame;
            if (Talking)
            {
                if (esc || keys.vKey.wasPressedThisFrame)
                {
                    Talking = false;
                    flow.WishModal(false);
                    if (!esc && shadow.Active) shadow.Toggle();
                }
                else if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Answer();
                else if (Line.choices?.Length > 0)
                {
                    if (keys.digit1Key.wasPressedThisFrame) Answer(0);
                    else if (keys.digit2Key.wasPressedThisFrame) Answer(1);
                }
                return true;
            }
            if (Note || (tab && !D22GameFlow.InputBlocked))
            {
                if (tab || esc) ToggleNote();
                return true;
            }
            return false;
        }

        protected void Say(string text, float duration = 2.7f)
        {
            Subtitle = text;
            subtitleLife = duration;
        }

        // Advance only while the player is in the scene and the HUD is live.
        protected void After(float delay, Action play) => beats.Enqueue((delay, play));
        public string Tick(Camera camera, bool door)
        {
            if ((subtitleLife -= Time.deltaTime) <= 0) Subtitle = null;
            Animate();
            if (Playing)
            {
                remaining += Time.deltaTime;
                if (remaining >= beats.Peek().delay)
                {
                    remaining = 0;
                    beats.Dequeue().play();
                }
                return "";
            }
            return ActionAt(camera, door, false);
        }

        public void Interact(Camera camera, bool door)
        {
            if (!Playing) ActionAt(camera, door, true);
        }

        protected static bool Near(Camera cam, Vector3 pos, float radius)
        {
            var d = cam.transform.position - pos;
            return Mathf.Abs(d.y) < 2.5f && d.x*d.x + d.z*d.z < radius*radius;
        }

        protected static float Aim(Camera camera, Vector3 pos) =>
            Vector3.Dot(camera.transform.forward, (pos - camera.transform.position).normalized);

        protected Transform Group(string label, Vector3 pos)
        {
            var root = new GameObject(label).transform;
            root.SetParent(transform, false);
            root.position = pos;
            return root;
        }

        protected Transform Part(Transform parent, Vector3 offset, Vector3 size, Color tint, PrimitiveType shape = PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = offset;
            obj.transform.localScale = size;
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            if (!materials.TryGetValue(tint, out var mat))
            {
                mat = new Material(Shader.Find("D22/Signal"));
                mat.SetColor("_Color", tint);
                materials.Add(tint, mat);
            }
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            return obj.transform;
        }

        protected AudioSource Emit(Vector3 pos, AudioClip clip, float pitch = 1f, bool loop = false, float delay = 0)
        {
            if (!clip) return null;
            var source = Group(clip.name, pos).gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.8f;
            source.maxDistance = 14;
            source.volume = D22GameFlow.ReferenceLevel;
            source.pitch = pitch;
            source.loop = loop;
            source.PlayDelayed(delay);
            if (!loop) Destroy(source.gameObject, delay + clip.length / pitch + .1f);
            return source;
        }

        protected virtual void OnDestroy()
        {
            foreach (var material in materials.Values) Destroy(material);
        }
    }
}
