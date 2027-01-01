using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace D22
{
    // Shadow sight. The grade goes dim, and unrecorded sources stay hidden
    // until their sound is kept. Figures never cross into normal sight.
    public sealed class D22PhantomShop : MonoBehaviour
    {
        public const float RecordSeconds = 3f;

        public bool Active { get; private set; }
        public bool Aiming { get; private set; }
        public float Record01 { get; private set; }
        public string TargetId => aimId;
        public bool AwaitingRelease { get; private set; }

        sealed class Signal
        {
            public string id;
            public GameObject body;
            public Transform beacon;
            public LineRenderer[] rings;
            public float[] phase;
            public AudioSource voice;
            public D22SoundCloud cloud;
            public AudioClip clip;
            public bool recorded;
            public float aimRange = 3.2f;
            public float hearRange = 8f;
        }

        D22GameFlow flow;
        readonly List<Signal> signals = new();
        GameObject figures;
        internal Transform Resident { get; private set; }
        internal Transform Drummer { get; private set; }
        internal Transform DrumEcho { get; private set; }
        internal Transform ShopBoss { get; private set; }
        internal Transform ShopListener { get; private set; }
        Volume shadowGrade;
        VolumeProfile shadowProfile;
        string aimId, capturedName;
        public string TargetName => SignalName(aimId);
        public string Captured => capturedFlash > 0 ? capturedName : null;
        D22Recorder recorder;
        readonly Dictionary<Color, Material> shades = new();
        Material bassFinish;
        Mesh bassMesh;
        Material signal;
        Texture2D ringTex;
        float capturedFlash;
        const int Segments = 40;

        public bool Recorded => IsRecorded("drink");
        public bool HasPending
        {
            get
            {
                foreach (var signal in signals)
                    if (signal.body && !signal.recorded) return true;
                return false;
            }
        }

        public bool IsRecorded(string id)
        {
            foreach (var signal in signals)
                if (signal.id == id) return signal.recorded;
            return false;
        }

        public string PendingHint()
        {
            if (flow == null || !HasPending) return null;
            if (flow.Chapter != "D22_Hutong" && flow.Chapter != D22Bootstrap.SceneName && flow.Chapter != D22BridgeBlockout.SceneName) return null;
            if (!Active) return "V 暗影";
            if (AwaitingRelease) return "松开 R，再录下一段";
            if (Aiming) return "按住 R，录 3 秒";
            return flow.Chapter == D22BridgeBlockout.SceneName ? "顺着电波找桥" : "顺着电波找声音";
        }

        public void Bind(D22GameFlow host) => flow = host;

        bool InField => flow != null && (flow.Chapter == "D22_RecordShop" || flow.Chapter == "D22_Hutong" || flow.Chapter == D22Bootstrap.SceneName || flow.Chapter == D22BridgeBlockout.SceneName);

        public void OnChapter(string scene)
        {
            Active = false;
            Record01 = 0f;
            Aiming = false;
            aimId = null;
            AwaitingRelease = false;
            capturedFlash = 0f;
            signals.Clear();
            if (figures) Destroy(figures);
            figures = null;
            ApplySight();
            if (scene == "D22_RecordShop") BuildShopFigures();
            else if (scene == "D22_Hutong") BuildHutongFigures();
            else if (scene == D22BridgeBlockout.SceneName) BindBridge();
            ShowRecorder(InField);
        }

        public void PlaceLivehouse(D22Bootstrap live)
        {
            if (!live) return;
            if (figures) Destroy(figures);
            figures = null;
            BuildLivehouseFigures(live.drumSpot, live.guitarSpot, live.bassSpot, live.transform);
            ApplySight();
        }

        void BindBridge()
        {
            var block = FindAnyObjectByType<D22BridgeBlockout>();
            if (!block || !block.Bridge) return;
            AttachSource("bridge", block.Bridge.gameObject, block.Tone, 5f, 14f, block.Bridge.position, 0.7f);
        }

        public void Toggle()
        {
            if (!InField || flow.Loading || D22GameFlow.InputBlocked) return;
            Active = !Active;
            ApplySight();
        }

        public void AttachBottle(GameObject bottle)
        {
            AttachSource("drink", bottle, null, 3.2f, 8f, Vector3.zero, 0.16f);
        }

        public void AttachSource(string id, GameObject body, AudioClip clip, float aimRange, float hearRange, Vector3 fallback, float beaconHeight)
        {
            if (!body) body = MakeProp(id, fallback);
            var source = new Signal
            {
                id = id,
                body = body,
                clip = clip,
                aimRange = aimRange,
                hearRange = hearRange,
                recorded = flow.Field != null && flow.Field.Progress.Recorded(id)
            };
            var go = new GameObject(id + " Signal");
            go.transform.SetParent(body.transform, false);
            go.transform.localPosition = new Vector3(0f, beaconHeight, 0f);
            if (id == "scissors" || id == "cricket" || id == "drink")
            {
                var model = body.GetComponentInChildren<MeshRenderer>(true);
                if (model) go.transform.position = model.bounds.center;
            }
            source.beacon = go.transform;
            source.rings = new LineRenderer[3];
            source.phase = new float[3];
            var mat = SignalMaterial();
            for (int i = 0; i < source.rings.Length; i++)
            {
                var ring = new GameObject("Ring");
                ring.transform.SetParent(go.transform, false);
                var line = ring.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = Segments;
                // Build the circle once. Animate its transform instead of rebuilding every point.
                for (int p = 0; p < Segments; p++)
                {
                    float a = p / (float)Segments * Mathf.PI * 2f;
                    line.SetPosition(p, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                }
                line.widthMultiplier = 0.02f;
                line.numCapVertices = 2;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.sharedMaterial = mat;
                line.textureMode = LineTextureMode.Stretch;
                source.rings[i] = line;
                source.phase[i] = i / 3f;
            }
            source.voice = go.AddComponent<AudioSource>();
            source.voice.playOnAwake = false;
            source.voice.loop = true;
            source.voice.spatialBlend = 1f;
            source.voice.dopplerLevel = 0f;
            source.voice.rolloffMode = AudioRolloffMode.Linear;
            source.voice.minDistance = 0.6f;
            source.voice.maxDistance = hearRange;
            source.voice.volume = id == "drink" ? D22GameFlow.ReferenceLevel * 2.5f : .9f;
            if (!source.recorded && (flow.Shop || flow.Field))
                source.cloud = D22SoundCloud.Attach(body,id,source.voice,flow);
            signals.Add(source);
            ApplySight();
        }

        void Update()
        {
            TickRecord();
            foreach (var source in signals)
                if (source.cloud) source.cloud.UpdateTake(source.id == aimId ? Record01 : 0);
            AnimateRings();
            if (Active && shadowGrade && !D22GameFlow.InputBlocked)
                shadowGrade.weight = Mathf.MoveTowards(shadowGrade.weight, ShadowWeight(), .45f*Time.deltaTime);
            if (capturedFlash > 0f) capturedFlash -= Time.deltaTime;
        }

        void LateUpdate()
        {
            if (!recorder || !InField) return;
            var cam = Camera.main;
            bool visible = cam && !D22GameFlow.InputBlocked && !flow.Loading;
            if (recorder.gameObject.activeSelf != visible) recorder.gameObject.SetActive(visible);
            if (visible) recorder.Pose(cam, Record01, Aiming, flow.ReducedMotion);
        }

        void OnGUI()
        {
            if (!InField || flow.Loading || D22GameFlow.InputBlocked) return;
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (Active && Camera.main)
            {
                foreach (var source in signals)
                    if (source.beacon && !source.recorded) DrawBeaconMarker(Camera.main, source.beacon);
            }
            GUI.matrix = matrix;
        }

        void BuildShopFigures()
        {
            var shop = FindAnyObjectByType<D22RecordShop>();
            if (!shop || !shop.shopkeeper) return;
            figures = new GameObject("Phantom Figures");
            figures.transform.SetParent(shop.transform, true);
            Vector3 boss = shop.shopkeeper.position;
            // Figure takes a head anchor. Place standing feet on the floor, clear of
            // the west racks (x <= -1.79), counter and the keeper's later position.
            Vector3 Standing(float dx, float dz, float height) =>
                new Vector3(boss.x+dx, height-.18f, boss.z+dz);
            Figure("Boss", Standing(0,.16f,1.72f), 1.72f, false, new Color(0.07f, 0.045f, 0.04f, 0.94f), 200f, D22EchoActor.Role.Keeper);
            Figure("Customer", Standing(-.64f,-2.55f,1.62f), 1.62f, false, new Color(0.02f, 0.02f, 0.028f, 0.92f), -78f);
            Figure("Customer Sitting", boss + new Vector3(2.06f, -0.19f, -1.47f), 1.55f, true, new Color(.07f,.045f,.04f), 90f, D22EchoActor.Role.Keeper);
            ShopBoss = figures.transform.Find("Boss");
            ShopListener = figures.transform.Find("Customer Sitting");
            Figure("Customer Far", Standing(.85f,-3.26f,1.58f), 1.58f, false, new Color(0.015f, 0.016f, 0.02f, 0.9f), 164f);
            figures.SetActive(false);
        }

        void BuildHutongFigures()
        {
            var hutong = FindAnyObjectByType<D22HutongLighting>();
            if (!hutong) return;
            figures = new GameObject("Phantom Figures");
            figures.transform.SetParent(hutong.transform, true);
            Vector3 cricket = Grounded(hutong.cricketMark);
            Vector3 stone = Grounded(hutong.grindMark);
            // The right wall steps in to x=1 at door 16. Keep both residents
            // on the lane side and anchor their shoes to the paving.
            void ResidentAt(string name, float x, float z, float height, Color tint, float yaw)
            {
                var feet = new Vector3(x,0,z);
                if (Physics.Raycast(feet + Vector3.up*.4f,Vector3.down,out var hit,.8f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.normal.y > .8f)
                    feet.y = hit.point.y;
                Figure(name,feet + Vector3.up*(height-.18f),height,false,tint,yaw);
            }
            ResidentAt("Resident",cricket.x+.58f,cricket.z+.4f,1.68f,new Color(.05f,.04f,.045f,.92f),40f);
            Figure("Resident Sitting", stone + new Vector3(-0.9f, 1.35f, 0.5f), 1.55f, true, new Color(.058f,.065f,.083f), 12f, D22EchoActor.Role.Xiaoman);
            Resident = figures.transform.Find("Resident Sitting");
            ResidentAt("Resident Far",.39f,5.25f,1.62f,new Color(.02f,.02f,.028f,.9f),83f);
            figures.SetActive(false);
        }

        void BuildLivehouseFigures(Vector3 drum, Vector3 guitar, Vector3 bass, Transform parent)
        {
            figures = new GameObject("Phantom Figures");
            if (parent) figures.transform.SetParent(parent, true);
            const float facing = 180;
            Figure("Drummer", drum, 1.72f, false, new Color(.065f,.045f,.045f,.94f), facing, D22EchoActor.Role.Drummer);
            Drummer = figures.transform.Find("Drummer");
            // D22_StageProps puts the kit at z=5.46 on a 28 cm riser.
            // The recording target is downstage at z=3.9, within reach from the floor.
            var seat = new Vector3(drum.x,1.61f,6.04f);
            Figure("Drum echo", seat, 1.62f, true, new Color(.04f,.03f,.04f,.94f), facing, D22EchoActor.Role.OnKit);
            DrumEcho = figures.transform.Find("Drum echo");
            DrumEcho.gameObject.SetActive(false);
            Vector3 offset = Vector3.forward*.64f;
            const float platform = .28f;
            Figure("Guitarist", new Vector3(guitar.x+.32f,1.5f+platform,guitar.z)+offset, 1.68f, false,
                new Color(.033f,.022f,.026f), facing+20);
            Figure("Bassist", new Vector3(bass.x+.08f,1.48f+platform,bass.z)+offset, 1.66f, false,
                new Color(.02f,.02f,.03f), facing-23);
            figures.SetActive(false);
        }

        GameObject MakeProp(string id, Vector3 pos)
        {
            var root = new GameObject(id);
            root.transform.position = pos;
            if (flow.Chapter == D22Bootstrap.SceneName)
            {
                if (id == "bass")
                {
                    if (!bassMesh) bassMesh = D22EchoActor.BassMesh();
                    if (!bassFinish) bassFinish = new Material(Shader.Find("D22/Echo"));
                    var instrument = new GameObject("Bass");
                    instrument.transform.SetParent(root.transform,false);
                    instrument.transform.localPosition = new Vector3(-.045f,.055f,.36f);
                    instrument.transform.localRotation = Quaternion.Euler(0,-20,-62);
                    instrument.AddComponent<MeshFilter>().sharedMesh = bassMesh;
                    instrument.AddComponent<MeshRenderer>().sharedMaterial = bassFinish;
                }
                // The authored kit and guitar only need spatial emitters.
                return root;
            }
            if (id == "drums")
            {
                Prop(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0.15f), new Vector3(0.7f, 0.28f, 0.7f), Quaternion.identity, new Color(0.12f, 0.07f, 0.05f, 1f));
                Prop(root.transform, PrimitiveType.Cylinder, new Vector3(-0.28f, 0.55f, -0.05f), new Vector3(0.32f, 0.16f, 0.32f), Quaternion.identity, new Color(0.16f, 0.09f, 0.06f, 1f));
                Prop(root.transform, PrimitiveType.Cylinder, new Vector3(0.3f, 0.58f, -0.02f), new Vector3(0.28f, 0.14f, 0.28f), Quaternion.identity, new Color(0.18f, 0.1f, 0.07f, 1f));
                Prop(root.transform, PrimitiveType.Cylinder, new Vector3(0.42f, 0.82f, 0f), new Vector3(0.34f, 0.02f, 0.34f), Quaternion.identity, new Color(0.55f, 0.5f, 0.42f, 1f));
            }
            else if (id == "guitar" || id == "bass")
            {
                bool bass = id == "bass";
                var wood = bass ? new Color(0.1f, 0.08f, 0.07f, 1f) : new Color(0.42f, 0.24f, 0.12f, 1f);
                Prop(root.transform, PrimitiveType.Cube, new Vector3(0f, bass ? 0.55f : 0.62f, 0f), bass ? new Vector3(0.22f, 0.4f, 0.07f) : new Vector3(0.32f, 0.42f, 0.07f), Quaternion.identity, wood);
                Prop(root.transform, PrimitiveType.Cube, new Vector3(0f, bass ? 1.15f : 1.12f, 0f), bass ? new Vector3(0.05f, 0.7f, 0.04f) : new Vector3(0.055f, 0.55f, 0.04f), Quaternion.identity, new Color(0.2f, 0.14f, 0.09f, 1f));
            }
            else
            {
                Prop(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.16f, 0f), Vector3.one * 0.28f, Quaternion.identity, new Color(0.28f, 0.24f, 0.2f, 1f));
            }
            return root;
        }

        void Prop(Transform parent, PrimitiveType shape, Vector3 localPos, Vector3 scale, Quaternion rotation, Color color)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider) Destroy(collider);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = ShadeMaterial(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Vector3 Grounded(Vector3 mark) => new Vector3(mark.x, 0f, mark.z);

        void Figure(string name, Vector3 head, float height, bool sitting, Color color, float yaw,
                    D22EchoActor.Role role = D22EchoActor.Role.Guest)
        {
            float bodyHeight = sitting ? height * 0.58f : height;
            var root = new GameObject(name);
            root.transform.SetParent(figures.transform, true);
            root.transform.SetPositionAndRotation(head - Vector3.up * (bodyHeight - 0.18f), Quaternion.Euler(0f, yaw, 0f));
            root.AddComponent<D22EchoActor>().Build(role, sitting, height, color);
        }

        void AnimateRings()
        {
            if (!Active || D22GameFlow.InputBlocked) return;
            var camera = Camera.main;
            if (!camera) return;
            foreach (var source in signals)
            {
                if (source.recorded || !source.beacon || source.rings == null) continue;
                float distance = Vector3.Distance(camera.transform.position, source.beacon.position);
                float take = aimId == source.id ? Record01 : 0;
                float reach = Mathf.Clamp(distance * .19f, .14f, 1.45f) * (1f - .72f * take);
                var scale = source.beacon.lossyScale;
                float sx = 1f / Mathf.Max(.001f, Mathf.Abs(scale.x));
                float sz = 1f / Mathf.Max(.001f, Mathf.Abs(scale.z));
                for (int i = 0; i < source.rings.Length; i++)
                {
                    var line = source.rings[i];
                    if (!line) continue;
                    source.phase[i] = Mathf.Repeat(source.phase[i] + Time.deltaTime * 0.33f, 1f);
                    float u = source.phase[i];
                    float radius = Mathf.Lerp(.035f, reach, u);
                    line.transform.localScale = new Vector3(radius * sx, 1, radius * sz);
                    line.widthMultiplier = Mathf.Clamp(distance * .004f, .006f, .025f);
                    // D22/Signal treats alpha below .01 as a missing vertex colour.
                    float alpha = Mathf.Max(.011f, Mathf.Sin(u * Mathf.PI) * .82f);
                    var color = new Color(.52f + .4f * take, .93f, 1f, alpha);
                    line.startColor = color;
                    line.endColor = color;
                }
            }
        }

        void TickRecord()
        {
            bool holding = Keyboard.current != null && Keyboard.current.rKey.isPressed;
            if (!holding) AwaitingRelease = false;
            Aiming = false;
            if (!Active || D22GameFlow.InputBlocked || !Camera.main)
            {
                if (holding && Record01 > 0) AwaitingRelease = true;
                Record01 = 0f;
                aimId = null;
                if (D22GameFlow.InputBlocked)
                {
                    foreach (var source in signals)
                        if (source.voice && source.voice.isPlaying) source.voice.Stop();
                }
                return;
            }
            Transform cam = Camera.main.transform;
            bool locked = holding && Record01 > 0;
            Signal best = null;
            float bestDot = -1;
            float bestDist = float.MaxValue;
            foreach (var source in signals)
            {
                if (source.recorded || !source.beacon) continue;
                // A dialogue or open note pauses the signal without changing sight.
                if (source.voice && !source.voice.isPlaying) SyncSourceVoice(source, true);
                if (AwaitingRelease || (locked && source.id != aimId)) continue;
                Vector3 to = source.beacon.position - cam.position;
                float dist = to.magnitude;
                if (dist < 0.2f || dist > source.aimRange) continue;
                float dot = Vector3.Dot(cam.forward, to / dist);
                // A moving flock needs a wider cone than adjacent instruments.
                float threshold = source.id == "pigeon" ? .78f : locked ? .92f : .95f;
                if (dot < threshold || dot < bestDot || (dot == bestDot && dist >= bestDist)) continue;
                best = source;
                bestDot = dot;
                bestDist = dist;
            }
            if (best == null || best.id != aimId)
            {
                if (locked) AwaitingRelease = true;
                Record01 = 0f;
                aimId = best != null ? best.id : null;
            }
            Aiming = best != null;
            if (!Aiming) return;
            Record01 = holding ? Mathf.Min(1f, Record01 + Time.deltaTime / RecordSeconds) : 0f;
            if (Record01 < 1f) return;
            best.recorded = true;
            if (best.cloud)
            {
                best.cloud.Finish();
                best.cloud = null;
            }
            AwaitingRelease = true;
            Aiming = false;
            Record01 = 0;
            capturedName = SignalName(best.id);
            capturedFlash = 1.6f;
            aimId = null;
            if (best.id == "bridge") Active = false;
            ApplySight();
            flow?.GrantRecorded(best.id);
        }

        void ShowRecorder(bool on)
        {
            if (on && !recorder)
            {
                recorder = new GameObject("Field Recorder").AddComponent<D22Recorder>();
                recorder.transform.SetParent(transform,false);
                recorder.Build();
            }
            if (recorder) recorder.gameObject.SetActive(false);
        }

        void DrawBeaconMarker(Camera cam, Transform beacon)
        {
            Vector3 sp = cam.WorldToScreenPoint(beacon.position);
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var gui = new Vector2(sp.x, Screen.height - sp.y);
            var delta = gui - center;
            if (sp.z < 0.05f) delta = -delta;
            bool onScreen = sp.z > 0.05f
                && gui.x > 90f && gui.y > 90f
                && gui.x < Screen.width - 90f && gui.y < Screen.height - 90f;
            if (onScreen) return;
            Vector2 n = delta.sqrMagnitude < 0.001f ? Vector2.up : delta.normalized;
            float a = Screen.width * 0.5f - 88f;
            float b = Screen.height * 0.5f - 88f;
            float hit = Mathf.Sqrt((n.x * n.x) / (a * a) + (n.y * n.y) / (b * b));
            Vector2 at = center + n / Mathf.Max(0.0001f, hit);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            var tex = RingTexture();
            Color old = GUI.color;
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(Time.unscaledTime * 0.45f + i / 3f, 1f);
                float size = Mathf.Lerp(16f, 78f, u);
                GUI.color = new Color(0.75f, 0.94f, 1f, (1f - u) * 0.85f * pulse);
                GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), tex, ScaleMode.StretchToFill, true);
            }
            GUI.color = new Color(0.9f, 0.97f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(at.x - 4f, at.y - 4f, 8f, 8f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        internal static string SignalName(string id) => id switch
        {
            "drink" => "倒酒声", "scissors" => "磨刀声", "pigeon" => "鸽哨",
            "bridge" => "桥", _ => D22Abilities.Info(id)?.title ?? id
        };

        Material ShadeMaterial(Color color)
        {
            if (shades.TryGetValue(color, out var mat)) return mat;
            mat = NewMaterial();
            mat.SetColor("_Color", color);
            shades.Add(color, mat);
            return mat;
        }

        Material SignalMaterial()
        {
            if (!signal)
            {
                signal = NewMaterial();
                signal.SetColor("_Color", Color.white);
            }
            return signal;
        }

        static Material NewMaterial()
        {
            var shader = Shader.Find("D22/Signal");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            return new Material(shader);
        }

        Texture2D RingTexture()
        {
            if (ringTex) return ringTex;
            const int n = 64;
            ringTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            ringTex.wrapMode = TextureWrapMode.Clamp;
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.72f) * 8f);
                    ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            ringTex.Apply();
            return ringTex;
        }

        // Each completed take lets a little more of the original colour through.
        float ShadowWeight()
        {
            var wish = flow.Shop ? flow.ShopWish : flow.Field ? flow.Field.Progress : null;
            return 1 - .54f * (wish?.RecordedFraction ?? 0);
        }

        void ApplySight()
        {
            EnsureGrade();
            bool here = Active && InField;
            if (!here) shadowGrade.weight = 0;
            else if (shadowGrade.weight == 0) shadowGrade.weight = ShadowWeight();
            if (figures) figures.SetActive(here);
            foreach (var source in signals)
            {
                bool shown = source.body && (here || source.recorded);
                bool waves = here && !source.recorded;
                if (source.body) source.body.SetActive(shown);
                if (source.beacon) source.beacon.gameObject.SetActive(waves);
                if (source.cloud) source.cloud.Sight(waves);
                SyncSourceVoice(source, waves);
            }
            flow?.SetShadowMusic(here);
        }

        void SyncSourceVoice(Signal source, bool waves)
        {
            if (source.voice == null || flow == null) return;
            AudioClip clip = source.clip ? source.clip : source.id == "drink" ? flow.beerClip : null;
            bool play = waves && clip && !D22GameFlow.InputBlocked;
            if (!play)
            {
                if (source.voice.isPlaying) source.voice.Stop();
                return;
            }
            if (source.voice.clip != clip) source.voice.clip = clip;
            source.voice.maxDistance = source.hearRange;
            if (!source.voice.isPlaying) source.voice.Play();
        }

        void EnsureGrade()
        {
            if (shadowGrade) return;
            var go = new GameObject("Shadow Grade");
            go.transform.SetParent(transform, false);
            shadowGrade = go.AddComponent<Volume>();
            shadowGrade.isGlobal = true;
            shadowGrade.priority = 80;
            shadowProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            shadowGrade.sharedProfile = shadowProfile;
            var color = shadowProfile.Add<ColorAdjustments>(true);
            color.postExposure.Override(-1.05f);
            color.contrast.Override(-10f);
            color.saturation.Override(-40f);
            color.colorFilter.Override(new Color(0.74f, 0.78f, 0.84f));
            var vignette = shadowProfile.Add<Vignette>(true);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.48f);
            vignette.color.Override(new Color(0.02f, 0.025f, 0.04f));
        }

        void OnDestroy()
        {
            foreach (var material in shades.Values) Destroy(material);
            if (bassMesh) Destroy(bassMesh);
            if (bassFinish) Destroy(bassFinish);
            if (signal) Destroy(signal);
            if (ringTex) Destroy(ringTex);
            if (shadowProfile) Destroy(shadowProfile);
        }
    }
}
