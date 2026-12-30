using UnityEngine;

namespace D22
{
    public sealed class D22LaneWish : D22FieldWish
    {
        D22HutongLighting lane;
        Transform resident, home, neighbour, sash, feet;
        AudioSource crickets, stone;
        Vector3 previous;
        float answering, still;
        bool approached;
        public Vector3 Bench => resident.position;
        public Vector3 Home => home.position;
        public Vector3 Neighbour => neighbour.position;
        public override string Title => "02   /   再玩五分钟";
        public override string Request => Progress.Phase == WishPhase.Unmet
            ? "“今晚，D22 最后一场。”门上别着一张便条。"
            : "“我想再听一回我妈喊我。她叫我小满。”";
        public override string Recordings => Sounds(("cricket","蛐蛐"), ("scissors","磨刀"), ("pigeon","鸽哨"));
        public override string Next => !journey.ReadNote ? "先看看演出门口的便条。"
            : Progress.Phase switch
            {
                WishPhase.Unmet => "按 V，在磨刀石旁听听坐着的老太太。",
                WishPhase.Accepted => "到暗影里录下蛐蛐、磨刀和鸽哨。",
                WishPhase.Ready => "回小满的板凳边，按 E 放给她听。",
                WishPhase.Responding => "哪扇窗在喊小满？看向它按 E。也可问她再听一遍。",
                _ => "小满等到了。回到贴便条的门，按 E 进场。"
            };

        protected override void Build()
        {
            lane = FindAnyObjectByType<D22HutongLighting>();
            resident = shadow.Resident;
            var stool = Group("Xiaoman's bench", Bench - Vector3.up*.53f);
            var wood = new Color(.28f,.17f,.1f);
            Part(stool, Vector3.up*.43f, new Vector3(.42f,.07f,.85f), wood);
            foreach (int sign in new[]{-1,1})
                Part(stool, new Vector3(0,.2f,sign*.32f), new Vector3(.35f,.4f,.055f), wood);
            feet = Group("Small shoes", resident.position);
            feet.SetParent(resident, true);
            feet.localRotation = Quaternion.identity;
            foreach (int side in new[]{-1,1})
                Part(feet, new Vector3(.105f*side,-.18f,.22f), new Vector3(.11f,.105f,.23f), new Color(.23f,.045f,.034f),PrimitiveType.Sphere);
            feet.gameObject.SetActive(false);

            // L3 and R3 glazing centres in hutong-export.json (X, depth, height).
            // Sit just outside the glass and behind the original iron grilles.
            neighbour = Window("Kitchen", new Vector3(1.987f, 1.62f, 15.45f), false);
            home = Window("Xiaoman's window", new Vector3(-1.937f, 1.62f, 16.15f), true);
            home.rotation = Quaternion.Euler(0,180,0);
            bool heard = Progress.Did("evening");
            lane.Apply(heard || D22Feel.Dusk);
            if (journey.ReadNote) flow.Hunt.AfterDoor();
            if (heard)
            {
                home.gameObject.SetActive(true);
                neighbour.gameObject.SetActive(true);
                if (Progress.Fulfilled) Child();
                else Call();
            }
            else if (!journey.ReadNote) Say("门上好像有张便条。", 4);
        }

        Transform Window(string label, Vector3 position, bool target)
        {
            var frame = Group(label, position);
            Part(frame, Vector3.zero, new Vector3(.012f,.83f,1.035f), target
                ? new Color(1,.78f,.38f) : new Color(.84f,.41f,.16f));
            if (target)
            {
                sash = Group("Sliding screen", position);
                sash.SetParent(frame, true);
                Part(sash,new Vector3(-.018f,0,-.18f),new Vector3(.01f,.83f,.49f),new Color(.33f,.17f,.06f,.52f));
                Part(sash,new Vector3(-.026f,0,.064f),new Vector3(.018f,.85f,.033f),new Color(.12f,.065f,.025f));
            }
            var glow = Group("Light through the glass", position);
            glow.SetParent(frame,true);
            glow.localPosition = Vector3.left * .32f;
            var light = glow.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3.7f;
            light.color = new Color(1,.62f,.28f);
            light.intensity = 2f;
            frame.gameObject.SetActive(false);
            return frame;
        }

        protected override string ActionAt(Camera camera, bool door, bool use)
        {
            if (door)
            {
                if (!journey.ReadNote)
                {
                    if (use || !approached) { approached = true; Talk("note"); }
                    return "E  读便条";
                }
                if (Progress.Fulfilled)
                {
                    if (use) flow.LoadSpace(D22Bootstrap.SceneName);
                    return "E  进场";
                }
                if (use) Say(Next);
                return "E  看便条";
            }
            if (!journey.ReadNote) return "";
            if (Progress.Did("evening") && !Progress.Fulfilled && Near(camera, Bench, 5f))
            {
                float right = Aim(camera, Home), other = Aim(camera, Neighbour);
                if (Mathf.Max(right, other) > .87f)
                {
                    if (use)
                    {
                        if (right > other) Respond();
                        else { Kitchen(); Say("小满  这家回回都吃得早。"); }
                    }
                    return "E  是这扇吗？";
                }
            }
            if (Near(camera, Bench, 2.35f))
            {
                if (Progress.Phase == WishPhase.Ready)
                {
                    if (use) Evening();
                    return "E  放给小满听";
                }
                if (shadow.Active && Aim(camera, Bench + Vector3.up*.62f) > .35f)
                {
                    if (use)
                    {
                        if (Progress.Fulfilled) Say("小满  再玩五分钟！");
                        else if (Progress.Did("evening")) Call();
                        else if (Progress.Phase == WishPhase.Unmet) Talk("wait");
                        else Say("小满  草里的蛐蛐，磨刀的师傅，还有房顶那群鸽子。");
                    }
                    return Progress.Did("evening") && !Progress.Fulfilled ? "E  再听一次" : "E  交谈";
                }
            }
            return shadow.PendingHint() ?? "";
        }

        protected override void OnReply(string result)
        {
            if (result == "@note")
            {
                journey.ReadNote = true;
                flow.Hunt.AfterDoor();
                Say("磨刀石旁  刚才谁说再玩五分钟？", 4);
            }
            if (result == "@accept") { Progress.Accept(); Say(Next, 4); }
        }

        void Evening()
        {
            Say("小满  站我这儿听。在巷口听，什么都大。");
            After(2.6f, () => {
                crickets = Emit(Bench, flow.cricketClip, 1f, true);
                Say("小满  脚底下。你一动，它就不叫了。");
            });
            After(2.8f, () => {
                stone = Emit(lane.grindMark, flow.grindClip);
                Say("小满  磨刀师傅一走，我妈就开始切菜。");
            });
            After(2.8f, () => {
                if (stone) stone.Stop();
                Kitchen();
                neighbour.gameObject.SetActive(true);
                lane.Apply(true);
                var clips = flow.whistleClips;
                Emit(Bench + Vector3.up*3, clips != null && clips.Length > 0 ? clips[0] : flow.pigeonClip);
                Say("小满  这一群转过房顶，太阳就照不着我啦。");
            });
            After(3f, () => { Progress.Act("evening"); home.gameObject.SetActive(true); Call(); });
        }

        void Kitchen()
        {
            Emit(Neighbour,flow.touchClip,.67f);
            Emit(Neighbour,flow.touchClip,.81f,delay:.24f);
        }

        void Call()
        {
            answering = 3.3f;
            Emit(Home, flow.touchClip, .52f);
            Say("窗里  小满——",3.3f);
        }

        void Respond()
        {
            if (crickets) crickets.Stop();
            Say("窗里  小满！洗手吃饭！");
            After(2.1f, () => Say("小满  哎——"));
            After(1.6f, () => { Child(); Say("童声  再玩五分钟！",3); });
            After(2.7f, () => {
                Progress.Fulfil(0);
                Say("门里响了两下鼓棒。演出快开始了。", 4);
                var door = FindAnyObjectByType<D22Exit>().transform.position;
                Emit(door,flow.touchClip,.75f);
                Emit(door,flow.touchClip,.8f,delay:.32f);
            });
        }

        void Child()
        {
            resident.localScale = Vector3.one * .72f;
            feet.gameObject.SetActive(true);
            sash.localPosition = Vector3.forward*.38f;
        }

        protected override void Animate()
        {
            if (crickets && crickets.isPlaying)
            {
                var p = Camera.main.transform.position;
                still = (p - previous).sqrMagnitude > .00001f ? 0 : still + Time.deltaTime;
                previous = p;
                crickets.volume = still > .35f ? flow.Volume * .65f : 0;
            }
            if (feet.gameObject.activeSelf)
                feet.localRotation = Quaternion.Euler(12*Mathf.Sin(Time.time*4),0,0);
            else if (answering > 0)
            {
                answering -= Time.deltaTime;
                sash.localPosition = Vector3.forward * (.18f + .065f*Mathf.Sin(Time.time*6));
            }
        }
    }
}
