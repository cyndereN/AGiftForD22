using System;
using System.Collections.Generic;
using UnityEngine;

namespace D22
{
    // A resolution-independent prototype UI. All story text and art come from project assets.
    public sealed class D22GameUI : MonoBehaviour
    {
        enum ScreenMode { Menu, Puzzle, Dialogue, Choices, Drink, Pause, Ending, HUD, Loading, Ability, Minigame, Conduct, Credits, Mixer }
        ScreenMode mode = ScreenMode.Menu;
        D22GameFlow flow;
        Font font;
        Texture2D poster, cover;
        GUIStyle title, body, small, button, mark, keyStyle;
        Texture2D buttonNormal, buttonHover;
        D22Line[] lines;
        D22Question question;
        Action done, back, pourAction;
        Action<int> choose;
        string heading, hint, note, loadLabel = "加载中";
        float loadProgress;
        int line, placed, sips, drag = -1, mixSlide = -1, mixArm;
        float pour, cooldown, typeT;
        bool hasDrink, pouring, typed;
        string typeZh = "", typeEn = "";
        readonly Rect[] pieces = new Rect[6];
        readonly bool[] locked = new bool[6];
        Vector2 dragOffset;
        bool abilityHeld;
        string flyingId;
        float flyT = -1;
        Vector2 flyFrom, flyTo;
        readonly Queue<string> flyQueue = new();
        D22Line[] credits;
        float creditY, creditHold;
        bool creditDone;
        public bool InCredits => mode == ScreenMode.Credits;
        public bool Developer { get; set; }
        const float Width = 1440, Height = 900;
        const float Slot = 72, SlotGap = 10;
        public string CurrentScreen => mode.ToString();
        public bool OffersLevelSkip => Developer && mode != ScreenMode.Menu && mode != ScreenMode.Loading && mode != ScreenMode.Ending;
        public int PlacedPieces => placed;
        public bool BlocksLook { get; private set; }

        public void Initialize(D22GameFlow f, Font uiFont, Texture2D p, Texture2D c)
        {
            flow = f;
            font = uiFont;
            poster = p;
            cover = c;
            Developer = Debug.isDebugBuild;
        }

        void OnDestroy()
        {
            if (buttonNormal) Destroy(buttonNormal);
            if (buttonHover) Destroy(buttonHover);
        }

        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { font = font, fontSize = 48, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            body = new GUIStyle(title) { fontSize = 30 };
            small = new GUIStyle(title) { fontSize = 19 };
            mark = new GUIStyle(title) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            keyStyle = new GUIStyle(small) { fontSize = 16, alignment = TextAnchor.UpperLeft };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 22, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            buttonNormal = new Texture2D(1, 1); buttonNormal.SetPixel(0, 0, new Color(.28f, .1f, .06f)); buttonNormal.Apply();
            buttonHover = new Texture2D(1, 1); buttonHover.SetPixel(0, 0, new Color(.43f, .16f, .09f)); buttonHover.Apply();
            button.normal.background = buttonNormal; button.hover.background = buttonHover; button.active.background = buttonHover;
            button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
            button.border = new RectOffset();
            title.normal.textColor = body.normal.textColor = small.normal.textColor = mark.normal.textColor = keyStyle.normal.textColor = new Color(.95f, .91f, .83f);
        }

        void OnGUI()
        {
            Styles();
            GUI.color = Color.white;
            if (mode == ScreenMode.Menu)
            {
                GUI.matrix = Matrix4x4.identity;
                if (cover) GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), cover, ScaleMode.ScaleAndCrop);
                else Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, .38f));
            }
            float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            if (mode != ScreenMode.HUD && mode != ScreenMode.Ability && mode != ScreenMode.Minigame && mode != ScreenMode.Menu && mode != ScreenMode.Conduct)
                Fill(new Rect(-Width, -Height, Width * 3, Height * 3), new Color(.035f, .03f, .025f, .97f));
            switch (mode)
            {
                case ScreenMode.Menu: Menu(); break;
                case ScreenMode.Puzzle: Puzzle(); break;
                case ScreenMode.Dialogue: Dialogue(); break;
                case ScreenMode.Choices: Choices(); break;
                case ScreenMode.Drink: Drink(); break;
                case ScreenMode.Pause: Pause(); break;
                case ScreenMode.Ending: Ending(); break;
                case ScreenMode.HUD: HUD(); break;
                case ScreenMode.Ability: Ability(); break;
                case ScreenMode.Minigame: Minigame(); break;
                case ScreenMode.Conduct: DrawConduct(); break;
                case ScreenMode.Credits: DrawCredits(); break;
                case ScreenMode.Loading: DrawLoading(); break;
                case ScreenMode.Mixer: DrawMixer(); break;
                default: GUI.Label(new Rect(100, 360, 1200, 120), "…", title); break;
            }
            if (OffersLevelSkip && Button(SkipRect(), "跳过关卡")) flow.SkipChapter();
            DrawFly();
            BlocksLook = PointerBlocks(GuiMouse());
            GUI.matrix = Matrix4x4.identity;
        }

        static void Fill(Rect rect, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        bool Button(Rect rect, string text) => GUI.Button(rect, text, button);

        void Menu()
        {
            GUI.Label(new Rect(90, 160, 650, 180), "A Gift\nfor D-22", new GUIStyle(title) { fontSize = 72 });
            Fill(new Rect(95, 360, 70, 4), new Color(.75f, .18f, .1f));
            if (Button(new Rect(95, 520, 360, 64), "开始")) flow.Begin();
            if (Button(new Rect(95, 604, 360, 52), "退出")) Quit();
            if (Developer && Button(new Rect(95, 672, 360, 52), "漫游")) ShowGallery();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ShowGallery()
        {
            question = new D22Question
            {
                zh = "去哪儿",
                en = "Where to",
                choices = new[]
                {
                    new D22Choice { zh = "唱片店", en = "Record shop" },
                    new D22Choice { zh = "胡同", en = "Hutong" },
                    new D22Choice { zh = "D-22", en = "D-22" },
                    new D22Choice { zh = "演出", en = "The show" },
                    new D22Choice { zh = "唱片店扫描", en = "Record shop scan" },
                    new D22Choice { zh = "胡同扫描", en = "Hutong scan" },
                    new D22Choice { zh = "桥", en = "Bridge" }
                }
            };
            choose = i => flow.LoadSpace(new[] { "D22_RecordShop", "D22_Hutong", D22Bootstrap.SceneName, "D22_Performance", "D22_RecordShopScan", "D22_HutongScan", D22BridgeBlockout.SceneName }[i]);
            ShowChoices(question, choose);
        }

        void Dialogue()
        {
            GUI.Label(new Rect(100, 250, 560, 360), Shown(lines[line].zh), body);
            GUI.Label(new Rect(780, 250, 560, 360), Shown(lines[line].en), new GUIStyle(body) { fontSize = 24 });
            Fill(new Rect(720, 260, 1, 280), new Color(.6f, .5f, .4f, .3f));
            if (!typed)
            {
                if (Button(new Rect(1030, 745, 310, 65), "跳过")) typed = true;
            }
            else if (Button(new Rect(1030, 745, 310, 65), "继续")) AdvanceDialogue();
        }

        public void AdvanceDialogue()
        {
            if (mode != ScreenMode.Dialogue || !typed) return;
            line++;
            if (line >= lines.Length) { line = lines.Length - 1; done?.Invoke(); }
            else BeginType(lines[line].zh, lines[line].en);
        }

        Rect Target(int i) => new Rect(510 + (i % 2) * 210, 155 + (i / 2) * 195, 210, 195);

        void Puzzle()
        {
            GUI.Label(new Rect(80, 40, 1260, 70), "拼回去。", body);
            for (int i = 0; i < 6; i++) Fill(Target(i), new Color(.15f, .13f, .11f));
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0)
                for (int i = 5; i >= 0; i--) if (!locked[i] && pieces[i].Contains(ev.mousePosition)) { drag = i; dragOffset = ev.mousePosition - pieces[i].position; ev.Use(); break; }
            if (drag >= 0 && ev.type == EventType.MouseDrag) { pieces[drag].position = ev.mousePosition - dragOffset; ev.Use(); }
            if (drag >= 0 && ev.type == EventType.MouseUp)
            { int i = drag; drag = -1; if (Vector2.Distance(pieces[i].center, Target(i).center) < 75) PlacePiece(i); ev.Use(); }
            for (int i = 0; i < 6; i++)
            {
                GUI.DrawTextureWithTexCoords(pieces[i], poster, new Rect((i % 2) * .5f, 1 - (i / 2 + 1) / 3f, .5f, 1f / 3));
                if (!locked[i]) GUI.Label(new Rect(pieces[i].x + 8, pieces[i].y + 8, 40, 28), (i + 1).ToString(), small);
            }
            GUI.Label(new Rect(80, 790, 500, 65), $"{placed} / 6", small);
            if (Button(new Rect(720, 780, 240, 65), "跳过")) done?.Invoke();
            if (placed == 6 && Button(new Rect(990, 780, 300, 65), "继续")) FinishPuzzle();
        }

        public void FinishPuzzle()
        {
            if (mode == ScreenMode.Puzzle && placed == 6) done?.Invoke();
        }

        public void PlacePiece(int i)
        {
            if (mode != ScreenMode.Puzzle || i < 0 || i >= 6 || locked[i]) return;
            pieces[i] = Target(i);
            locked[i] = true;
            placed++;
        }

        void Choices()
        {
            GUI.Label(new Rect(100, 65, 1220, 100), Shown(question.zh), body);
            if (!string.IsNullOrEmpty(question.en))
                GUI.Label(new Rect(100, 160, 1220, 90), Shown(question.en), small);
            if (!typed)
            {
                if (Button(new Rect(1030, 745, 310, 65), "跳过")) typed = true;
                return;
            }
            int n = question.choices.Length;
            float h = n > 3 ? 62f : 84f;
            float step = h + (n > 3 ? 8f : 14f);
            var zhStyle = new GUIStyle(body) { fontSize = n > 3 ? 22 : 26, alignment = TextAnchor.MiddleLeft };
            var enStyle = new GUIStyle(small) { fontSize = n > 3 ? 16 : 20, alignment = TextAnchor.MiddleRight };
            for (int i = 0; i < n; i++)
            {
                var choice = question.choices[i];
                var rect = new Rect(180, 262 + i * step, 1080, h);
                string en = choice == null ? "" : choice.en;
                bool both = choice != null && !string.IsNullOrEmpty(en) && en != choice.zh;
                if (GUI.Button(rect, both ? "" : choice?.zh ?? "", button)) Choose(i);
                if (!both) continue;
                GUI.Label(new Rect(rect.x + 28, rect.y, rect.width * .46f, rect.height), choice.zh, zhStyle);
                GUI.Label(new Rect(rect.x + rect.width * .46f, rect.y, rect.width * .5f - 20, rect.height), en, enStyle);
            }
        }

        public void Choose(int i)
        {
            if (mode == ScreenMode.Choices && typed && i >= 0 && i < question.choices.Length) choose?.Invoke(i);
        }

        void Drink()
        {
            Ability();
        }

        void Pause()
        {
            GUI.Label(new Rect(120, 90, 1200, 80), "暂停", title);
            flow.ReducedMotion = GUI.Toggle(new Rect(120, 280, 800, 50), flow.ReducedMotion, " 减少晃动", button);
            if (Debug.isDebugBuild)
                Developer = GUI.Toggle(new Rect(120, 200, 800, 50), Developer, " 开发者模式", button);
            GUI.Label(new Rect(120, 380, 900, 40), "音量", small);
            flow.Volume = GUI.HorizontalSlider(new Rect(120, 440, 800, 35), flow.Volume, 0, 1);
            if (Button(new Rect(120, 560, 420, 70), "继续")) done?.Invoke();
            if (Button(new Rect(580, 560, 420, 70), "菜单")) flow.LoadSpace("D22_Menu");
        }

        void Ending()
        {
            GUI.Label(new Rect(130, 220, 1180, 230), Shown(note), title);
            if (!typed)
            {
                if (Button(new Rect(520, 660, 240, 70), "跳过")) typed = true;
            }
            else if (Button(new Rect(520, 660, 360, 70), "菜单")) done?.Invoke();
        }

        void HUD()
        {
            if (flow.Shop) { WishHUD(flow.Shop); return; }
            if (flow.Field) { WishHUD(flow.Field); return; }
            DrawChrome();
            DrawSlots();
            Fill(new Rect(718, 448, 4, 4), new Color(1, 1, 1, .6f));
        }

        void WishHUD(ID22WishView shop)
        {
            var center = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            if (shop.Note)
            {
                Fill(new Rect(-Width,-Height,3*Width,3*Height), new Color(.02f,.018f,.01f,.55f));
                var paper = new Rect(415,230,610,440);
                Fill(paper, new Color(.91f,.86f,.72f));
                Fill(new Rect(646,211,148,36), new Color(.16f,.42f,.54f,.8f));
                var ink = new GUIStyle(small) { fontSize = 21 };
                ink.normal.textColor = new Color(.17f,.14f,.11f);
                var progress = shop.Progress;
                string state = progress.Phase switch {
                    WishPhase.Unmet => "未见面", WishPhase.Accepted => "已托付", WishPhase.Ready => "可回应",
                    WishPhase.Responding => "回应中", _ => "已如愿"
                };
                GUI.Label(new Rect(463,270,400,35), shop.Title, ink);
                GUI.Label(new Rect(843,270,134,35), state, new GUIStyle(ink) { alignment = TextAnchor.MiddleRight });
                Fill(new Rect(463,314,514,2), new Color(.35f,.26f,.17f,.55f));
                GUI.Label(new Rect(463,328,510,96), shop.Request, new GUIStyle(ink){fontSize=27});
                GUI.Label(new Rect(463,440,520,36), "录音    /    " + shop.Recordings, ink);
                GUI.Label(new Rect(463,483,520,84), shop.Next, ink);
                Fill(new Rect(463,581,514,1), new Color(.35f,.26f,.17f,.4f));
                GUI.Label(new Rect(463,594,520,38), "TAB   /   收起纸条", ink);
                return;
            }
            if (shop.Talking)
            {
                var node = shop.Line;
                bool choice = node.choices != null && node.choices.Length > 0;
                Fill(new Rect(160,503,1120,320), new Color(.047f,.043f,.037f,.94f));
                Fill(new Rect(160,503,6,320), new Color(.34f,.72f,.78f));
                GUI.Label(new Rect(206,520,600,38), node.speaker, small);
                GUI.Label(new Rect(1050,520,200,38), node.id == "door" || flow.Field ? "ESC  返回" : "V  离开暗影", small);
                GUI.Label(new Rect(206,559,1030,78), node.zh, new GUIStyle(body){fontSize=27});
                GUI.Label(new Rect(206,634,1030,65), node.en, small);
                if (choice)
                {
                    for (int i=0; i<node.choices.Length; i++)
                    {
                        var option = node.choices[i];
                        if (Button(new Rect(206+525*i,716,502,78), (i+1)+"    "+option.zh+"\n"+option.en))
                        { shop.Answer(i); return; }
                    }
                }
                else if (Button(new Rect(977,720,255,64),"E   继续")) shop.Answer();
                return;
            }
            if (!shop.Leaving)
            {
                DrawChrome();
                DrawSlots();
                GUI.Label(new Rect(1210,35,185,40), "Tab  心愿", center);
                Fill(new Rect(717,447,6,6), Color.white);
            }
            if (!string.IsNullOrEmpty(shop.Subtitle))
            {
                var style = new GUIStyle(center) { fontSize = 23 };
                float width = Mathf.Clamp(style.CalcSize(new GUIContent(shop.Subtitle)).x + 48, 120, 960);
                var caption = new Rect((Width - width) / 2, 675, width, 50);
                Fill(caption, new Color(.025f,.023f,.019f,.68f));
                GUI.Label(caption, shop.Subtitle, style);
            }
        }

        void Ability()
        {
            Fill(new Rect(-Width, -Height, Width * 3, Height * 3), new Color(0, 0, 0, .46f));
            DrawChrome(false);
            DrawSlots();
            var book = flow.Abilities;
            var info = D22Abilities.Info(book?.OpenId);
            Rect frame = AbilityFrame();
            Fill(frame, new Color(.08f, .075f, .07f, .98f));
            FrameBorder(frame);
            if (info != null)
            {
                GUI.Label(new Rect(frame.x + 18, frame.y + 12, 280, 28), flow.Shop && info.id == "drink" ? "给客人倒一杯" : info.title, small);
                GUI.Label(new Rect(frame.x, frame.yMax - 62, frame.width, 48), info.caption + "\n" + AbilityCaptionEn(info.id), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
            }
            if (Button(new Rect(frame.xMax - 44, frame.y + 8, 36, 36), "×")) { flow.CloseAbility(); return; }
            Rect inner = new Rect(frame.x + 28, frame.y + 52, frame.width - 56, frame.height - 128);
            DrawAbilityBody(book, inner);
            HandleAbilityPointer(book, frame, inner);
        }

        static string AbilityCaptionEn(string id)
        {
            switch (id)
            {
                case "drink": return "Tap to pour";
                case "cricket": return "Tap to call";
                case "pigeon": return "Drag to circle";
                case "scissors": return "Push it back and forth";
                case "guitar": return "Pluck or strum";
                case "bass": return "Hold and pluck";
                case "drums": return "Tap to hit";
                default: return "";
            }
        }

        void DrawAbilityBody(D22Abilities book, Rect inner)
        {
            if (book == null) return;
            switch (book.OpenId)
            {
                case "drink": DrawDrink(book, inner); break;
                case "cricket": DrawCricket(book, inner); break;
                case "pigeon": DrawPigeon(book, inner); break;
                case "scissors": DrawScissors(book, inner); break;
                case "guitar": DrawStrings(book, inner, 6, new Color(.82f, .62f, .38f)); break;
                case "bass": DrawStrings(book, inner, 4, new Color(.55f, .62f, .78f)); break;
                case "drums": DrawDrums(book, inner); break;
            }
        }

        void DrawDrink(D22Abilities book, Rect inner)
        {
            if (book.HasBottlePreview && book.BottleView)
            {
                var bottle = new Rect(inner.x + inner.width * .22f, inner.y + 8, inner.width * .56f, inner.height - 16);
                GUI.DrawTexture(bottle, book.BottleView, ScaleMode.ScaleToFit);
            }
            else DrawFallbackBottle(inner, book.BottleTilt);
        }

        void DrawFallbackBottle(Rect inner, float tilt)
        {
            Vector2 pivot = new Vector2(inner.center.x, inner.yMax - 18);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(tilt, pivot);
            Fill(new Rect(pivot.x - 28, pivot.y - 168, 56, 130), new Color(.42f, .14f, .18f));
            Fill(new Rect(pivot.x - 12, pivot.y - 220, 24, 54), new Color(.46f, .18f, .2f, .8f));
            GUI.matrix = matrix;
        }

        void DrawCricket(D22Abilities book, Rect inner)
        {
            Fill(inner, new Color(.05f, .07f, .05f));
            FrameBorder(inner);
            float pulse = .7f + book.CricketPulse * .5f;
            var cage = new Rect(inner.center.x - 70 * pulse, inner.center.y - 46 * pulse, 140 * pulse, 92 * pulse);
            FrameBorder(cage);
            Fill(new Rect(inner.center.x - 8, inner.center.y - 8 + (1 - book.CricketPulse) * 10, 16, 16), new Color(.7f + book.CricketPulse * .3f, .85f, .45f));
        }

        void DrawPigeon(D22Abilities book, Rect inner)
        {
            Fill(inner, new Color(.07f, .08f, .1f));
            float r = Mathf.Min(inner.width, inner.height) * .32f;
            Vector2 c = inner.center;
            FrameBorder(new Rect(c.x - r, c.y - r, r * 2, r * 2));
            float rad = book.PigeonAngle * Mathf.Deg2Rad;
            Vector2 p = c + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * r;
            Fill(new Rect(p.x - 8, p.y - 8, 16, 16), new Color(.9f, .86f, .7f, .4f + book.PigeonSpin));
        }

        void DrawScissors(D22Abilities book, Rect inner)
        {
            Fill(inner, new Color(.1f, .08f, .06f));
            Fill(new Rect(inner.x + 20, inner.center.y - 8, inner.width - 40, 16), new Color(.35f, .28f, .18f));
            float x = inner.x + 20 + (inner.width - 56) * book.ScissorsX;
            Fill(new Rect(x, inner.center.y - 28, 36, 56), new Color(.7f, .7f, .68f));
            if (book.ScissorsSpark > .05f)
                Fill(new Rect(x + 30, inner.center.y - 40, 10, 10), new Color(1f, .85f, .4f, book.ScissorsSpark));
        }

        void DrawStrings(D22Abilities book, Rect inner, int count, Color color)
        {
            Fill(inner, new Color(.08f, .07f, .06f));
            for (int i = 0; i < count; i++)
            {
                float x = inner.x + inner.width * (i + 1) / (count + 1f);
                bool lit = book.LitString == i;
                Fill(new Rect(x - (lit ? 3 : 1.5f), inner.y + 10, lit ? 6 : 3, inner.height - 20), lit ? Color.white : color);
            }
        }

        void DrawDrums(D22Abilities book, Rect inner)
        {
            string[] names = { "底", "军", "镲" };
            for (int i = 0; i < 3; i++)
            {
                var pad = new Rect(inner.x + i * (inner.width / 3f) + 10, inner.y + 24, inner.width / 3f - 20, inner.height - 48);
                Fill(pad, book.LitPad == i ? new Color(.55f, .2f, .12f) : new Color(.16f, .12f, .1f));
                FrameBorder(pad);
                GUI.Label(pad, names[i], mark);
            }
        }

        void HandleAbilityPointer(D22Abilities book, Rect frame, Rect inner)
        {
            if (book == null) return;
            var ev = Event.current;
            Vector2 m = ev.mousePosition;
            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                if (new Rect(frame.xMax - 44, frame.y + 8, 36, 36).Contains(m)) return;
                if (!frame.Contains(m)) { flow.CloseAbility(); ev.Use(); return; }
                abilityHeld = true;
                book.PointerDown(Norm(inner, m));
                ev.Use();
            }
            else if (abilityHeld && ev.type == EventType.MouseDrag)
            {
                book.PointerDrag(Norm(inner, m));
                ev.Use();
            }
            else if (abilityHeld && ev.type == EventType.MouseUp)
            {
                book.PointerUp();
                abilityHeld = false;
                ev.Use();
            }
        }

        static Vector2 Norm(Rect inner, Vector2 m)
        {
            return new Vector2(
                Mathf.Clamp01((m.x - inner.x) / Mathf.Max(1, inner.width)),
                Mathf.Clamp01((m.y - inner.y) / Mathf.Max(1, inner.height)));
        }

        void DrawChrome(bool showHint = true)
        {
            if (Button(new Rect(35, 28, 110, 44), "菜单")) flow.Pause();
            if (showHint && !string.IsNullOrEmpty(hint))
            {
                float w = Mathf.Clamp(small.CalcSize(new GUIContent(hint)).x + 40, 104, 680);
                var pill = new Rect((Width - w) / 2, 748, w, 42);
                Fill(pill, new Color(0, 0, 0, .5f));
                GUI.Label(pill, hint, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }
            DrawWalk();
        }

        void DrawSlots()
        {
            var book = flow.Abilities;
            for (int i = 0; i < D22Abilities.SlotCount; i++)
            {
                var info = D22Abilities.Slots[i];
                Rect box = SlotRect(i);
                bool got = book != null && book.Learned(info.id);
                bool open = (book != null && book.OpenId == info.id)
                    || (flow.Hunt != null && flow.Hunt.Open && D22Hunt.AbilityId(flow.Hunt.Game) == info.id)
                    || (flow.Stage != null && flow.Stage.Open && flow.Stage.Game == info.id);
                Fill(box, open ? new Color(.42f, .36f, .28f, .9f) : got ? new Color(.07f, .08f, .07f, .82f) : new Color(.04f, .04f, .04f, .55f));
                FrameBorder(box, got || open ? new Color(.96f, .94f, .9f, open ? 1 : .85f) : new Color(.96f, .94f, .9f, .35f));
                if (got) GUI.Label(box, flow.Shop && info.id == "drink" ? "倒" : info.mark, mark);
                float cdLeft = info.id == "drink" ? cooldown : (flow.Hunt != null ? flow.Hunt.CooldownLeft(info.id) : 0);
                if (got && cdLeft > 0)
                {
                    Fill(box, new Color(0, 0, 0, .62f));
                    GUI.Label(box, Mathf.CeilToInt(cdLeft).ToString(), mark);
                }
                GUI.Label(new Rect(box.x, box.yMax + 2, box.width, 20), info.key, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 14 });
                var ev = Event.current;
                if (got && ev.type == EventType.MouseDown && ev.button == 0 && box.Contains(ev.mousePosition))
                { flow.ToggleAbility(info.id); ev.Use(); }
            }
        }

        void DrawWalk()
        {
            var book = flow.Abilities;
            if (book == null || !book.HasWalk) return;
            Rect box = WalkRect();
            Fill(box, book.WalkHot ? new Color(.42f, .36f, .28f, .9f) : new Color(.07f, .08f, .07f, .82f));
            FrameBorder(box, book.WalkHot ? Color.white : new Color(.96f, .94f, .9f, .85f));
            GUI.Label(box, "走", mark);
        }

        void Minigame()
        {
            if (flow.Stage != null && flow.Stage.Open) { DrawStageGame(flow.Stage); return; }
            var hunt = flow.Hunt;
            if (hunt == null || !hunt.Open) { ShowHUD(); return; }
            Fill(new Rect(-Width, -Height, Width * 3, Height * 3), new Color(0, 0, 0, .46f));
            DrawChrome(false);
            DrawSlots();
            Rect frame = AbilityFrame();
            Fill(frame, new Color(.08f, .075f, .07f, .98f));
            FrameBorder(frame);
            string titleText = hunt.Game == "cricket" ? "蛐蛐" : hunt.Game == "pigeon" ? "鸽哨" : "磨刀";
            bool pigeon = hunt.Game == "pigeon";
            string caption = hunt.Game == "cricket" ? "点下去，框落下\nClick, and the box falls"
                : pigeon ? "点鸽子出音符\nTap a pigeon, a note appears\n点击音符以收集\nClick the note to collect it"
                : "拖刀过石\nDraw the knife across the stone";
            GUI.Label(new Rect(frame.x + 18, frame.y + 12, 280, 28), titleText, small);
            float captionH = pigeon ? 84f : 48f;
            GUI.Label(new Rect(frame.x, frame.yMax - captionH - 14f, frame.width, captionH), caption, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
            if (Button(new Rect(frame.xMax - 44, frame.y + 8, 36, 36), "×")) { flow.CloseHunt(); return; }
            Rect inner = new Rect(frame.x + 28, frame.y + 52, frame.width - 56, frame.height - (pigeon ? 164f : 128f));
            if (hunt.Game == "cricket") DrawCatch(hunt, inner);
            else if (hunt.Game == "pigeon") DrawPigeonGame(hunt, inner);
            else DrawGrindGame(hunt, inner);
            HandleHuntPointer(hunt, frame, inner);
        }

        void DrawStageGame(D22Stage stage)
        {
            Fill(new Rect(-Width, -Height, Width * 3, Height * 3), new Color(0, 0, 0, .46f));
            DrawChrome(false);
            DrawSlots();
            Rect frame = AbilityFrame();
            Fill(frame, new Color(.08f, .075f, .07f, .98f));
            FrameBorder(frame);
            string titleText = stage.Game == "drums" ? "鼓" : stage.Game == "guitar" ? "吉他" : "贝斯";
            string caption = stage.Game == "drums" ? "点鼓\nTap the drums"
                : stage.Game == "guitar" ? "扫过六根弦\nSweep the six strings"
                : "按住走到头\nHold it and carry it to the end";
            GUI.Label(new Rect(frame.x + 18, frame.y + 12, 280, 28), titleText, small);
            GUI.Label(new Rect(frame.x, frame.yMax - 62, frame.width, 48), caption, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
            if (Button(new Rect(frame.xMax - 44, frame.y + 8, 36, 36), "×")) { flow.CloseStage(); return; }
            Rect inner = new Rect(frame.x + 28, frame.y + 52, frame.width - 56, frame.height - 128);
            if (stage.Game == "drums") DrawDrumGame(stage, inner);
            else if (stage.Game == "guitar") DrawGuitarGame(stage, inner);
            else DrawBassGame(stage, inner);
            HandleStagePointer(stage, frame, inner);
        }

        void DrawDrumGame(D22Stage stage, Rect inner)
        {
            Fill(inner, new Color(.1f, .07f, .06f));
            Vector2 m = Event.current.mousePosition;
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = stage.MolePos(i);
                float up = stage.Mole == i ? stage.MoleUp : 0;
                var hole = new Rect(inner.x + p.x * inner.width - 28, inner.y + p.y * inner.height - 10, 56, 28);
                Fill(hole, new Color(.05f, .04f, .04f));
                if (up > .05f)
                {
                    var drum = new Rect(hole.x, hole.y - 34 * up, 56, 36);
                    Fill(drum, new Color(.62f, .16f, .1f));
                    FrameBorder(drum);
                }
            }
            if (inner.Contains(m))
            {
                Fill(new Rect(m.x - 3, m.y - 46, 6, 40), new Color(.86f, .78f, .62f));
                Fill(new Rect(m.x - 8, m.y - 54, 16, 12), new Color(.9f, .84f, .7f));
            }
        }

        void DrawGuitarGame(D22Stage stage, Rect inner)
        {
            Fill(inner, new Color(.08f, .07f, .06f));
            for (int i = 0; i < 6; i++)
            {
                float x = inner.x + inner.width * (i + 1) / 7f;
                Fill(new Rect(x - 1.5f, inner.y + 16, 3, inner.height - 32), new Color(.82f, .62f, .38f));
            }
        }

        void DrawBassGame(D22Stage stage, Rect inner)
        {
            Fill(inner, new Color(.06f, .07f, .1f));
            var lane = new Rect(inner.x + 16, inner.center.y - 18, inner.width - 32, 36);
            Fill(lane, new Color(.16f, .2f, .3f));
            FrameBorder(lane);
            float x = lane.x + lane.width * Mathf.Clamp01(stage.Walker);
            Fill(new Rect(x - 10, lane.y - 8, 20, lane.height + 16), new Color(.72f, .8f, .95f));
        }

        void HandleStagePointer(D22Stage stage, Rect frame, Rect inner)
        {
            var ev = Event.current;
            Vector2 n = Norm(inner, ev.mousePosition);
            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                if (new Rect(frame.xMax - 44, frame.y + 8, 36, 36).Contains(ev.mousePosition)) return;
                if (!frame.Contains(ev.mousePosition)) { flow.CloseStage(); ev.Use(); return; }
                stage.Pointer(n, true, false, false);
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag)
            {
                stage.Pointer(n, false, true, false);
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp)
            {
                stage.Pointer(n, false, false, true);
                ev.Use();
            }
        }

        void DrawCatch(D22Hunt hunt, Rect inner)
        {
            Fill(inner, new Color(.06f, .08f, .05f));
            Vector2 m = Event.current.mousePosition;
            Vector2 n = Norm(inner, m);
            if (!hunt.Dropping && inner.Contains(m)) hunt.AimTrap(n);
            Vector2 c = hunt.Dropping || !inner.Contains(m) ? hunt.Trap : n;
            float fall = hunt.Dropping ? Mathf.Pow(Mathf.Clamp01(hunt.DropLeft / D22Hunt.DropTime), 2) * 78 : 0;
            float w = D22Hunt.TrapSize * inner.width;
            float h = D22Hunt.TrapSize * inner.height;
            var box = new Rect(inner.x + c.x * inner.width - w * .5f, inner.y + c.y * inner.height - h * .5f - fall, w, h);
            Fill(box, hunt.Dropping ? new Color(.9f, .85f, .4f, .16f) : new Color(1, 1, 1, .05f));
            FrameBorder(box, hunt.Dropping ? new Color(1f, .92f, .45f) : new Color(.9f, .85f, .5f, .85f));
            Vector2 bug = new Vector2(inner.x + hunt.Bug.x * inner.width, inner.y + hunt.Bug.y * inner.height);
            Fill(new Rect(bug.x - 10, bug.y - 10, 20, 20), new Color(.75f, .9f, .35f));
        }

        void DrawPigeonGame(D22Hunt hunt, Rect inner)
        {
            Fill(inner, new Color(.07f, .09f, .12f));
            foreach (var b in hunt.Birds)
            {
                var p = new Rect(inner.x + b.pos.x * inner.width - 28, inner.y + b.pos.y * inner.height - 16, 56, 32);
                Fill(p, new Color(.9f, .88f, .8f));
            }
            foreach (var n in hunt.Notes)
            {
                var p = new Rect(inner.x + n.pos.x * inner.width - 16, inner.y + n.pos.y * inner.height - 18, 32, 36);
                GUI.color = new Color(1, 1, .7f, Mathf.Clamp01(n.life));
                GUI.Label(p, "♪", mark);
                GUI.color = Color.white;
            }
        }

        void DrawGrindGame(D22Hunt hunt, Rect inner)
        {
            Fill(inner, new Color(.1f, .08f, .06f));
            var stone = new Rect(inner.x + inner.width * .08f, inner.y + inner.height * .28f, inner.width * .84f, inner.height * .5f);
            Fill(stone, new Color(.35f, .32f, .26f));
            FrameBorder(stone);
            Vector2 k = new Vector2(inner.x + hunt.Knife.x * inner.width, inner.y + hunt.Knife.y * inner.height);
            Fill(new Rect(k.x - 84, k.y - 16, 168, 32), new Color(.75f, .75f, .72f));
        }

        void HandleHuntPointer(D22Hunt hunt, Rect frame, Rect inner)
        {
            var ev = Event.current;
            Vector2 n = Norm(inner, ev.mousePosition);
            if (ev.type == EventType.MouseDown && ev.button == 0)
            {
                if (new Rect(frame.xMax - 44, frame.y + 8, 36, 36).Contains(ev.mousePosition)) return;
                if (!frame.Contains(ev.mousePosition)) { flow.CloseHunt(); ev.Use(); return; }
                hunt.Pointer(n, true, false, false);
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag)
            {
                hunt.Pointer(n, false, true, false);
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp)
            {
                hunt.Pointer(n, false, false, true);
                ev.Use();
            }
        }

        void DrawFly()
        {
            if (flyT < 0 || string.IsNullOrEmpty(flyingId)) return;
            var info = D22Abilities.Info(flyingId);
            if (info == null) return;
            float pop = Mathf.Clamp01(flyT / .46f);
            float travel = Mathf.Clamp01((flyT - .68f) / .62f);
            Vector2 pos = travel <= 0 ? flyFrom : Vector2.Lerp(flyFrom, flyTo, travel);
            float scale = travel <= 0 ? Mathf.Lerp(.15f, 1.75f, pop) : Mathf.Lerp(1.75f, .78f, travel);
            var rect = new Rect(pos.x - 36 * scale, pos.y - 36 * scale, 72 * scale, 72 * scale);
            GUI.Label(rect, info.mark, new GUIStyle(mark) { fontSize = Mathf.RoundToInt(34 * scale) });
        }

        public void PlayLearnFly(string id)
        {
            if (D22Abilities.Info(id) == null) return;
            flyQueue.Enqueue(id);
            if (flyT < 0) NextFly();
        }

        void NextFly()
        {
            if (flyQueue.Count == 0) { flyingId = null; flyT = -1; return; }
            flyingId = flyQueue.Dequeue();
            flyT = 0;
            flyFrom = new Vector2(Width * .5f, Height * .5f);
            flyTo = flyingId == "walk" ? WalkRect().center : SlotRect(IndexOf(flyingId)).center;
            if (flow.ReducedMotion) flyT = 2;
        }

        float conductHintUntil;

        void DrawConduct()
        {
            if (flow.Listening)
            {
                if (Time.unscaledTime < conductHintUntil)
                    GUI.Label(new Rect(560,760,320,44), "Tab  参与演奏", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                return;
            }
            var arranged = flow.Mixer;
            if (arranged != null && arranged.Conducting)
            {
                DrawOwnConduct(arranged);
                return;
            }
            var song = flow.Conductor;
            if (song == null) return;
            Fill(new Rect(0, 0, Width, Height), new Color(0, 0, 0, .34f));
            Vector2 c = new Vector2(Width * .5f, Height * .44f);
            const float radius = 214;
            FillDisc(c, radius + 28, new Color(0, 0, 0, .62f));
            var ring = song.Flash > .05f ? Color.white : new Color(.95f, .9f, .8f, .7f);
            for (int i = 0; i < 80; i++)
            {
                Vector2 p = OnRing(c, i / 80f * 360f, radius);
                Fill(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), ring);
            }
            int dots = Mathf.Clamp(song.Dots, 2, 5);
            for (int b = 0; b < dots; b++)
            {
                float deg = (b + 1) * (360f / dots) % 360f;
                bool hot = song.Approach == b;
                float s = hot ? 12f + song.Near * 10f : 9f;
                Vector2 p = OnRing(c, deg, radius);
                Fill(new Rect(p.x - s * .5f, p.y - s * .5f, s, s), hot ? Color.white : new Color(.95f, .9f, .8f, .95f));
            }
            for (int i = 3; i <= 16; i++)
            {
                Vector2 p = OnRing(c, song.Angle, radius * i / 16f);
                float w = i == 16 ? 12 : 5;
                Fill(new Rect(p.x - w * .5f, p.y - w * .5f, w, w), Color.white);
            }
            Fill(new Rect(c.x - 7, c.y - 7, 14, 14), Color.white);
            var info = D22Abilities.Slots[Mathf.Clamp(song.Cue, 1, D22Abilities.Slots.Length - 1)];
            var keyStyleBig = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 72 };
            GUI.Label(new Rect(c.x - 180, c.y - 78, 360, 84), info.key, keyStyleBig);
            GUI.Label(new Rect(c.x - 220, c.y + 6, 440, 40), info.title, new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(180, 760, Width - 360, 36), "到拍子上，按 2 3 4 5 6 7", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }

        void DrawOwnConduct(D22LoftMixer mix)
        {
            Fill(new Rect(0, 0, Width, Height), new Color(0, 0, 0, .34f));
            Vector2 c = new Vector2(Width * .5f, Height * .44f);
            const float radius = 214;
            FillDisc(c, radius + 28, new Color(0, 0, 0, .62f));
            var ring = mix.SongFlash > .05f ? Color.white : new Color(.95f, .9f, .8f, .7f);
            for (int i = 0; i < 80; i++)
            {
                Vector2 p = OnRing(c, i / 80f * 360f, radius);
                Fill(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), ring);
            }
            int due = 0;
            for (int b = 0; b < D22LoftMixer.Steps; b++)
            {
                bool on = mix.ChartStep(b);
                bool now = mix.SongStep == b;
                float s = now ? 12f + mix.SongPulse * 10f : on ? 9f : 5f;
                Vector2 p = OnRing(c, b * (360f / D22LoftMixer.Steps), radius);
                var color = now ? Color.white : on ? new Color(.95f, .9f, .8f, .95f) : new Color(.95f, .9f, .8f, .28f);
                Fill(new Rect(p.x - s * .5f, p.y - s * .5f, s, s), color);
            }
            for (int i = 0; i < D22LoftMixer.Tracks; i++) if (mix.Due(i)) due++;
            if (!mix.Holes)
                GUI.Label(new Rect(c.x - 220, c.y - 28, 440, 56), "先听这一圈", new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 42 });
            else if (due == 0)
                GUI.Label(new Rect(c.x - 220, c.y - 28, 440, 56), "空拍", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
            else
            {
                float gap = due > 2 ? 150f : 220f;
                float x = c.x - (due - 1) * gap * .5f;
                int shown = 0;
                var keyStyleBig = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = due > 2 ? 48 : 72 };
                for (int i = 0; i < D22LoftMixer.Tracks; i++)
                {
                    if (!mix.Due(i)) continue;
                    var info = D22Abilities.Info(mix.SongId(i));
                    if (info == null) continue;
                    float at = x + shown * gap;
                    GUI.Label(new Rect(at - 90, c.y - 78, 180, 84), info.key, keyStyleBig);
                    GUI.Label(new Rect(at - 90, c.y + 6, 180, 40), info.title, new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
                    shown++;
                }
            }
            string hint = mix.Holes ? "这一声扣给你，按对应的数字键" : "下一圈每拍只扣掉一声";
            GUI.Label(new Rect(180, 760, Width - 360, 36), hint, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }

        void DrawCredits()
        {
            if (credits == null) return;
            float y = creditY;
            for (int i = 0; i < credits.Length; i++)
            {
                var line = credits[i];
                bool head = i == 0;
                float h = CreditStep(i, line);
                if (y < Height + 40 && y > -h)
                {
                    if (head)
                        GUI.Label(new Rect(80, y, Width - 160, 72), line.zh, new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 56 });
                    else
                    {
                        GUI.Label(new Rect(80, y, Width - 160, 40), line.zh, new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
                        if (!string.IsNullOrEmpty(line.en) && line.en != line.zh)
                            GUI.Label(new Rect(80, y + 38, Width - 160, 30), line.en, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                    }
                }
                y += h;
            }
        }

        void TickCredits()
        {
            if (mode != ScreenMode.Credits || creditDone || credits == null) return;
            float bottom = creditY;
            for (int i = 0; i < credits.Length; i++) bottom += CreditStep(i, credits[i]);
            if (bottom < Height * .36f)
            {
                creditHold += Time.unscaledDeltaTime;
                if (creditHold > 1.8f)
                {
                    creditDone = true;
                    done?.Invoke();
                }
                return;
            }
            creditY -= 54f * Time.unscaledDeltaTime;
        }

        static float CreditStep(int i, D22Line line)
        {
            if (i == 0) return 130;
            bool both = line != null && !string.IsNullOrEmpty(line.en) && line.en != line.zh;
            return both ? 112 : 82;
        }

        static void FillDisc(Vector2 c, float r, Color color)
        {
            const int rows = 36;
            float thick = (2 * r) / rows + 1.5f;
            for (int i = 0; i < rows; i++)
            {
                float y = -r + (2 * r) * i / (rows - 1);
                float x = Mathf.Sqrt(Mathf.Max(0, r * r - y * y));
                Fill(new Rect(c.x - x, c.y + y - thick * .5f, x * 2, thick), color);
            }
        }

        static Vector2 OnRing(Vector2 c, float deg, float r)
        {
            float rad = deg * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad)) * r;
        }

        void Update()
        {
            TickType();
            TickCredits();
            if (flyT < 0) return;
            flyT += Time.unscaledDeltaTime;
            if (flyT > 1.4f) NextFly();
        }

        void BeginType(string zh, string en)
        {
            typeZh = zh ?? "";
            typeEn = en ?? "";
            typeT = 0;
            typed = typeZh.Length == 0 && typeEn.Length == 0;
        }

        string Shown(string full)
        {
            if (typed || string.IsNullOrEmpty(full)) return full ?? "";
            int steps = Mathf.Max(typeZh.Length, typeEn.Length, 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(typeT / .026f), 0, steps);
            int n = Mathf.CeilToInt(full.Length * i / (float)steps);
            return full.Substring(0, Mathf.Clamp(n, 0, full.Length));
        }

        void TickType()
        {
            if (typed) return;
            if (mode != ScreenMode.Dialogue && mode != ScreenMode.Choices && mode != ScreenMode.Ending) return;
            typeT += Time.unscaledDeltaTime;
            int steps = Mathf.Max(typeZh.Length, typeEn.Length);
            if (steps <= 0 || typeT / .026f >= steps) typed = true;
        }

        static int IndexOf(string id)
        {
            for (int i = 0; i < D22Abilities.Slots.Length; i++) if (D22Abilities.Slots[i].id == id) return i;
            return 0;
        }

        static Rect SlotRect(int i) => new Rect(36 + i * (Slot + SlotGap), 808, Slot, Slot);
        static Rect WalkRect() => new Rect(1330, 800, 80, 80);
        static Rect AbilityFrame() => new Rect((Width - 440) / 2, Height * .46f - 220, 440, 440);
        static Rect MenuRect() => new Rect(35, 28, 110, 44);
        static Rect SkipRect() => new Rect(160, 28, 150, 44);
        static Rect HintRect() => new Rect(470, 748, 500, 42);
        static Rect InteractRect() => new Rect(500, 690, 440, 50);

        Vector2 GuiMouse()
        {
            var ev = Event.current;
            return ev != null ? ev.mousePosition : Vector2.zero;
        }

        bool PointerBlocks(Vector2 m)
        {
            if (mode == ScreenMode.Mixer) return true;
            if (mode == ScreenMode.Ability && AbilityFrame().Contains(m)) return true;
            if (MenuRect().Contains(m)) return true;
            if (OffersLevelSkip && SkipRect().Contains(m)) return true;
            if (WalkRect().Contains(m)) return true;
            for (int i = 0; i < D22Abilities.SlotCount; i++) if (SlotRect(i).Contains(m)) return true;
            if (mode == ScreenMode.Minigame && AbilityFrame().Contains(m)) return true;
            return false;
        }

        static void FrameBorder(Rect rect) => FrameBorder(rect, new Color(.96f, .94f, .9f, .88f));
        static void FrameBorder(Rect rect, Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, 1), color);
            Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), color);
            Fill(new Rect(rect.x, rect.y, 1, rect.height), color);
            Fill(new Rect(rect.xMax - 1, rect.y, 1, rect.height), color);
        }

        public void ShowMenu() => mode = ScreenMode.Menu;
        public void ShowLoading(string label = "加载中")
        {
            loadLabel = string.IsNullOrEmpty(label) ? "加载中" : label;
            loadProgress = 0f;
            mode = ScreenMode.Loading;
        }

        public void SetLoadProgress(float value) => loadProgress = Mathf.Clamp01(value);

        void DrawLoading()
        {
            Fill(new Rect(-Width, -Height, Width * 3, Height * 3), new Color(.02f, .018f, .016f, 1f));
            var label = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, fontSize = 42 };
            GUI.Label(new Rect(220, 360, 1000, 64), loadLabel, label);
            var track = new Rect(420, 470, 600, 8);
            Fill(track, new Color(1f, 1f, 1f, .16f));
            Fill(new Rect(track.x, track.y, track.width * loadProgress, track.height), new Color(.95f, .91f, .83f, .95f));
        }
        public void ShowHUD() { mode = ScreenMode.HUD; abilityHeld = false; }
        public void ShowMixer() { mode = ScreenMode.Mixer; abilityHeld = false; mixSlide = -1; mixArm = 0; }

        static Rect MixChip(int index, int count)
        {
            const float w = 112f, gap = 10f;
            float row = count * w + Mathf.Max(0, count - 1) * gap;
            return new Rect((Width - row) * 0.5f + index * (w + gap), 58f, w, 36f);
        }

        static Rect MixCard(int index) => new Rect(150f, 112f + index * 164f, 1140f, 156f);

        static Rect MixStep(Rect card, int step) => new Rect(card.x + 18f + step * 42f, card.y + 46f, 34f, 28f);

        static Rect MixMute(Rect card) => new Rect(card.xMax - 96f, card.y + 10f, 80f, 28f);

        static bool MixOnSliders(Rect card, Vector2 mouse) => new Rect(card.x, card.y + 82f, card.width, 70f).Contains(mouse);

        void DrawMixer()
        {
            var sub = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            var nameStyle = new GUIStyle(small) { fontSize = 22, alignment = TextAnchor.MiddleLeft };
            var chipStyle = new GUIStyle(small) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            var tiny = new GUIStyle(small) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
            var orange = new Color(.93f, .48f, .32f, 1f);
            GUI.Label(new Rect(160, 18, 1120, 28), "选四个声音放进去。八拍循环。背景音乐先停着。", sub);
            var mixer = flow != null ? flow.Mixer : null;
            int count = mixer != null ? mixer.Count : 0;
            var ev = Event.current;
            if (mixer != null && ev != null && ev.type == EventType.MouseDown && ev.button == 0)
            {
                for (int i = 0; i < count; i++)
                    if (MixChip(i, count).Contains(ev.mousePosition))
                    {
                        mixer.Place(mixArm, mixer.IdAt(i));
                        if (mixer.TrackOn(mixArm))
                            for (int slot = 0; slot < D22LoftMixer.Tracks; slot++)
                                if (!mixer.TrackOn(slot)) { mixArm = slot; break; }
                        ev.Use();
                        break;
                    }
                if (ev.type == EventType.MouseDown)
                    for (int i = 0; i < D22LoftMixer.Tracks; i++)
                    {
                        var card = MixCard(i);
                        if (!card.Contains(ev.mousePosition) || MixOnSliders(card, ev.mousePosition)) continue;
                        mixArm = i;
                        if (MixMute(card).Contains(ev.mousePosition)) mixer.ToggleMute(i);
                        else
                            for (int s = 0; s < D22LoftMixer.Steps; s++)
                                if (MixStep(card, s).Contains(ev.mousePosition)) { mixer.ToggleStep(i, s); break; }
                        ev.Use();
                        break;
                    }
            }
            if (count == 0)
                GUI.Label(new Rect(160, 58, 1120, 36), "还没有录到声音。", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontSize = 24 });
            for (int i = 0; i < count; i++)
            {
                var chip = MixChip(i, count);
                bool seated = mixer.Seated(mixer.IdAt(i));
                Fill(chip, seated ? orange : new Color(.22f, .2f, .18f, 1f));
                var ink = new GUIStyle(chipStyle);
                ink.normal.textColor = seated ? new Color(.12f, .08f, .06f) : new Color(.95f, .91f, .83f);
                GUI.Label(chip, mixer.Label(i), ink);
            }
            if (mixer == null) return;
            for (int i = 0; i < D22LoftMixer.Tracks; i++)
            {
                var card = MixCard(i);
                bool armed = i == mixArm;
                Fill(card, new Color(.1f, .09f, .085f, .96f));
                if (armed) Fill(new Rect(card.x, card.y, 4f, card.height), orange);
                GUI.Label(new Rect(card.x + 18f, card.y + 8f, 420f, 32f), mixer.TrackText(i), nameStyle);
                var mute = MixMute(card);
                bool muted = mixer.Muted(i);
                Fill(mute, muted ? orange : new Color(.2f, .18f, .17f, 1f));
                var muteInk = new GUIStyle(tiny) { alignment = TextAnchor.MiddleCenter };
                muteInk.normal.textColor = muted ? new Color(.12f, .08f, .06f) : new Color(.95f, .91f, .83f);
                GUI.Label(mute, "Mute", muteInk);
                for (int s = 0; s < D22LoftMixer.Steps; s++)
                {
                    var step = MixStep(card, s);
                    bool lit = mixer.StepOn(i, s);
                    bool now = mixer.Sequencing && mixer.Playhead == s;
                    Fill(step, lit ? orange : new Color(.2f, .18f, .17f, 1f));
                    if (now) FrameBorder(step, new Color(.95f, .91f, .83f, .95f));
                }
                float level = Knob(new Rect(card.x + 18f, card.y + 86f, 520f, 26f), "Level", mixer.Level(i), i * 4, orange, tiny);
                float drive = Knob(new Rect(card.x + 560f, card.y + 86f, 520f, 26f), "Drive", mixer.Drive(i), i * 4 + 1, orange, tiny);
                float room = Knob(new Rect(card.x + 18f, card.y + 118f, 520f, 26f), "Room", mixer.Room(i), i * 4 + 2, orange, tiny);
                float tone = Knob(new Rect(card.x + 560f, card.y + 118f, 520f, 26f), "Tone", mixer.Tone(i), i * 4 + 3, orange, tiny);
                if (!Mathf.Approximately(level, mixer.Level(i))) mixer.SetLevel(i, level);
                if (!Mathf.Approximately(drive, mixer.Drive(i))) mixer.SetDrive(i, drive);
                if (!Mathf.Approximately(room, mixer.Room(i))) mixer.SetRoom(i, room);
                if (!Mathf.Approximately(tone, mixer.Tone(i))) mixer.SetTone(i, tone);
            }
            if (Button(new Rect(570, 790, 300, 48), "离开")) flow.Mixer?.ClosePanel();
        }

        float Knob(Rect row, string caption, float value, int id, Color orange, GUIStyle tiny)
        {
            GUI.Label(new Rect(row.x, row.y, 72f, row.height), caption, tiny);
            var track = new Rect(row.x + 78f, row.center.y - 3f, row.width - 92f, 6f);
            var ev = Event.current;
            bool hot = mixSlide == id;
            if (ev != null && ev.button == 0 && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
            {
                bool hit = ev.type == EventType.MouseDown && track.Contains(ev.mousePosition);
                if (hit) mixSlide = id;
                if (mixSlide == id && (hit || ev.type == EventType.MouseDrag))
                {
                    value = Mathf.Clamp01((ev.mousePosition.x - track.x) / track.width);
                    ev.Use();
                }
            }
            if (ev != null && ev.type == EventType.MouseUp && hot) mixSlide = -1;
            Fill(track, new Color(.28f, .26f, .24f, 1f));
            Fill(new Rect(track.x, track.y, track.width * value, track.height), orange);
            Fill(new Rect(track.x + track.width * value - 7f, track.center.y - 7f, 14f, 14f), orange);
            return value;
        }
        public void UpdateHUD(string h, bool has, int s, float cd) { hint = h; hasDrink = has; sips = s; cooldown = cd; }
        public void ShowDialogue(string titleText, D22Line[] l, Action a)
        {
            heading = titleText; lines = l; line = 0; done = a; mode = ScreenMode.Dialogue;
            if (l == null || l.Length == 0) { typed = true; a(); return; }
            BeginType(l[0].zh, l[0].en);
        }
        public void ShowPuzzle(Action a)
        {
            done = a; placed = 0; drag = -1; mode = ScreenMode.Puzzle;
            for (int i = 0; i < 6; i++) { locked[i] = false; pieces[i] = new Rect(i % 2 == 0 ? 110 : 1110, 165 + (i / 2) * 200, 210, 195); }
        }
        public void ShowChoices(D22Question q, Action<int> a)
        {
            question = q; choose = a; mode = ScreenMode.Choices;
            BeginType(q?.zh, q?.en);
        }
        public void ShowDrink(Action a, Action b) { pourAction = a; back = b; pour = 0; pouring = false; mode = ScreenMode.Drink; }
        public void ShowAbility() { mode = ScreenMode.Ability; abilityHeld = false; }
        public void ShowMinigame() { mode = ScreenMode.Minigame; abilityHeld = false; }
        public void ShowConduct()
        {
            mode = ScreenMode.Conduct;
            abilityHeld = false;
            conductHintUntil = Time.unscaledTime + 5;
        }
        public void ShowCredits(D22Line[] lines, Action a)
        {
            if (lines == null || lines.Length == 0) { a?.Invoke(); return; }
            credits = lines;
            creditY = Height + 30;
            creditHold = 0;
            creditDone = false;
            done = a;
            mode = ScreenMode.Credits;
        }
        public void DisableDrink() => pouring = true;
        public void SetPour(float p) => pour = p;
        public void ShowPause(Action a) { done = a; mode = ScreenMode.Pause; }
        public void ShowEnding(string n, Action a) { note = n; done = a; mode = ScreenMode.Ending; BeginType(n, ""); }
    }
}
