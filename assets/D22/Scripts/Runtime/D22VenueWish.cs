using UnityEngine;

namespace D22
{
    public sealed class D22VenueWish : D22FieldWish
    {
        readonly Transform[] tickets = new Transform[2];
        readonly Transform[] stubs = new Transform[2];
        Transform drummer, echo;
        D22Stage stage;
        Vector3 facing;
        bool greeted;
        public override string Title => "借我站一首";
        public override string Request => Progress.Phase == WishPhase.Unmet
            ? "鼓棒碰了两下。台上有人探出头来。"
            : "“帮我在底下占个地儿。能看见鼓就行。”";
        public override string Next => Progress.Phase switch
        {
            WishPhase.Unmet => shadow.Active ? "到舞台前，按 E 和戴蓝腕带的人交谈。" : "到舞台前按 V，听听戴蓝腕带的人。",
            WishPhase.Accepted => "录下吉他、贝斯和鼓，让台上留下他的声音。",
            WishPhase.Ready => "到观众席挑一张亮着的票，按 E 留位。",
            _ => Progress.Did("countIn") ? "下台，和蓝腕带的鼓手一起看演出。"
                : "上台按 E 起拍。想换位置，开演前再选另一张票。"
        };
        public Vector3 Seat(int index) => tickets[index].position;

        protected override void Build()
        {
            stage = flow.Stage;
            drummer = shadow.Drummer;
            echo = shadow.DrumEcho;
            facing = Vector3.forward;
            for (int i=0; i<2; i++)
            {
                var spot = new Vector3(i==0 ? -.87f : .72f,1.08f,i==0 ? .28f : -2.87f);
                var t = tickets[i] = Group(i==0 ? "Front row" : "Back row",spot);
                t.rotation = Quaternion.LookRotation(facing);
                var dark = new Color(.08f,.06f,.05f);
                Part(t,new Vector3(0,-.65f,0),new Vector3(.05f,1.03f,.05f),dark);
                Part(t,Vector3.zero,new Vector3(.31f,.165f,.022f),new Color(1,.8f,.48f));
                Part(t,new Vector3(-.078f,0,-.016f),new Vector3(.045f,.15f,.009f),dark);
                for (int j=0;j<4;j++) Part(t,new Vector3(j*.023f,0,-.016f),new Vector3(.009f,.095f,.01f),dark);
                stubs[i] = Part(t,new Vector3(.123f,0,-.02f),new Vector3(.068f,.17f,.035f),new Color(.03f,.72f,1));
            }
            var workLight = Group("Stage spill", stage.StageSpot + Vector3.up*2.9f).gameObject.AddComponent<Light>();
            workLight.range = 6f;
            workLight.color = new Color(1,.66f,.43f);
            workLight.intensity = 3.4f;
            StageLamp("bass", stage.BassSpot, new Color(.21f,.55f,1));
            StageLamp("guitar", stage.GuitarSpot, new Color(1,.26f,.12f));
            var kit = new Vector3(stage.DrumSpot.x,1,5.46f);
            StageLamp("drums", kit, new Color(1,.71f,.32f));
            if (Progress.Phase != WishPhase.Unmet) stage.Spawn();
            Refresh();
        }

        void StageLamp(string id, Vector3 spot, Color color)
        {
            var lamp = MemoryLight(id, spot + Vector3.up*1.85f - facing*1.2f, color, 46f, 5.7f);
            lamp.type = LightType.Spot;
            lamp.spotAngle = 64;
            lamp.innerSpotAngle = 32;
            lamp.transform.LookAt(spot);
        }

        void Refresh()
        {
            bool ready = Progress.Phase == WishPhase.Ready || Progress.Phase == WishPhase.Responding;
            bool started = Progress.Did("countIn");
            for (int i=0; i<2; i++)
            {
                tickets[i].gameObject.SetActive(ready && (!started || journey.Seat == i));
                stubs[i].gameObject.SetActive(journey.Seat == i);
            }
            echo.gameObject.SetActive(Progress.Recorded("drums"));
            Vector3 spot = stage.StageSpot - facing * .35f;
            if (Progress.Recorded("drums")) spot += Vector3.left*.73f;
            if (started) spot = Seat(journey.Seat) + Vector3.left * .57f;
            drummer.position = new Vector3(spot.x, .08f, spot.z);
            drummer.rotation = Quaternion.LookRotation(started ? facing : -facing);
        }

        public override void Recorded(string id)
        {
            base.Recorded(id);
            Refresh();
        }

        protected override void Animate()
        {
            if (echo.gameObject.activeInHierarchy)
                echo.localRotation = Quaternion.LookRotation(-facing) * Quaternion.Euler(4*Mathf.Sin(Time.time*7),0,0);
        }

        protected override string ActionAt(Camera camera, bool door, bool use)
        {
            bool atStage = stage.NearStage(camera) && Near(camera,stage.StageSpot,1.55f);
            if (Progress.Phase == WishPhase.Unmet)
            {
                if (!stage.NearIntro(camera) && !atStage) return "";
                if (!greeted)
                {
                    greeted = true;
                    TapPair();
                    Say("鼓手  等会儿，我还没坐好。");
                }
                if (!shadow.Active) return "V  暗影";
                if (use) Talk("drummer");
                return "E  听鼓手说";
            }
            if (Progress.Phase == WishPhase.Accepted) return shadow.PendingHint() ?? "";
            if (Progress.Did("countIn"))
            {
                if (!Near(camera,Seat(journey.Seat),1.65f)) return "";
                if (!shadow.Active) return "V  暗影";
                if (use) flow.LoadSpace("D22_Performance");
                return "E  一起看演出";
            }
            for (int i=0;i<2;i++)
            {
                if (!Near(camera,Seat(i),1.13f)) continue;
                if (use)
                {
                    journey.Seat = i;
                    Progress.Act("seat");
                    Refresh();
                    Emit(stage.DrumSpot, flow.Abilities.FieldLoop("drums"));
                    Say("鼓手  往边上挪半步，给你自己也留点儿地儿。");
                }
                return journey.Seat==i ? "E  再听一次" : i==0 ? "E  留前排" : "E  留后排";
            }
            if (!atStage) return "";
            if (journey.Seat < 0)
            {
                if (use) Say("鼓手  替我在台下留个位置吧。");
                return "E  交谈";
            }
            if (use) flow.AskWhy(CountIn);
            return "E  为乐队起拍";
        }

        protected override void OnReply(string result)
        {
            if (result != "@band") return;
            Progress.Accept();
            stage.Spawn();
            Say(Next);
        }

        void TapPair()
        {
            Emit(stage.DrumSpot, flow.touchClip, .72f);
            Emit(stage.DrumSpot, flow.touchClip, .74f, delay:.36f);
        }

        void CountIn()
        {
            Say("吉他手  听得见吗？");
            Emit(stage.GuitarSpot,flow.Abilities.FieldLoop("guitar"));
            After(1.6f, () => {
                Say("贝斯手  听见了，给个拍子。");
                Emit(stage.BassSpot,flow.Abilities.FieldLoop("bass"));
            });
            After(1.8f, () => { Say("你  一、二……"); TapPair(); });
            After(.78f, () => { Say("鼓手  三、四！"); TapPair(); });
            After(1.25f, () => {
                Progress.Act("countIn");
                Refresh();
                drummer.GetComponent<D22EchoActor>().LiftHand();
                Emit(stage.DrumSpot,flow.Abilities.FieldLoop("drums"));
                Say("鼓手  这儿！给你留着呢。",4);
            });
        }
    }
}
