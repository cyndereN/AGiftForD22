using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static D22.D22Palette;

namespace D22
{
    internal static class D22Palette
    {
        public static readonly Color Black = new(.045f,.063f,.067f,.94f);
        public static readonly Color Cream = new(1,.949f,.82f);
        public static readonly Color Muted = new(.71f,.74f,.69f);
        public static readonly Color Mint = new(.48f,.91f,.82f);
        public static readonly Color Red = new(1,.36f,.24f);
        public static readonly Color Ink = new(.135f,.15f,.14f);
        public static readonly Color Stamp = new(.66f,.19f,.102f);
        public static readonly Color Blue = new(.075f,.33f,.35f);
        public static readonly Color Panel = new(.082f,.116f,.12f,.99f);
        public static readonly Color Key = new(.15f,.205f,.21f);
    }

    // Anchor to the viewport edges so a wide monitor doesn't push controls inwards.
    internal sealed class D22FieldHud
    {
        static readonly Vector2 TL = new(0,1), TR = new(1,1), Mid = new(.5f,.5f);
        readonly D22GameFlow flow;
        readonly D22PhantomShop sight;
        readonly Canvas canvas;
        readonly Font font;
        readonly RectTransform root, chrome, explore, paper, dialogue;
        readonly Image menu, tab, close, action, prompt, caption, meter, bar, dot, walk;
        readonly Text chapter, mode, tally, help, speech, meterLeft, meterRight;
        readonly Text paperTitle, request, state, paperCode, next, count, speaker, zh, en;
        readonly Image[] slots = new Image[D22Abilities.SlotCount], tracks = new Image[3], options = new Image[2];
        readonly Text[] keys = new Text[D22Abilities.SlotCount], names = new Text[D22Abilities.SlotCount];
        readonly Text[] trackNames = new Text[3], optionZh = new Text[2], optionEn = new Text[2];
        readonly Image[] marks = new Image[3];
        readonly Texture2D fibre;
        string flashId;
        float flashUntil;
        ID22WishView wish;
        const TextAnchor Left = TextAnchor.MiddleLeft, Right = TextAnchor.MiddleRight, Centre = TextAnchor.MiddleCenter;

        static RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h, Vector2? anchor = null)
        {
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false);
            t.gameObject.layer = parent.gameObject.layer;
            t.anchorMin = t.anchorMax = anchor ?? TL;
            t.pivot = TL;
            t.anchoredPosition = new Vector2(x,-y);
            t.sizeDelta = new Vector2(w,h);
            return t;
        }

        static Image Box(RectTransform parent, float x, float y, float w, float h, Color color, Vector2? anchor = null)
        {
            var image = Place(parent, "Panel", x,y,w,h,anchor).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        Text Type(RectTransform parent, string value, float x, float y, float w, float h, int size, Color color,
            TextAnchor alignment = Left, bool bold = false)
        {
            var label = Place(parent, "Label", x,y,w,h).gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.supportRichText = false;
            label.font = font;
            label.fontStyle = bold && size >= 24 ? FontStyle.Bold : FontStyle.Normal;
            label.fontSize = size;
            label.alignment = alignment;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = color;
            label.text = value;
            return label;
        }

        // A pair of reels, repeated on the index card and the transport display.
        static void Tape(RectTransform parent, int x, int y, Color ink, Color face)
        {
            Box(parent,x,y,42,26,ink);
            Box(parent,x+4,y+4,34,14,face);
            for (int i=0;i<2;i++)
            {
                Box(parent,x+7+20*i,y+7,8,8,ink);
                Box(parent,x+9+20*i,y+9,4,4,face);
            }
            Box(parent,x+11,y+22,20,4,face);
        }

        public D22FieldHud(D22GameFlow host)
        {
            flow = host;
            font = Resources.Load<Font>("D22Field") ?? host.uiFont;
            sight = flow.GetComponent<D22PhantomShop>();
            canvas = new GameObject("Field HUD",typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(flow.transform,false);
            canvas.gameObject.layer = LayerMask.NameToLayer("UI");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            root = (RectTransform)canvas.transform;
            chrome = Place(root,"Controls",0,0,0,0);
            chrome.anchorMax = Vector2.one;
            chrome.anchorMin = Vector2.zero;
            explore = Place(root,"Listening",0,0,0,0);
            explore.anchorMax = Vector2.one;
            explore.anchorMin = Vector2.zero;

            menu = Box(chrome,34,30,56,52,Black);
            Box(menu.rectTransform,20,16,5,20,Cream);
            Box(menu.rectTransform,31,16,5,20,Cream);
            var left = Box(explore,96,30,258,52,Black).rectTransform;
            chapter = Type(left,"",16,0,146,52,20,Cream,Left,true);
            mode = Type(left,"",155,0,88,52,17,Mint,Right);
            tab = Box(explore,-260,30,226,52,Black,TR);
            Type(tab.rectTransform,"TAB",12,0,55,52,17,Mint,Centre,true);
            Type(tab.rectTransform,"心愿纸条",74,0,91,52,19,Cream);
            tally = Type(tab.rectTransform,"",161,0,50,52,18,Cream,Right);
            var strip = Box(chrome,34,-96,550,65,Black,Vector2.zero).rectTransform;
            Tape(strip,15,20,Mint,Black);
            for (int i=0;i<slots.Length;i++)
            {
                var cell = slots[i] = Box(strip,72+68*i,5,65,55,Color.clear);
                keys[i] = Type(cell.rectTransform,D22Abilities.Slots[i].key,0,0,65,55,19,Muted,Centre);
                names[i] = Type(cell.rectTransform,"",0,18,65,33,18,Cream,Centre);
            }
            walk = Box(strip,0,0,4,65,Mint);
            prompt = Box(explore,-160,-164,320,49,Black,new Vector2(.5f,0));
            help = Type(prompt.rectTransform,"",0,0,320,49,21,Cream,Centre);
            caption = Box(root,-300,-238,600,58,Black,new Vector2(.5f,0));
            speech = Type(caption.rectTransform,"",0,0,600,58,25,Cream,Centre);
            dot = Box(explore,-3,-3,6,6,Cream,Mid);
            Box(dot.rectTransform,-1,-1,8,8,new Color(0,0,0,.35f));
            Box(dot.rectTransform,1,1,4,4,Color.white);
            // Keep the model and its advancing restoration edge unobstructed.
            meter = Box(explore,-169,30,338,69,Black,new Vector2(.5f,1));
            meterLeft = Type(meter.rectTransform,"",18,2,205,51,21,Red,Left,true);
            meterRight = Type(meter.rectTransform,"",205,3,115,50,19,Cream,Right);
            Box(meter.rectTransform,18,51,302,5,new Color(.22f,.24f,.23f));
            bar = Box(meter.rectTransform,18,51,302,5,Red);

            // Printed wish slip with grain, a tape tab and one check per recording.
            paper = Box(root,-4000,-3000,8000,6000,new Color(.013f,.024f,.025f,.66f),Mid).rectTransform;
            Box(paper,-359,-262,738,560,new Color(0,0,0,.35f),Mid);
            var sheet = Place(paper,"Paper",-370,-280,740,560,Mid);
            fibre = Paper();
            var page = sheet.gameObject.AddComponent<RawImage>();
            page.texture = fibre;
            page.raycastTarget = false;
            Box(sheet,0,0,740,7,Blue);
            Box(sheet,291,-17,161,44,new Color(.35f,.56f,.54f,.85f)).rectTransform.localRotation = Quaternion.Euler(0,0,-4);
            Tape(sheet,49,49,Blue,Cream);
            paperCode = Type(sheet,"",106,38,411,46,18,Blue,Left,true);
            var stamp = Box(sheet,556,48,131,48,Stamp).rectTransform;
            stamp.localRotation = Quaternion.Euler(0,0,5);
            state = Type(stamp,"",0,0,131,48,22,Cream,Centre,true);
            paperTitle = Type(sheet,"",47,92,628,62,38,Ink,Left,true);
            Box(sheet,50,169,640,2,Ink);
            request = Type(sheet,"",48,179,644,93,25,Ink);
            Type(sheet,"收录声音",50,276,160,34,18,Blue,Left,true);
            count = Type(sheet,"",530,276,160,34,18,Blue,Right);
            for (int i=0;i<3;i++)
            {
                var row = tracks[i] = Box(sheet,50+i*212,318,205,45,Color.clear);
                Box(row.rectTransform,0,11,23,23,Blue);
                marks[i] = Box(row.rectTransform,3,14,17,17,Cream);
                trackNames[i] = Type(row.rectTransform,"",36,0,166,45,23,Ink);
            }
            Box(sheet,50,385,640,1,new Color(.15f,.21f,.19f,.41f));
            Type(sheet,"下一步",50,406,88,54,19,Stamp,Left,true);
            next = Type(sheet,"",144,394,544,79,21,Ink);
            for (int i=0;i<40;i++) Box(sheet,50+16*i,482,9,2,new Color(.18f,.22f,.2f,.32f));
            Type(sheet,"D–22    /    FIELD NOTES",50,490,310,58,16,Blue);
            close = Box(sheet,488,496,202,46,Blue);
            Type(close.rectTransform,"TAB    收起纸条",0,0,202,46,18,Cream,Centre,true);

            dialogue = Box(root,-566,-363,1132,320,Black,new Vector2(.5f,0)).rectTransform;
            Box(dialogue,0,0,1132,4,Mint);
            speaker = Type(dialogue,"",40,20,660,42,22,Mint,Left,true);
            Type(dialogue,"ESC    返回",880,20,210,42,18,Muted,Right);
            zh = Type(dialogue,"",40,59,1052,80,28,Cream);
            en = Type(dialogue,"",40,140,1052,66,20,Muted);
            action = Box(dialogue,888,224,204,63,Blue);
            Type(action.rectTransform,"E    继续",0,0,204,63,22,Cream,Centre,true);
            for (int i=0;i<2;i++)
            {
                var opt = options[i] = Box(dialogue,40+i*536,219,516,78,Blue);
                Type(opt.rectTransform,(i+1).ToString(),4,0,60,78,23,Mint,Centre,true);
                optionZh[i] = Type(opt.rectTransform,"",66,5,437,36,22,Cream);
                optionEn[i] = Type(opt.rectTransform,"",66,39,437,32,17,Color.white);
            }
            root.gameObject.SetActive(false);
        }

        static Texture2D Paper()
        {
            var tex = new Texture2D(740,560,TextureFormat.RGB24,false) { name = "Wish slip" };
            var pixels = new Color32[tex.width*tex.height];
            var random = new System.Random(22);
            for (int i=0; i<pixels.Length; i++)
            {
                int n = random.Next(-8,8);
                pixels[i] = new Color32((byte)(241+n),(byte)(230+n),(byte)(199+n),255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }

        static bool Hit(Image image) => image.gameObject.activeInHierarchy && !D22Look.Locked &&
            Mouse.current != null && RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform,Mouse.current.position.ReadValue());

        public bool BlocksLook
        {
            get
            {
                if (!root.gameObject.activeSelf) return false;
                if (Hit(tab) || Hit(menu)) return true;
                for (int i=0;i<slots.Length;i++)
                    if (flow.Abilities.Learned(D22Abilities.Slots[i].id) && Hit(slots[i])) return true;
                return false;
            }
        }

        // Consume the same mouse event as the IMGUI minigames so a slot switch
        // cannot also count as an outside click on the newly opened panel.
        public void Input(Event ev)
        {
            if (!root.gameObject.activeSelf || ev.type != EventType.MouseDown || ev.button != 0) return;
            if (Hit(menu)) flow.Pause();
            else if (Hit(tab) || Hit(close)) wish?.ToggleNote();
            else if (Hit(action)) wish?.Answer();
            else if (Hit(options[0])) wish?.Answer(0);
            else if (Hit(options[1])) wish?.Answer(1);
            else
            {
                for (int i=0;i<slots.Length;i++)
                {
                    string id = D22Abilities.Slots[i].id;
                    if (!Hit(slots[i]) || !flow.Abilities.Learned(id)) continue;
                    flow.ToggleAbility(id);
                    ev.Use();
                    break;
                }
                return;
            }
            ev.Use();
        }

        public void Flash(string id)
        {
            flashId = id;
            flashUntil = Time.unscaledTime + 1.3f;
        }

        public void Dispose()
        {
            Object.Destroy(fibre);
            if (root) Object.Destroy(root.gameObject);
        }

        static void Show(Component component, bool enabled)
        {
            if (component.gameObject.activeSelf != enabled) component.gameObject.SetActive(enabled);
        }

        public void Refresh(bool visible, bool panel, string hint, float cooldown)
        {
            Show(canvas,visible);
            if (!visible) return;
            canvas.scaleFactor = Mathf.Min(Screen.width / 1440f,Screen.height / 900f);
            wish = flow.Shop ? flow.Shop : flow.Field ? flow.Field : null;
            bool note = wish?.Note == true, talking = wish?.Talking == true;
            bool free = !panel && !note && !talking;
            Show(chrome,!note && !talking && wish?.Leaving != true);
            Show(explore,free && wish?.Leaving != true);
            Show(dialogue,talking);
            Show(paper,note);
            Show(caption,free && !string.IsNullOrEmpty(wish?.Subtitle));
            if (note) { ReadNote(); return; }
            if (talking) { Talk(); return; }
            if (caption.gameObject.activeSelf) Fit(caption,speech,wish.Subtitle);
            if (wish?.Leaving == true) return;
            DrawBank(cooldown);
            if (panel) return;
            Show(tab,wish != null);
            tab.color = Hit(tab) ? Blue : Black;
            chapter.text = Location();
            mode.text = sight.Active ? "V   暗影" : "V   现实";
            mode.color = sight.Active ? Mint : Cream;
            if (wish != null) tally.text = Tally();
            bool recording = sight.Aiming && sight.Record01 > 0;
            bool captured = !recording && sight.Captured != null;
            Show(prompt,!recording && !string.IsNullOrEmpty(hint));
            if (prompt.gameObject.activeSelf) Fit(prompt,help,hint);
            Show(meter, recording || captured);
            if (recording || captured)
            {
                meterLeft.color = bar.color = recording ? Red : Mint;
                meterLeft.text = recording ? "REC    " + sight.TargetName : "已收录    " + sight.Captured;
                meterRight.text = recording ? $"{sight.Record01 * D22PhantomShop.RecordSeconds:0.0} / {D22PhantomShop.RecordSeconds:0.0} s"
                    : $"{D22PhantomShop.RecordSeconds:0.0} s";
                bar.rectTransform.sizeDelta = new Vector2(recording ? 302*sight.Record01 : 302,5);
            }
        }

        string Location() => flow.Shop ? "01   唱片店" : flow.Field is D22LaneWish ? "02   胡同" :
            flow.Field is D22VenueWish ? "03   Livehouse" : "D–22";

        string Tally() => wish.Progress.RecordedCount + " / " + wish.Progress.Sounds.Count;

        static void Fit(Image box, Text label, string value)
        {
            label.text = value;
            float width = Mathf.Clamp(label.preferredWidth + 54,130,1040);
            var size = new Vector2(width,box.rectTransform.sizeDelta.y);
            label.rectTransform.sizeDelta = box.rectTransform.sizeDelta = size;
            var p = box.rectTransform.anchoredPosition;
            box.rectTransform.anchoredPosition = new Vector2(-width*.5f,p.y);
        }

        void DrawBank(float cooldown)
        {
            var book = flow.Abilities;
            menu.color = Hit(menu) ? Blue : Black;
            walk.color = book.WalkHot ? Mint : Blue;
            for (int i=0;i<slots.Length;i++)
            {
                var id = D22Abilities.Slots[i].id;
                bool got = book.Learned(id);
                bool active = book.OpenId == id || (flow.Hunt.Open && D22Hunt.AbilityId(flow.Hunt.Game) == id)
                    || (flow.Stage.Open && flow.Stage.Game == id);
                bool newTake = flashId == id && Time.unscaledTime < flashUntil;
                slots[i].color = !got ? Color.clear : active || Hit(slots[i]) || newTake ? Blue : new Color(.125f,.166f,.166f);
                keys[i].color = got ? Mint : Muted;
                keys[i].rectTransform.sizeDelta = new Vector2(65,got ? 22 : 55);
                keys[i].fontSize = got ? 15 : 18;
                if (!got) { names[i].text = ""; continue; }
                float cd = id == "drink" ? cooldown : flow.Hunt.CooldownLeft(id);
                names[i].text = cd > 0 ? Mathf.CeilToInt(cd) + " s" : flow.Shop && id=="drink" ? "倒酒" : D22Abilities.Slots[i].title;
            }
        }

        void ReadNote()
        {
            var progress = wish.Progress;
            paperCode.text = "心愿纸条     /     " + Location();
            paperTitle.text = wish.Title;
            state.text = progress.Phase switch
            {
                WishPhase.Unmet => "未见面", WishPhase.Accepted => "已托付", WishPhase.Ready => "可回应",
                WishPhase.Responding => "回应中", _ => "已如愿"
            };
            request.text = wish.Request;
            count.text = Tally();
            for (int i=0;i<tracks.Length;i++)
            {
                Show(tracks[i],i < progress.Sounds.Count);
                if (i >= progress.Sounds.Count) continue;
                string id = progress.Sounds[i];
                bool got = progress.Recorded(id);
                marks[i].color = got ? Blue : Cream;
                trackNames[i].text = D22PhantomShop.SignalName(id) + (got ? "  已录" : "");
                trackNames[i].color = got ? Blue : Ink;
            }
            next.text = wish.Next;
            close.color = Hit(close) ? Ink : Blue;
        }

        void Talk()
        {
            var node = wish.Line;
            speaker.text = node.speaker;
            zh.text = node.zh;
            en.text = node.en;
            int total = node.choices?.Length ?? 0;
            Show(action,total == 0);
            action.color = Hit(action) ? new Color(.1f,.47f,.45f) : Blue;
            for (int i=0;i<options.Length;i++)
            {
                Show(options[i],i<total);
                if (i>=total) continue;
                options[i].color = Hit(options[i]) ? Blue : new Color(.13f,.2f,.205f);
                optionZh[i].text = node.choices[i].zh;
                optionEn[i].text = node.choices[i].en;
            }
        }
    }
}
