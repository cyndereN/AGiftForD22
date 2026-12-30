using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace D22.Editor
{
    // Unity -batchmode -projectPath ... -executeMethod D22.Editor.D22ShopCheck.Run
    // No -quit: the runner exits after both asynchronous scene transitions.
    [InitializeOnLoad]
    public static class D22ShopCheck
    {
        const string Pending = "D22.ShopCheck";
        static Keyboard keyboard;
        static bool started;
        static double deadline;

        static D22ShopCheck()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Pending, false)) return;
            Watch();
        }

        public static void RunStory()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode only.");
            SessionState.SetBool(Pending+".story", true);
            Run();
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode only.");
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/D22/Scenes/D22_Menu.unity");
            EditorSceneManager.playModeStartScene = menu;
            SessionState.SetBool(Pending, true);
            Watch();
            EditorApplication.EnterPlaymode();
        }

        static void Watch()
        {
            deadline = EditorApplication.timeSinceStartup + 320;
            EditorApplication.update -= Pump;
            EditorApplication.update += Pump;
            Application.logMessageReceived -= Report;
            Application.logMessageReceived += Report;
        }

        static void Report(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error)
                End(false, message);
        }

        static void Pump()
        {
            if (EditorApplication.timeSinceStartup > deadline) { End(false, "Timed out"); return; }
            var f = D22GameFlow.Instance;
            if (started || !EditorApplication.isPlaying || !f || !f.UI) return;
            started = true;
            f.StartCoroutine(Check(f));
        }

        static void End(bool ok, string message)
        {
            Application.logMessageReceived -= Report;
            EditorApplication.update -= Pump;
            SessionState.EraseBool(Pending);
            SessionState.EraseBool(Pending+".story");
            Debug.Log("[ShopCheck] " + (ok ? "PASS " : "FAIL ") + message);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Expect(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            Debug.Log("[ShopCheck] " + message);
        }

        static IEnumerator Press(Key key, float duration = 0)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            if (duration > 0) yield return new WaitForSecondsRealtime(duration);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        static void Stand(float x, float z, Vector3 target)
        {
            var view = Camera.main.transform;
            var body = view.GetComponentInParent<CharacterController>();
            body.enabled = false;
            body.transform.position = new Vector3(x,.02f,z);
            body.enabled = true;
            view.LookAt(target);
        }

        static void Walk(params Vector2[] route)
        {
            var controller = Camera.main.GetComponentInParent<CharacterController>();
            foreach (var pos in route)
            {
                var start = controller.transform.position;
                var target = new Vector3(pos.x, start.y, pos.y);
                int steps = Mathf.CeilToInt(Vector3.Distance(start, target) / .08f);
                for (int i = 0; i < steps; i++) controller.Move((target - start) / steps);
                var actual = controller.transform.position;
                if (Vector2.Distance(new Vector2(actual.x,actual.z),pos) > .12f)
                    throw new InvalidOperationException($"Route blocked near {pos} at {actual}");
            }
            Debug.Log("[ShopCheck] traversed route to " + controller.transform.position);
        }

        static void Snapshot(string label)
        {
            var camera = Camera.main;
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(960, 540, 24);
            var image = new Texture2D(960,540,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,960,540),0,0);
                System.IO.File.WriteAllBytes("Logs/Shop-" + label + ".png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }

        static IEnumerator Record(D22GameFlow f, string id)
        {
            var target = GameObject.Find(id + " Signal");
            Expect(target, "active signal " + id);
            var point = target.transform.position;
            var spot = point - Vector3.forward*1.15f;
            if (id=="pigeon") spot = new Vector3(8,0,20.8f);
            if (id=="scissors") spot = new Vector3(1.5f,0,11.65f);
            if (id=="cricket") spot = new Vector3(0,0,1);
            if (id=="drums" || id=="guitar" || id=="bass") spot = new Vector3(point.x*.55f,0,1.23f);
            Stand(spot.x,spot.z,point);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));
            float until = Time.realtimeSinceStartup + 9;
            while (!f.Field.Progress.Recorded(id) && Time.realtimeSinceStartup < until)
            {
                Camera.main.transform.LookAt(target.transform.position);
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Expect(f.Field.Progress.Recorded(id), $"recorded {id} at {point} from {Camera.main.transform.position}");
        }

        static IEnumerator Read(D22GameFlow f)
        {
            while (f.Field && f.Field.Talking)
                yield return Press(f.Field.Line.choices?.Length > 0 ? Key.Digit1 : Key.E);
        }

        static IEnumerator CheckStory(D22GameFlow f)
        {
            f.LoadSpace("D22_Hutong");
            while (f.Loading) yield return null;
            yield return null;
            Expect(!f.HasDrink && f.Sips==0, "direct hutong entry with no drink");
            var lane = (D22LaneWish)f.Field;
            var door = UnityEngine.Object.FindAnyObjectByType<D22Exit>().transform.position;
            Stand(5.5f,20,door);
            yield return null;
            yield return Read(f);
            Expect(f.Journey.ReadNote && f.Hunt.Spawned, "note opens sources");
            yield return Press(Key.E);
            Expect(!f.Loading && !lane.Progress.Fulfilled, "note alone cannot open door");
            yield return Press(Key.V);
            yield return Record(f,"cricket");
            yield return Record(f,"pigeon");
            yield return Record(f,"scissors");
            Expect(lane.Progress.Phase == WishPhase.Unmet, "recordings alone do not complete a wish");
            Stand(1.48f,12.55f,lane.Bench + Vector3.up*.62f);
            Snapshot("bench");
            yield return Press(Key.E);
            yield return Read(f);
            Expect(lane.Progress.Phase == WishPhase.Ready, "heard Xiaoman after recording");
            yield return Press(Key.E);
            while (lane.Playing) yield return null;
            Expect(lane.Progress.Did("evening"), "played evening from bench");
            Stand(.25f,14.3f,lane.Neighbour);
            Snapshot("kitchen");
            yield return Press(Key.E);
            Expect(!lane.Progress.Fulfilled && lane.Subtitle.Contains("吃得早"),"wrong window keeps progress");
            Stand(.25f,14.3f,lane.Home);
            Snapshot("window");
            yield return Press(Key.E);
            while (lane.Playing) yield return null;
            Expect(lane.Progress.Fulfilled && !f.Loading, "reply completes wish without automatic travel");
            Stand(5.5f,20,door);
            yield return Press(Key.E);
            while (f.Loading) yield return null;
            Expect(f.Chapter==D22Bootstrap.SceneName && f.Sips==0,"entered livehouse with no minigames");
            var venue = (D22VenueWish)f.Field;
            Stand(0,.86f, f.Stage.DrumSpot);
            yield return Press(Key.V);
            yield return Press(Key.E);
            yield return Read(f);
            Expect(f.Stage.Spawned,"drummer request opens instruments");
            yield return Record(f,"bass");
            yield return Record(f,"guitar");
            yield return Record(f,"drums");
            Stand(0,2.2f,f.Stage.DrumSpot);
            yield return Press(Key.E);
            Expect(f.Journey.Seat==-1 && !f.Loading && !venue.Playing,"no performance before reservation");
            for (int i=0;i<2;i++)
            {
                var pos = venue.Seat(i);
                Stand(pos.x,pos.z-.65f,pos);
                yield return Press(Key.E);
                Expect(f.Journey.Seat==i,"reserved audience position " + i);
            }
            Stand(0,2.2f,f.Stage.DrumSpot);
            yield return Press(Key.E);
            while (f.UI.CurrentScreen=="Dialogue" || f.UI.CurrentScreen=="Choices")
            {
                if (f.UI.CurrentScreen=="Dialogue") f.UI.AdvanceDialogue();
                else f.UI.Choose(1);
                yield return null;
            }
            while (venue.Playing) yield return null;
            Expect(f.Journey.Band.Did("countIn") && !f.Loading,"count-in waits for player to walk back");
            Stand(.12f,-3.58f,venue.Seat(1));
            Snapshot("reserved");
            Stand(-.87f,0f,venue.Seat(0));
            yield return Press(Key.E);
            Expect(!f.Loading, "wrong spot is not a shortcut");
            Stand(.6f,-5.8f,Vector3.back*7);
            yield return Press(Key.E);
            while (f.Loading) yield return null;
            Expect(f.Field is D22LaneWish && !f.GetComponent<D22PhantomShop>().HasPending, "return preserves completed lane");
            Stand(5.5f,20,door);
            yield return Press(Key.E);
            while (f.Loading) yield return null;
            venue = (D22VenueWish)f.Field;
            Expect(f.Journey.Seat==1 && f.Journey.Band.Did("countIn"),"venue restores ticket and count-in");
            yield return Press(Key.V);
            Stand(.12f,-3.58f,venue.Seat(1));
            yield return Press(Key.E);
            while (f.Loading) yield return null;
            Expect(f.Chapter=="D22_Performance" && f.Conductor.Running, "at the performance with zero drinks or minigames");
            Expect(f.Listening,"concert starts in audience mode");
            yield return null;
            Snapshot("concert");
            yield return Press(Key.Tab);
            Expect(!f.Listening,"rhythm game is opt-in");
            yield return Press(Key.Tab);
            Expect(f.Listening,"return to audience without restarting");
            while (f.Conductor.Running) yield return null;
            while (f.UI.CurrentScreen=="Dialogue") { f.UI.AdvanceDialogue(); yield return null; }
            Expect(f.Journey.Band.Fulfilled && f.UI.InCredits, "credits without hitting a note");
            InputSystem.RemoveDevice(keyboard);
            End(true,"story route from chapter two");
        }

        static IEnumerator Check(D22GameFlow f)
        {
            yield return null;
            var settings = UnityEngine.Object.Instantiate(InputSystem.settings);
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = settings;
            keyboard = InputSystem.AddDevice<Keyboard>();
            if (SessionState.GetBool(Pending+".story", false))
            {
                yield return CheckStory(f);
                yield break;
            }
            var early = new D22Wish("drink");
            early.Record("drink");
            early.Accept();
            Expect(early.Phase == WishPhase.Ready && !early.Record("drink"), "early recording is merged once");
            for (int branch=0; branch<2; branch++)
            {
                f.Begin();
                Expect(f.ShopWish.Phase == WishPhase.Unmet && !f.HasDrink, "new run cleared");
                if (branch == 0)
                {
                    while (f.UI.CurrentScreen == "Dialogue") { f.UI.AdvanceDialogue(); yield return null; }
                    Expect(f.UI.CurrentScreen == "Puzzle", "prologue reached puzzle");
                    for (int i = 0; i < 6; i++) f.UI.PlacePiece(i);
                    f.UI.FinishPuzzle();
                }
                else f.LoadSpace("D22_RecordShop");
                while (f.Loading) yield return null;
                yield return null;
                Walk(new(1.3f,2.25f), new(1.3f,4.38f), new(.3f,4.9f), new(.15f,5.6f), new(-.32f,6.15f));
                var shop = f.Shop;
                var wish = f.ShopWish;
                var shadow = f.GetComponent<D22PhantomShop>();
                var room = shop.GetComponent<D22ShopScene>();
                Stand(1.6f,7.65f,room.Door);
                yield return Press(Key.E);
                Expect(!f.Loading && !shop.Leaving, "door locked before request");
                yield return Press(Key.Tab);
                Expect(shop.Note && D22GameFlow.InputBlocked, $"note blocks movement ({shop.Note}, {D22GameFlow.InputBlocked}, {f.UI.CurrentScreen})");
                yield return Press(Key.Tab);
                Stand(-.32f,6.15f,shop.Actor);
                yield return Press(Key.V);
                yield return Press(Key.E);
                Expect(shop.Talking && shop.Line.id=="hello", "met shopkeeper");
                yield return Press(Key.E);
                yield return Press(Key.V);
                Expect(!shop.Talking && !shadow.Active, "interrupted question");
                yield return Press(Key.V);
                yield return Press(Key.E);
                Expect(shop.Line.id=="ask", "resumed question");
                yield return Press(branch==0 ? Key.Digit1 : Key.Digit2);
                if (branch==0) yield return Press(Key.E);
                yield return Press(Key.E);
                Expect(wish.Phase==WishPhase.Accepted && !f.HasDrink, "accepted without grant");
                var point = shop.GetComponent<D22RecordShop>().bottleSpawn.position;
                Stand(-.32f,6.15f,point + Vector3.up*.16f);
                yield return null;
                yield return null;
                Expect(shop.Hint.Contains("R"),"recording prompt wins over nearby keeper");
                if (branch==0) Snapshot("record");
                yield return Press(Key.R,.35f);
                Expect(!wish.Recorded("drink") && shadow.Record01==0, "short take cancelled");
                yield return Press(Key.R,3.4f);
                Expect(f.HasDrink && wish.Phase==WishPhase.Ready && shadow.Recorded, "full take recorded");
                Stand(1.6f,7.65f,room.Door);
                yield return Press(Key.Digit1);
                Expect(!f.AbilityOpen,"cannot serve from door");
                Stand(-.32f,6.15f,point);
                yield return Press(Key.Digit1);
                Expect(f.AbilityOpen,"counter accepts pour");
                if (branch==1)
                {
                    f.Abilities.PointerDown(Vector2.one*.5f);
                    yield return Press(Key.Escape);
                    Expect(!f.AbilityOpen && wish.Phase==WishPhase.Ready,"cancelled pour can be retried");
                    yield return Press(Key.Digit1);
                }
                f.Abilities.PointerDown(Vector2.one*.5f);
                yield return new WaitForSecondsRealtime(1.65f);
                Expect(!f.Loading && wish.Did("served") && f.Sips==0 && !wish.Fulfilled,"served without drinking or leaving");
                yield return new WaitForSecondsRealtime(2.3f);
                Expect(shop.Subtitle == "店主  老板？", "caption has no directional prefix");
                Stand(-.32f,6.15f,shop.Actor);
                yield return Press(Key.E);
                Expect(shop.Talking && shop.Line.id=="album","customer called from aisle");
                yield return Press(Key.E);
                yield return Press(branch==0 ? Key.Digit1 : Key.Digit2);
                Expect(wish.Fulfilled && wish.Answer==branch && !f.AbilityOpen,"answer "+branch+" saved");
                yield return new WaitForSecondsRealtime(5.4f);
                Camera.main.transform.LookAt(point);
                yield return null;
                Expect(string.IsNullOrEmpty(shop.Hint), "no route banner after opening");
                if (branch==0)
                {
                    Stand(.53f,6.3f,shop.Actor);
                    yield return Press(Key.E);
                    Snapshot("seated");
                    Expect(shop.Talking && shop.Line.id=="askClose", "can ask seated owner");
                    yield return Press(Key.E);
                    yield return Press(Key.E);
                }
                if (branch==1)
                {
                    Stand(-.32f,6.15f,point);
                    Snapshot("opened");
                }
                Walk(new(.42f,6.3f), new(.54f,6.86f), new(.65f,7.66f), new(1.6f,7.65f));
                Camera.main.transform.LookAt(room.Door);
                yield return Press(Key.E);
                if (branch==1)
                {
                    Expect(shop.Talking && shop.Line.id=="door","exit supplies missing reply");
                    yield return Press(Key.E);
                }
                Expect(shop.Leaving,"door opened by player");
                while (f.Chapter!="D22_Hutong" || f.Loading) yield return null;
                Expect(f.ShopWish.Answer==branch && f.Sips==0 && f.Abilities.Learned("drink"),"hutong reached with wish retained");
                f.LoadSpace("D22_RecordShop");
                while (f.Loading) yield return null;
                Expect(f.ShopWish.Fulfilled && !shadow.HasPending && f.Shop.Shared==(branch==1),"revisit restored");
            }
            InputSystem.RemoveDevice(keyboard);
            End(true,"both answers, interruption, exit and revisit");
        }
    }
}
