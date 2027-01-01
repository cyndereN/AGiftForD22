using System.Collections.Generic;
using UnityEngine;

namespace D22
{
    // All positions are relative to the authored counter and exit in the V4 shop.
    public sealed class D22ShopScene : MonoBehaviour
    {
        D22GameFlow flow;
        Transform boss, seated, secondCup, tea, torn, headphones, ear, album;
        Vector3 counter, keeper, seat;
        bool done;
        readonly Dictionary<Color, Material> materials = new();
        AudioSource bell, cup, sleeve, chair, tap, leftEar;
        AudioClip touch, chime, plastic, scrape;
        Transform head, listenerHead, sparePad;
        D22EchoActor listener;
        Vector3 cupRest;
        Light counterLight;
        float turning;
        public Vector3 Door { get; private set; }
        public Vector3 Bins { get; private set; }
        public Vector3 Actor => (done ? listenerHead : head).position;

        public void Build(D22RecordShop shop, D22PhantomShop sight, D22GameFlow host)
        {
            flow = host;
            boss = sight.ShopBoss;
            seated = sight.ShopListener;
            head = boss.Find("Head");
            listenerHead = seated.Find("Head");
            listener = seated.GetComponent<D22EchoActor>();
            keeper = boss.position;
            seat = seated.position;
            counter = shop.bottleSpawn.position;
            Door = FindAnyObjectByType<D22Exit>().transform.position;
            Bins = keeper + new Vector3(-1.1f, 1, -2.46f);

            var bone = new Color(.86f,.77f,.56f);
            var ink = new Color(.09f,.08f,.07f);
            var blue = new Color(.08f,.32f,.65f);
            var amber = new Color(.54f,.22f,.055f);

            Transform Cup(float x)
            {
                var root = Group("Enamel cup", transform, counter + new Vector3(x,.054f,.045f));
                Part(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.094f,.052f,.094f), bone);
                Part(root, PrimitiveType.Cylinder, new Vector3(0,.052f,0), new Vector3(.098f,.002f,.098f), blue);
                Part(root, PrimitiveType.Cylinder, new Vector3(0,.054f,0), new Vector3(.087f,.001f,.087f), ink);
                return root;
            }
            // Free strip between the price sign and the right edge of the counter.
            Cup(.465f);
            secondCup = Cup(.465f);
            secondCup.position += Vector3.forward * .16f;
            cupRest = secondCup.position;
            counterLight = Group("Restored drink", transform, counter + new Vector3(.3f,.52f,.08f))
                .gameObject.AddComponent<Light>();
            counterLight.type = LightType.Point;
            counterLight.range = 1.8f;
            counterLight.color = new Color(1,.66f,.32f);
            tea = Part(secondCup, PrimitiveType.Cylinder, new Vector3(0,.056f,0), new Vector3(.086f,.001f,.086f), amber);

            album = Group("Demo sleeve", transform, counter + new Vector3(-.194f,.034f,.01f));
            album.localRotation = Quaternion.Euler(0,-6,0);
            album.localScale = Vector3.one * .87f;
            Part(album, PrimitiveType.Cube, Vector3.zero, new Vector3(.27f,.012f,.27f), bone);
            Part(album, PrimitiveType.Cylinder, Vector3.up*.007f, new Vector3(.194f,.001f,.194f), ink);
            Part(album, PrimitiveType.Cylinder, Vector3.up*.009f, new Vector3(.067f,.001f,.067f), amber);
            Part(album, PrimitiveType.Cube, new Vector3(-.08f,.011f,-.095f), new Vector3(.137f,.003f,.038f), blue)
                .localRotation = Quaternion.Euler(0,11,0);
            torn = Group("Opened wrapper", transform, counter + new Vector3(-.37f,.04f,-.035f));
            for (int i=0; i<8; i++)
                Part(torn, PrimitiveType.Cube, new Vector3(.022f*i,0,.018f*Mathf.Sin(i)),new Vector3(.036f,.002f,.14f),
                    new Color(.9f,.94f,1,.34f)).localRotation = Quaternion.Euler(5*i,0,i%2==0?32:-32);

            headphones = Group("Listening headphones", listenerHead, listenerHead.position);
            headphones.rotation = seated.rotation;
            var trim = new Color(.49f,.32f,.16f);
            Transform Pad(float side)
            {
                var pad = Group("Ear pad", headphones, headphones.TransformPoint(.114f * side,0,0));
                Part(pad, PrimitiveType.Sphere, Vector3.zero, new Vector3(.046f,.126f,.11f), ink);
                Part(pad, PrimitiveType.Sphere, Vector3.right * (.019f * side), new Vector3(.035f,.10f,.095f), trim);
                Part(pad, PrimitiveType.Sphere, Vector3.right * (.027f * side), new Vector3(.03f,.083f,.082f), ink);
                return pad;
            }
            Pad(1);
            sparePad = Pad(-1);
            const int segments = 14;
            for (int i = 0; i < segments; i++)
            {
                float a = (i + .5f) * Mathf.PI / segments;
                var arc = new Vector3(Mathf.Cos(a)*.13f, Mathf.Sin(a)*.163f, 0);
                Part(headphones, PrimitiveType.Cube, arc, new Vector3(.011f,.031f,.033f), ink)
                    .localRotation = Quaternion.Euler(0,0,a * Mathf.Rad2Deg);
            }
            ear = Part(transform, PrimitiveType.Cylinder, counter + new Vector3(.34f,.026f,.36f) - transform.position,
                new Vector3(.14f,.025f,.14f), ink);
            Part(ear, PrimitiveType.Cylinder, Vector3.up, new Vector3(.79f,.11f,.79f), amber);

            // Separate emitters let a sleeve and the chair overlap without
            // moving a sound that is already playing.
            touch = D22Sfx.Touch();
            // Reshape the existing transient for metal, cellophane and wood.
            var impulse = new float[touch.samples];
            touch.GetData(impulse, 0);
            chime = Resonate(impulse);
            plastic = Friction(impulse, false);
            scrape = Friction(impulse, true);
            bell = Source("Door bell", Door);
            cup = Source("Enamel", counter);
            sleeve = Source("Browse", Bins);
            chair = Source("Chair", seat);
            tap = Source("Sleeve tap", counter);
            leftEar = Source("Listening", seat + Vector3.up*.7f);
        }

        public void Restore(WishPhase phase, bool shared, bool turnCup = false)
        {
            bool recorded = (int)phase >= (int)WishPhase.Ready;
            done = phase == WishPhase.Fulfilled;
            turning = turnCup ? .78f : 0;
            PoseCup(recorded && !turnCup ? 1 : 0);
            tea.gameObject.SetActive((int)phase >= (int)WishPhase.Responding);
            torn.gameObject.SetActive(done);
            album.gameObject.SetActive((int)phase >= (int)WishPhase.Responding);
            ear.gameObject.SetActive(shared && done);
            headphones.gameObject.SetActive(done);
            sparePad.gameObject.SetActive(!shared);
            listener.Listening = done;
            seated.gameObject.SetActive(done);
            boss.gameObject.SetActive(!done);
            boss.position = phase switch {
                WishPhase.Ready => new Vector3(Door.x-.42f,keeper.y,Door.z-.48f),
                WishPhase.Responding => keeper + new Vector3(-.34f,0,-1.94f),
                _ => keeper
            };
            if (phase == WishPhase.Responding)
                boss.rotation = Quaternion.LookRotation(new Vector3(.85f,0,1));
        }

        void Update()
        {
            if (turning <= 0 || D22GameFlow.InputBlocked) return;
            turning = Mathf.Max(0, turning - Time.deltaTime);
            PoseCup(1 - turning/.78f);
        }

        void PoseCup(float t)
        {
            float rise = Mathf.SmoothStep(0,1,t);
            secondCup.position = cupRest + Vector3.up * (.12f*Mathf.Sin(t*Mathf.PI));
            secondCup.localRotation = Quaternion.Euler(0,0,180 * (1-rise));
            counterLight.intensity = .94f*rise;
            counterLight.enabled = rise > 0;
        }

        Transform Group(string label, Transform parent, Vector3 position)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.position = position;
            return t;
        }

        Transform Part(Transform parent, PrimitiveType shape, Vector3 point, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(shape);
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = point;
            obj.transform.localScale = scale;
            if (!materials.TryGetValue(color, out Material material))
            {
                var shader = Shader.Find(color.a < 1f ? "D22/Signal" : "Universal Render Pipeline/Lit");
                material = new Material(shader ? shader : Shader.Find("Universal Render Pipeline/Unlit"));
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .34f);
                material.SetColor(material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color", color);
                materials.Add(color, material);
            }
            var mesh = obj.GetComponent<Renderer>();
            mesh.sharedMaterial = material;
            mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj.transform;
        }

        AudioSource Source(string label, Vector3 origin)
        {
            var source = Group(label, transform, origin).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1;
            source.maxDistance = 11;
            return source;
        }

        void Play(AudioSource source, AudioClip clip, float pitch, float gain, float delay = 0)
        {
            source.clip = clip ? clip : touch;
            source.pitch = pitch;
            source.volume = Mathf.Clamp01(D22GameFlow.ReferenceLevel * gain);
            source.PlayDelayed(delay);
        }

        AudioClip Resonate(float[] impulse)
        {
            int rate = touch.frequency;
            var data = new float[rate];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float decay = Mathf.Exp(-6*t);
                float body = Mathf.Sin(2*Mathf.PI*1470*t) + .55f*Mathf.Sin(2*Mathf.PI*2217*t);
                data[i] = .28f * body * decay + (i < impulse.Length ? impulse[i] * .38f : 0);
            }
            return Clip("Door chime", data);
        }

        AudioClip Friction(float[] impulse, bool wood)
        {
            // Stagger short overlapping grains so the foil breaks up more sharply
            // than the continuous scrape of the listening chair.
            var rng = new System.Random(wood ? 14 : 32);
            var data = new float[touch.frequency];
            float low = 0;
            for (int start = 0; start < data.Length * .82f; start += rng.Next(200, wood ? 480 : 1600))
            {
                int from = rng.Next(0, impulse.Length/5);
                int size = wood ? 2000 : 840;
                for (int i = 0; i < size; i++)
                {
                    float sample = impulse[from + i];
                    low += .13f * (sample - low);
                    data[start+i] += (wood ? low * 1.8f : sample - low) * Mathf.Sin(Mathf.PI*i/size) * .53f;
                }
            }
            return Clip(wood ? "Chair" : "Cellophane", data);
        }

        AudioClip Clip(string label, float[] samples)
        {
            var clip = AudioClip.Create(label, samples.Length, 1, touch.frequency, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Bell() => Play(bell, chime, 1, 1.4f);
        public void Clink() => Play(cup, touch, .94f, 1.8f);
        public void Browse()
        {
            sleeve.transform.position = Bins;
            Play(sleeve, plastic, .83f, 1.15f);
        }
        public void Chair() => Play(chair, scrape, .72f, 1.7f);
        public void Knock(Vector3 where)
        {
            boss.GetComponent<D22EchoActor>().LiftHand();
            tap.transform.position = where;
            Play(tap, touch, .48f, 2.2f);
        }
        public void Unwrap(bool shared)
        {
            sleeve.transform.position = counter;
            Play(sleeve, plastic, 1.16f, 1.65f);
            leftEar.spatialBlend = shared ? 0 : 1;
            leftEar.panStereo = shared ? -.68f : 0;
        }
        public void Sticks(bool shared)
        {
            Play(leftEar, touch, .68f, shared ? 1.9f : .95f);
            tap.transform.position = leftEar.transform.position;
            tap.spatialBlend = leftEar.spatialBlend;
            tap.panStereo = leftEar.panStereo;
            Play(tap, touch, .7f, shared ? 1.95f : .95f, .32f);
        }
        void OnDestroy()
        {
            foreach (var mat in materials.Values) Destroy(mat);
            if (touch) Destroy(touch);
            if (chime) Destroy(chime);
            if (plastic) Destroy(plastic);
            if (scrape) Destroy(scrape);
        }
    }
}
