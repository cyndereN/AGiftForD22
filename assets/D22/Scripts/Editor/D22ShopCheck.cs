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

        public static void RunMixCredits()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode only.");
            SessionState.SetBool(Pending+".mix", true);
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
                End(false, message + "\n" + trace);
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
            SessionState.EraseBool(Pending+".mix");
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

        static void Snapshot(string label, bool hud = false, int width = 1600, int height = 900)
        {
            var camera = Camera.main;
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            if (!hud) { width = 960; height = 540; }
            var canvas = hud ? GameObject.Find("Field HUD").GetComponent<Canvas>() : null;
            Camera ui = null;
            float scale = canvas ? canvas.scaleFactor : 1;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var scene = hud ? RenderTexture.GetTemporary(width,height,24) : null;
            UnityEngine.UI.RawImage backdrop = null;
            var image = new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = scene ? scene : target;
                camera.Render();
                if (canvas)
                {
                    // Match the runtime overlay. The shadow grade only affects the 3D scene.
                    ui = new GameObject("HUD capture").AddComponent<Camera>();
                    ui.enabled = false;
                    ui.targetTexture = target;
                    ui.clearFlags = CameraClearFlags.SolidColor;
                    ui.cullingMask = 1 << canvas.gameObject.layer;
                    ui.orthographic = true;
                    ui.allowHDR = false;
                    ui.allowMSAA = false;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = ui;
                    canvas.planeDistance = 1;
                    canvas.scaleFactor = Mathf.Min(width / 1440f, height / 900f);
                    // URP can clear the target when rendering a second base camera.
                    // Keep the first pass as the canvas background for this render.
                    backdrop = new GameObject("Scene pass",typeof(RectTransform)).AddComponent<UnityEngine.UI.RawImage>();
                    backdrop.gameObject.layer = canvas.gameObject.layer;
                    backdrop.rectTransform.SetParent(canvas.transform,false);
                    backdrop.rectTransform.SetAsFirstSibling();
                    backdrop.rectTransform.anchorMin = Vector2.zero;
                    backdrop.rectTransform.anchorMax = Vector2.one;
                    backdrop.rectTransform.sizeDelta = Vector2.zero;
                    backdrop.texture = scene;
                    foreach (var labelText in canvas.GetComponentsInChildren<UnityEngine.UI.Text>())
                        labelText.SetAllDirty();
                    Canvas.ForceUpdateCanvases();
                    ui.Render();
                }
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,width,height),0,0);
                System.IO.File.WriteAllBytes("Logs/Shop-" + label + ".png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                if (canvas)
                {
                    if (backdrop)
                    {
                        backdrop.gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(backdrop.gameObject);
                    }
                    canvas.worldCamera = null;
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.scaleFactor = scale;
                    if (ui)
                    {
                        ui.targetTexture = null;
                        UnityEngine.Object.Destroy(ui.gameObject);
                    }
                }
                RenderTexture.active = active;
                if (scene) RenderTexture.ReleaseTemporary(scene);
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(image);
            }
        }

        static void Detail(string label, float fov)
        {
            var camera = Camera.main;
            float old = camera.fieldOfView;
            try { camera.fieldOfView = fov; Snapshot(label); }
            finally { camera.fieldOfView = old; }
        }

        static D22SoundCloud Cloud(string id)
        {
            var effect = GameObject.Find(id + " Signal").GetComponentInParent<D22SoundCloud>();
            Expect(effect && effect.SampleCount > 0 && effect.Progress == 0, id + " starts as points");
            foreach (var mesh in effect.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name != "Sound points") continue;
                var model = mesh.transform.parent.GetComponent<MeshFilter>().sharedMesh.bounds;
                var samples = mesh.sharedMesh.bounds;
                Expect(samples.Contains(model.center) && samples.size.magnitude > .7f*model.size.magnitude &&
                    samples.size.magnitude < 1.6f*model.size.magnitude, id + " samples match model coordinates");
            }
            return effect;
        }

        static bool Lit(string id) => GameObject.Find("Restored " + id).GetComponent<Light>().isActiveAndEnabled;

        static IEnumerator Record(D22GameFlow f, string id)
        {
            Expect(!Lit(id), id + " starts unlit");
            var target = GameObject.Find(id + " Signal");
            Expect(target, "active signal " + id);
            var point = target.transform.position;
            var spot = point - Vector3.forward*1.15f;
            if (id=="pigeon") spot = new Vector3(8,0,20.8f);
            if (id=="scissors") spot = new Vector3(.54f,0,11.93f);
            if (id=="cricket") spot = new Vector3(0,0,1);
            if (id=="drums" || id=="guitar" || id=="bass") spot = new Vector3(point.x*.55f,0,1.23f);
            Stand(spot.x,spot.z,point);
            var cloud = Cloud(id);
            yield return null;
            if (id=="scissors" || id=="cricket" || id=="drums") Detail(id+"-dots",id=="cricket" ? 21 : 46);
            bool middle = false;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));
            float until = Time.realtimeSinceStartup + 9;
            while (!f.Field.Progress.Recorded(id) && Time.realtimeSinceStartup < until)
            {
                Camera.main.transform.LookAt(target.transform.position);
                if (!middle && cloud && cloud.Progress >= .5f)
                {
                    middle = true;
                    Detail(id+"-half",id=="cricket" ? 21 : 46);
                }
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Expect(f.Field.Progress.Recorded(id), $"recorded {id} at {point} from {Camera.main.transform.position}");
            Expect(Lit(id), id + " lights up on recording");
            Expect(middle && !cloud, id + " returns to solid and releases the point mesh");
            if (id == "pigeon")
            {
                var flock = UnityEngine.Object.FindAnyObjectByType<D22PigeonFlock>();
                var bird = flock.GetComponentInChildren<MeshRenderer>();
                var state = new MaterialPropertyBlock();
                bird.GetPropertyBlock(state);
                Expect(bird.sharedMaterial.shader.name=="D22/Returning Surface" && state.GetVector("_Wing").x>0,
                    "solid bird keeps its wing motion");
                var start = flock.Center;
                for (int j=0; j<3; j++)
                {
                    yield return new WaitForSeconds(.07f);
                    Camera.main.transform.LookAt(bird.bounds.center);
                    Detail("flight-"+j,17);
                }
                Expect(Vector3.Distance(start,flock.Center)>.1f,"flock keeps moving after capture");
            }
            if (id=="scissors" || id=="cricket" || id=="drums") Detail(id+"-solid",id=="cricket" ? 21 : 46);
        }

        static IEnumerator Read(D22GameFlow f)
        {
            while (f.Field && f.Field.Talking)
                yield return Press(f.Field.Line.choices?.Length > 0 ? Key.Digit1 : Key.E);
        }

        static IEnumerator CheckMixCredits(D22GameFlow f)
        {
            f.Journey.Band.Accept();
            foreach (var id in f.Journey.Band.Sounds)
            {
                f.Abilities.Learn(id);
                f.Journey.Band.Record(id);
            }
            f.Journey.Seat = 0;
            f.Journey.Band.Act("countIn");
            f.LoadSpace(D22Bootstrap.SceneName);
            while (f.Loading) yield return null;
            f.Mixer.OpenPanel();
            f.Mixer.Place(0,"guitar");
            f.Mixer.ClosePanel();
            f.LoadSpace("D22_Performance");
            while (f.Loading) yield return null;
            Expect(f.UI.CurrentScreen=="Choices","saved mix offers a choice");
            while (f.UI.CurrentScreen=="Choices") { f.UI.Choose(1); yield return null; }
            Expect(f.Mixer.Conducting && f.Listening,"custom concert starts in listening mode");
            while (f.Mixer.Conducting) yield return null;
            while (f.UI.CurrentScreen=="Dialogue") { f.UI.AdvanceDialogue(); yield return null; }
            Expect(f.UI.InCredits && f.Mixer.BedOn && !f.Mixer.Conducting &&
                f.Mixer.SongId(0)=="guitar","credits play the selected arrangement without holes");
            int step = f.Mixer.SongStep;
            yield return new WaitForSecondsRealtime(.75f);
            Expect(f.Mixer.SongStep!=step && !f.GetComponent<AudioSource>().isPlaying,
                "mix advances without a second soundtrack");
            InputSystem.RemoveDevice(keyboard);
            End(true,"custom mix credits");
        }

        static uint PropTriangles(Transform root, string name)
        {
            var prop = root.Find(name);
            var renderer = prop.GetComponentInChildren<MeshRenderer>(true);
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Expect(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) &&
                renderer.sharedMaterial.mainTexture, name + " retains UVs and base texture");
            uint triangles = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) triangles += mesh.GetIndexCount(i) / 3;
            return triangles;
        }

        static IEnumerator CheckStory(D22GameFlow f)
        {
            f.LoadSpace("D22_Hutong");
            while (f.Loading) yield return null;
            yield return null;
            Expect(!f.HasDrink && f.Sips==0, "direct hutong entry with no drink");
            var lane = (D22LaneWish)f.Field;
            var props = UnityEngine.Object.FindObjectsByType<D22HutongProps>(FindObjectsInactive.Include);
            Expect(props.Length == 1, "single hutong prop group including inactive roots");
            var root = props[0].transform;
            uint triangles = PropTriangles(root, "Cricket") + PropTriangles(root, "Whetstone");
            Expect(triangles <= 60000, $"cricket and whetstone within budget ({triangles} triangles)");
            var door = UnityEngine.Object.FindAnyObjectByType<D22Exit>().transform.position;
            Stand(5.5f,20,door);
            yield return null;
            yield return Read(f);
            Expect(f.Journey.ReadNote && f.Hunt.Spawned, "note opens sources");
            yield return Press(Key.E);
            Expect(!f.Loading && !lane.Progress.Fulfilled, "note alone cannot open door");
            yield return Press(Key.V);
            var resident = GameObject.Find("Phantom Figures/Resident Far");
            var bounds = new Bounds(resident.transform.position+Vector3.up*.8f,Vector3.zero);
            foreach (var renderer in resident.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(renderer.bounds);
            Expect(bounds.max.x < .9f && Mathf.Abs(bounds.min.y) < .05f,"resident clears door 16 and stands on the lane");
            Stand(-.88f,4.24f,bounds.center);
            Snapshot("door16");
            yield return Record(f,"cricket");
            yield return Record(f,"pigeon");
            yield return Press(Key.Tab);
            yield return null;
            Snapshot("lane-card",true);
            yield return Press(Key.Tab);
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
            Expect(lane.Subtitle.Contains("小满"), "caption follows the window sound");
            Stand(1.32f,14.58f,lane.Bench + Vector3.up*.28f);
            yield return new WaitForSecondsRealtime(.7f);
            Snapshot("turn");
            Snapshot("caption",true);
            yield return Press(Key.E);
            Expect(lane.Playing, "bench can immediately replay the call");
            while (lane.Playing) yield return null;
            Stand(.25f,14.3f,lane.Neighbour);
            Snapshot("kitchen");
            yield return Press(Key.E);
            Expect(!lane.Progress.Fulfilled && lane.Subtitle.Contains("吃得早"),"wrong window keeps progress");
            Stand(.25f,14.3f,lane.Home);
            Snapshot("window");
            yield return Press(Key.E);
            while (lane.Playing) yield return null;
            Expect(lane.Progress.Fulfilled && !f.Loading, "reply completes wish without automatic travel");
            var child = GameObject.Find("Resident Sitting").GetComponent<D22EchoActor>();
            Expect(child.Young && child.transform.localScale.y < .8f, "child seated after reply");
            Stand(1.32f,14.58f,lane.Bench + Vector3.up*.28f);
            yield return null;
            Snapshot("child");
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
            Stand(0,-1.45f,f.Stage.DrumSpot);
            yield return null;
            Snapshot("unlit");
            yield return CheckRecording(f);
            yield return Record(f,"bass");
            yield return Record(f,"drums");
            Stand(0,-1.45f,f.Stage.DrumSpot);
            yield return new WaitForSecondsRealtime(1.45f);
            Snapshot("stage");
            Snapshot("bank",true);
            Stand(1.03f,2.46f, GameObject.Find("Drum echo").transform.position + Vector3.up*.48f);
            yield return null;
            Snapshot("drummer");
            yield return CheckPanels(f);
            f.Mixer.OpenPanel();
            f.Mixer.Place(0, "guitar");
            f.Mixer.SetDrive(0, .63f);
            f.Mixer.ClosePanel();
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
            Expect(Lit("cricket") && Lit("pigeon") && Lit("scissors"), "lane lights restored");
            Expect(UnityEngine.Object.FindObjectsByType<D22SoundCloud>(FindObjectsInactive.Include).Length==0,
                "no transient cloud on lane revisit");
            yield return Press(Key.V);
            var again = GameObject.Find("Resident Sitting").GetComponent<D22EchoActor>();
            Expect(again.Young && again.transform.localScale.y < .8f, "child restored without replay");
            Stand(5.5f,20,door);
            yield return Press(Key.E);
            while (f.Loading) yield return null;
            venue = (D22VenueWish)f.Field;
            Expect(f.Journey.Seat==1 && f.Journey.Band.Did("countIn"),"venue restores ticket and count-in");
            Expect(Lit("guitar") && Lit("bass") && Lit("drums"), "stage lights restored");
            Expect(UnityEngine.Object.FindObjectsByType<D22SoundCloud>(FindObjectsInactive.Include).Length==0,
                "no transient cloud on venue revisit");
            Expect(f.Mixer.Seated("guitar") && Mathf.Approximately(f.Mixer.Drive(0), .63f),
                "loft track restores distortion on revisit");
            f.Mixer.Clear(0);
            yield return Press(Key.V);
            Stand(.12f,-3.58f,venue.Seat(1));
            yield return Press(Key.E);
            while (f.Loading) yield return null;
            Expect(f.Chapter=="D22_Performance" && f.Conductor.Running, "at the performance without completing minigames");
            var stageScan = UnityEngine.Object.FindAnyObjectByType<GaussianSplatting.Runtime.GaussianSplatRenderer>();
            Expect(stageScan && stageScan.isActiveAndEnabled && stageScan.m_Asset &&
                stageScan.m_Asset.name=="scene_performance","finale has its active performance scan");
            Expect(f.Listening,"concert starts in audience mode");
            yield return null;
            Snapshot("concert");
            var scan = Camera.main.GetComponent<D22ScanWalk>();
            float rearFov = Camera.main.fieldOfView;
            scan.FrameAudience(0);
            yield return null;
            Expect(Camera.main.fieldOfView < rearFov, "front row frames the stage more closely");
            Snapshot("concert-front");
            scan.FrameAudience(1);
            Expect(Mathf.Approximately(Camera.main.fieldOfView, rearFov), "back row framing restored");
            yield return Press(Key.Tab);
            Expect(!f.Listening,"rhythm game is opt-in");
            yield return Press(Key.Tab);
            Expect(f.Listening,"return to audience without restarting");
            var music = f.GetComponent<AudioSource>();
            var track = music.clip;
            while (f.Conductor.Running) yield return null;
            Expect(f.UI.CurrentScreen=="Dialogue" && !music.isPlaying,"closing lines pause the concert");
            float until = Time.realtimeSinceStartup + 36;
            while (f.UI.CurrentScreen=="Dialogue" && Time.realtimeSinceStartup < until) yield return null;
            Expect(f.Journey.Band.Fulfilled && f.UI.InCredits, "credits start without manual dialogue clicks");
            float firstY = f.UI.CreditY;
            yield return new WaitForSecondsRealtime(1.25f);
            Expect(firstY < 900 && firstY - f.UI.CreditY > 40,"credits visible immediately and scrolling");
            Expect(track && music.clip == track && music.isPlaying && music.volume > 0,"credits resume the concert track");
            until = Time.realtimeSinceStartup + 34;
            while (f.UI.InCredits && Time.realtimeSinceStartup < until) yield return null;
            while (f.Loading) yield return null;
            Expect(f.UI.CurrentScreen=="Menu" && music.clip != track && music.isPlaying,"credits return to menu playlist");
            f.UI.Developer = true;
            f.LoadSpace("D22_Performance");
            while (f.Loading) yield return null;
            yield return Press(Key.RightBracket);
            Expect(f.UI.InCredits && !f.Conductor.Running && !f.UI.OffersLevelSkip,"skipping the performance enters credits once");
            yield return Press(Key.RightBracket);
            Expect(f.UI.InCredits,"repeated chapter skip does not dismiss credits");
            InputSystem.RemoveDevice(keyboard);
            End(true,"story route from chapter two");
        }

        static IEnumerator CheckRecording(D22GameFlow f)
        {
            var shadow = f.GetComponent<D22PhantomShop>();
            var guitar = GameObject.Find("guitar Signal").transform;
            var drums = GameObject.Find("drums Signal").transform;
            var guitarCloud = Cloud("guitar");
            var drumCloud = Cloud("drums");
            Stand(0, 1.23f, guitar.position);
            yield return null;
            Expect(shadow.TargetId == "guitar", "centred guitar beats nearer drum");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return new WaitForSecondsRealtime(.4f);
            Expect(shadow.Record01 > 0, "recording starts on guitar");
            Expect(guitarCloud.Progress > 0 && drumCloud.Progress == 0,"only targeted instrument becomes solid");
            Camera.main.transform.LookAt(drums.position);
            yield return null;
            yield return null;
            Expect(shadow.AwaitingRelease && shadow.Record01 == 0, "turning away cancels without switching instruments");
            Expect(guitarCloud.Progress==0 && drumCloud.Progress==0,"interrupted guitar returns to points");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Stand(0, 1.23f, guitar.position);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            float deadline = Time.realtimeSinceStartup + 9;
            while (!shadow.IsRecorded("guitar") && Time.realtimeSinceStartup < deadline) yield return null;
            Expect(shadow.IsRecorded("guitar"), "recorded guitar from centre");
            Expect(Lit("guitar") && !Lit("drums") && !Lit("bass"), "only the recorded instrument is lit");
            Camera.main.transform.LookAt(drums.position);
            yield return new WaitForSecondsRealtime(3.4f);
            Expect(shadow.AwaitingRelease && !shadow.IsRecorded("drums") && !shadow.IsRecorded("bass"),
                "holding R cannot capture a second source");
            Stand(0,-1.45f,f.Stage.DrumSpot);
            Snapshot("solo");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        static IEnumerator CheckPanels(D22GameFlow f)
        {
            yield return Press(Key.Digit5);
            Expect(f.StageOpen && !f.HuntOpen, "guitar panel only");
            yield return Press(Key.Digit2);
            Expect(f.HuntOpen && !f.StageOpen, "switching to cricket closes guitar");
            yield return Press(Key.Escape);
            Expect(!D22GameFlow.InputBlocked && f.UI.CurrentScreen=="HUD", "escape restores movement");
            yield return Press(Key.Digit7);
            Expect(f.StageOpen, "drums open");
            f.Pause();
            Expect(f.UI.Paused && !f.StageOpen, "pause closes stage");
            float master = f.Volume, music = f.MusicLevel;
            f.Volume = 0;
            f.MusicLevel = .6f;
            yield return null;
            Expect(AudioListener.volume == 0 && Mathf.Approximately(f.MusicLevel,.6f), "master mute independent of music level");
            f.MusicLevel = music;
            f.Volume = master;
            yield return Press(Key.Escape);
            Expect(!D22GameFlow.InputBlocked && f.UI.CurrentScreen=="HUD", "resume after stage restores HUD");
        }

        static IEnumerator Check(D22GameFlow f)
        {
            yield return null;
            var settings = UnityEngine.Object.Instantiate(InputSystem.settings);
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = settings;
            keyboard = InputSystem.AddDevice<Keyboard>();
            if (SessionState.GetBool(Pending+".mix", false))
            {
                yield return CheckMixCredits(f);
                yield break;
            }
            if (SessionState.GetBool(Pending+".story", false))
            {
                yield return CheckStory(f);
                yield break;
            }
            var early = new D22Wish("drink");
            early.Record("drink");
            early.Accept();
            Expect(early.Phase == WishPhase.Ready && !early.Record("drink"), "early recording is merged once");
            f.OpenPoster();
            Expect(f.UI.CurrentScreen == "Puzzle", "optional poster opens puzzle");
            for (int i = 0; i < 6; i++) f.UI.PlacePiece(i);
            f.UI.FinishPuzzle();
            Expect(f.UI.CurrentScreen == "Dialogue", "poster opens history");
            while (f.UI.CurrentScreen == "Dialogue") { f.UI.AdvanceDialogue(); yield return null; }
            Expect(f.UI.CurrentScreen == "Menu", "history returns to menu");
            for (int branch=0; branch<2; branch++)
            {
                f.Begin();
                Expect(f.ShopWish.Phase == WishPhase.Unmet && !f.HasDrink, "new run cleared");
                if (branch == 0)
                {
                    while (f.UI.CurrentScreen == "Dialogue") { f.UI.AdvanceDialogue(); yield return null; }
                    Expect(f.Loading || f.Shop, "short intro leads directly to shop");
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
                if (branch==0)
                {
                    yield return null;
                    Snapshot("card",true);
                    Snapshot("card-small",true,1024,768);
                }
                yield return Press(Key.Tab);
                Stand(-.32f,6.15f,shop.Actor);
                var bgm = f.GetComponent<AudioSource>();
                var song = bgm.clip;
                float gain = bgm.volume;
                yield return Press(Key.V);
                Expect(song && song == bgm.clip && gain > 0 && Mathf.Approximately(bgm.volume,gain*.25f),
                    "shadow ducks the same song");
                if (branch==0)
                {
                    Snapshot("keeper");
                    var guest = GameObject.Find("Phantom Figures/Customer");
                    foreach (var mesh in guest.GetComponentsInChildren<MeshRenderer>())
                        Expect(mesh.bounds.min.x > -1.79f && mesh.bounds.min.y >= -.02f, "guest clears racks and floor");
                    Stand(-.06f,5.94f,guest.transform.position + Vector3.up*.85f);
                    Snapshot("aisle");
                    Stand(-.32f,6.15f,shop.Actor);
                }
                yield return Press(Key.E);
                Expect(shop.Talking && shop.Line.id=="hello", "met shopkeeper");
                yield return Press(Key.E);
                yield return Press(Key.V);
                Expect(!shop.Talking && !shadow.Active, "interrupted question");
                Expect(bgm.clip == song && Mathf.Approximately(bgm.volume,gain),"leaving shadow restores music");
                yield return Press(Key.V);
                yield return Press(Key.E);
                Expect(shop.Line.id=="ask", "resumed question");
                if (branch==0) { yield return null; Snapshot("dialogue",true); }
                yield return Press(branch==0 ? Key.Digit1 : Key.Digit2);
                if (branch==0) yield return Press(Key.E);
                yield return Press(Key.E);
                Expect(wish.Phase==WishPhase.Accepted && !f.HasDrink, "accepted without grant");
                var point = shop.GetComponent<D22RecordShop>().bottleSpawn.position;
                Stand(-.32f,6.15f,point + Vector3.up*.16f);
                yield return null;
                yield return null;
                Expect(shop.Hint.Contains("R"),"recording prompt wins over nearby keeper");
                var cloud = Cloud("drink");
                var bottle = cloud.GetComponentInChildren<MeshRenderer>();
                var original = bottle.sharedMaterial;
                Expect(bottle.forceRenderingOff,"bottle mesh hidden before take");
                if (branch==0)
                {
                    yield return null;
                    Snapshot("record");
                    Detail("drink-dots",25);
                    Snapshot("hud",true);
                    Snapshot("wide",true,1920,810);
                }
                yield return Press(Key.R,.35f);
                Expect(!wish.Recorded("drink") && shadow.Record01==0, "short take cancelled");
                yield return null;
                Expect(!GameObject.Find("Field Recorder/REC"),"short take switches off the recorder lamp");
                Expect(!Lit("drink"), "cancelled take keeps cup unlit");
                Expect(cloud.Progress==0 && bottle.forceRenderingOff && bottle.sharedMaterial==original,
                    "interrupted take restores bottle points");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));
                yield return new WaitForSecondsRealtime(1.55f);
                Expect(GameObject.Find("Field Recorder/REC"),"lamp stays on during recording");
                Expect(cloud.Progress > .1f && cloud.Progress < .95f && !bottle.forceRenderingOff &&
                    bottle.sharedMaterial.shader.name=="D22/Returning Surface","partially restored bottle");
                if (branch==0) { Snapshot("taking",true); Detail("drink-half",25); }
                yield return new WaitForSecondsRealtime(1.85f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Expect(f.HasDrink && wish.Phase==WishPhase.Ready && shadow.Recorded, "full take recorded");
                if (branch==0) Snapshot("saved",true);
                yield return new WaitForSecondsRealtime(.85f);
                Expect(Lit("drink"), "counter light after recording");
                Expect(!cloud && !bottle.forceRenderingOff && bottle.sharedMaterial == original, "original bottle material restored");
                if (branch==0) { Snapshot("restored"); Detail("drink-solid",25); }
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
                Expect(!shadow.Active && Mathf.Approximately(bgm.volume,gain),"chapter transition clears music ducking");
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
