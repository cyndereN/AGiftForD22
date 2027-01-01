using UnityEngine;
using UnityEngine.InputSystem;

namespace D22
{
    // Only the presentation and timers live in this scene. Facts and the
    // interrupted line belong to the current playthrough.
    public sealed class D22ShopWish : MonoBehaviour, ID22WishView
    {
        D22GameFlow flow;
        D22PhantomShop sight;
        D22RecordShop shop;
        D22ShopScene room;
        D22Wish wish;
        D22EchoDialogue conversation;
        float elapsed, subtitleTime, leaving;
        int beat;
        bool greeted, called, finishing;
        public bool Talking { get; private set; }
        public bool Note { get; private set; }
        public D22EchoLine Line => conversation.Current;
        public string Hint { get; private set; }
        public string Subtitle { get; private set; }
        public Vector3 Actor => room.Actor;
        public bool Shared => wish.Answer == 1;
        public bool Leaving => leaving > 0f;
        public D22Wish Progress => wish;
        public string Title => "老板，这张能拆吗";
        public string Request => wish.Phase == WishPhase.Unmet
            ? "“帮我问问，唱片店那人，今儿到底几点关门？”"
            : "“替我看会儿店。我也想从那头推门进来一回。”";
        public void ToggleNote()
        {
            if (Talking || Leaving || (!Note && D22GameFlow.InputBlocked)) return;
            Note = !Note;
            flow.WishModal(Note);
        }
        public string Next => wish.Phase switch
        {
            WishPhase.Unmet => sight.Active ? "去柜台找店主，按 E 交谈。" : "按 V 进入暗影，去柜台找店主。",
            WishPhase.Accepted => "在暗影里对准柜台上的酒瓶，按住 R 录满三秒。",
            WishPhase.Ready => "回到柜台的杯子旁，按 1 给客人倒一杯。",
            WishPhase.Responding => sight.Active ? "柜台外有人等你。按 E 听他说。" : "柜台外有人等你。按 V 看见他，按 E 听他说。",
            _ => "可以问问店主几点关门，或直接推门离开。"
        };

        internal void Bind(D22GameFlow host, D22RecordShop anchors, D22PhantomShop shadow,
                           D22EchoLine[] script, D22Wish progress)
        {
            flow = host;
            shop = anchors;
            sight = shadow;
            wish = progress;
            conversation = new D22EchoDialogue(script, wish);
            room = gameObject.AddComponent<D22ShopScene>();
            room.Build(anchors, shadow, host);
            room.Restore(wish.Phase, Shared);
            called = wish.Did("served");
            if (wish.Fulfilled) beat = 5;
        }

        internal void Enter()
        {
            room.Bell();
            Say("叮铃——", 2f);
        }

        void Say(string text, float seconds = 2.6f)
        {
            subtitleTime = seconds;
            Subtitle = text;
        }

        bool AtCounter(Transform viewer)
        {
            Vector3 delta = viewer.position - shop.bottleSpawn.position;
            return delta.x * delta.x + delta.z * delta.z <= 1.5f * 1.5f;
        }

        bool CanTalk(Transform viewer)
        {
            if (!sight.Active || finishing || (wish.Phase == WishPhase.Responding && !called)) return false;
            var delta = Actor - viewer.position;
            return delta.magnitude <= shop.talkRadius && Vector3.Dot(viewer.forward, delta.normalized) > .68f;
        }

        internal bool CanPour()
        {
            if (wish.Phase != WishPhase.Ready || !Camera.main) return false;
            if (AtCounter(Camera.main.transform)) return true;
            Say("靠近杯子再倒。");
            return false;
        }

        internal void OnRecord()
        {
            if (!wish.Record("drink") || wish.Phase == WishPhase.Unmet) return;
            Reveal();
        }

        void Reveal()
        {
            wish.At(null);
            room.Restore(wish.Phase, false, turnCup:true);
            room.Clink();
            room.Bell();
            Say("店主  老板，我这杯还空着呢。");
        }

        internal void OnServed()
        {
            if (!wish.Act("served")) return;
            wish.At(null);
            room.Restore(wish.Phase, false);
            room.Clink();
            elapsed = 0;
            beat = 0;
            Say("嗒。", 1.4f);
        }

        internal void Tick(Transform viewer, D22Exit exit)
        {
            elapsed += Time.deltaTime;
            subtitleTime -= Time.deltaTime;
            if (wish.Phase == WishPhase.Unmet && !greeted && sight.Active && Vector3.Distance(viewer.position, Actor) < 3.6f)
            {
                greeted = true;
                Say("店主  吃了么您？");
            }
            if (wish.Phase == WishPhase.Responding)
            {
                if (beat == 0 && elapsed >= .4f) { room.Browse(); beat++; }
                if (beat == 1 && elapsed >= 1.1f) { room.Chair(); beat++; }
                if (beat == 2 && elapsed >= 2f)
                {
                    called = true;
                    beat++;
                    room.Knock(Actor);
                    Say("店主  老板？");
                }
                if (beat == 3 && elapsed >= 6f)
                {
                    beat++;
                    room.Knock(Actor);
                    Say("店主  老板，您看这张……");
                }
            }
            if (wish.Fulfilled && !Leaving) AfterOpening();
            if (subtitleTime <= 0) Subtitle = null;
            Hint = GetHint(viewer, exit);
        }

        string GetHint(Transform viewer, D22Exit exit)
        {
            if (finishing) return "";
            if (wish.Fulfilled && exit && exit.nextScene == "D22_Hutong") return "E  推门";
            if (wish.Phase == WishPhase.Accepted && sight.AwaitingRelease) return "松开 R，重新对准酒瓶";
            if (wish.Phase == WishPhase.Accepted && sight.Aiming) return "按住 R  录音";
            if (CanTalk(viewer)) return wish.Fulfilled ? "E  询问关门时间" : "E  交谈";
            if (wish.Phase == WishPhase.Ready) return AtCounter(viewer) ? "1  倒一杯" : "";
            if (wish.Fulfilled || (wish.Phase == WishPhase.Responding && !called)) return "";
            if (wish.Phase == WishPhase.Unmet && !sight.Active && elapsed < 6f)
                return D22Look.Locked ? "WASD  走动    ·    V  暗影" : "单击画面转动视角    ·    WASD  走动    ·    V  暗影";
            return sight.Active ? "" : "V  暗影";
        }

        internal void Interact(Transform viewer, D22Exit exit)
        {
            if (finishing || Leaving) return;
            if (CanTalk(viewer) && !(wish.Phase == WishPhase.Accepted && sight.Aiming)
                && !(wish.Fulfilled && exit && exit.nextScene == "D22_Hutong"))
            {
                if (Line == null || Line.id == "door")
                    conversation.Start(wish.Phase switch {
                        WishPhase.Unmet => "hello", WishPhase.Accepted => "record",
                        WishPhase.Ready => "empty", WishPhase.Responding => "album", _ => "askClose"
                    });
            }
            else if (wish.Fulfilled && exit && exit.nextScene == "D22_Hutong")
            {
                if (wish.ClosingHeard) { Leave(); return; }
                conversation.Start("door");
            }
            else return;
            Talking = true;
            Subtitle = null;
            subtitleTime = 0;
            flow.WishModal(true);
        }

        public void Answer(int choice = -1)
        {
            if (!Talking) return;
            var result = conversation.Advance(choice);
            if (Line != null) return;
            Talking = false;
            flow.WishModal(false);
            switch (result)
            {
                case "@accept":
                    wish.Accept();
                    flow.SpawnBottle();
                    if (wish.Recorded("drink")) Reveal();
                    break;
                case "@solo": case "@share":
                    if (!wish.Fulfil(result == "@share" ? 1 : 0)) break;
                    room.Unwrap(Shared);
                    room.Restore(wish.Phase, Shared);
                    finishing = true;
                    elapsed = 0;
                    beat = 0;
                    Say("塑料纸被轻轻撕开。", 1.4f);
                    break;
                case "@heard": wish.ClosingHeard = true; break;
                case "@leave": Leave(); break;
            }
        }

        void AfterOpening()
        {
            if (beat == 0 && elapsed >= 1.5f)
            {
                room.Sticks(Shared);
                Say("笃，笃。  等会儿，我还没坐好。", 3.3f);
                beat++;
            }
            else if (beat == 1 && elapsed >= 5f)
            {
                finishing = false;
                beat++;
                Say(Shared ? "店主  这边耳机归您。" : "店主  我再听一遍。");
            }
            else if (beat == 2 && elapsed >= 8f) { beat++; room.Browse(); Say("顾客  这张我找了半年。"); }
            else if (beat == 3 && elapsed >= 12f) { beat++; Say("顾客  哎，这张可是我先挑的！"); }
            else if (beat == 4 && elapsed >= 16f) { beat++; Say("顾客  那借我听两天呗。"); }
        }

        void Leave()
        {
            wish.ClosingHeard = true;
            room.Bell();
            Subtitle = "童声  再玩五分钟！";
            Hint = "";
            leaving = 2f;
            flow.WishModal(true);
        }

        internal bool HandleOverlay(Keyboard keys)
        {
            if (Leaving)
            {
                leaving -= Time.deltaTime;
                if (!Leaving) flow.LoadSpace("D22_Hutong");
                return true;
            }
            if (keys == null) return Talking || Note;
            bool escape = keys.escapeKey.wasPressedThisFrame;
            bool tab = keys.tabKey.wasPressedThisFrame;
            if (Note)
            {
                if (tab || escape) ToggleNote();
                return true;
            }
            if (!Talking)
            {
                if (!tab || D22GameFlow.InputBlocked) return false;
                ToggleNote();
                return true;
            }
            if (escape || keys.vKey.wasPressedThisFrame)
            {
                Talking = false;
                flow.WishModal(false);
                if (keys.vKey.wasPressedThisFrame && sight.Active) sight.Toggle();
            }
            else if (keys.digit1Key.wasPressedThisFrame && Line.choices?.Length > 0) Answer(0);
            else if (keys.digit2Key.wasPressedThisFrame && Line.choices?.Length > 1) Answer(1);
            else if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Answer();
            return true;
        }
    }
}
