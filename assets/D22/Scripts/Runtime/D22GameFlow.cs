using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace D22
{
    public sealed class D22GameFlow : MonoBehaviour
    {
        public static D22GameFlow Instance { get; private set; }
        public static bool InputBlocked => Instance && (Instance.blocked || Instance.AbilityOpen || Instance.HuntOpen || Instance.StageOpen || Instance.MixerOpen);
        public static bool UiBlocksLook => Instance && Instance.UI && Instance.UI.BlocksLook;
        public TextAsset storyAsset;
        public Font uiFont;
        public Texture2D poster, cover;
        public AudioClip[] music;
        public AudioClip beerClip, cricketClip, pigeonClip, grindClip, touchClip;
        public AudioClip[] whistleClips;
        public GameObject bottlePrefab;
        public D22GameUI UI { get; private set; }
        public D22Abilities Abilities { get; private set; }
        public D22Hunt Hunt { get; private set; }
        public D22Stage Stage { get; private set; }
        public D22Conductor Conductor { get; private set; }
        public string Chapter { get; private set; } = "D22_Menu";
        bool IsLivehouse => Chapter == D22Bootstrap.SceneName;
        public bool HasDrink { get; private set; }
        public bool Listening { get; private set; }
        public int Sips { get; private set; }
        public bool ReducedMotion { get; set; } = true;
        // Keep the authored mix independent of the listener's final gain.
        public const float ReferenceLevel = .35f;
        public float Volume
        {
            get => AudioListener.volume;
            set => AudioListener.volume = Mathf.Clamp01(value);
        }
        public float MusicLevel
        {
            get => musicLevel;
            set { musicLevel = Mathf.Clamp01(value); ApplyMusicLevel(); }
        }
        public bool Loading { get; private set; }
        public bool AbilityOpen => Abilities != null && Abilities.Open;
        public bool HuntOpen => Hunt != null && Hunt.Open;
        public bool StageOpen => Stage != null && Stage.Open;
        public bool MixerOpen => mixer != null && mixer.Open;
        public D22LoftMixer Mixer => mixer;
        bool blocked = true, loftHeard;
        public D22Journey Journey { get; private set; } = new();
        public D22FieldWish Field { get; private set; }
        float cooldown;
        D22RecordShop recordShop;
        D22PhantomShop phantom;
        D22LoftMixer mixer;
        public D22Wish ShopWish { get; private set; } = new("drink");
        public D22ShopWish Shop { get; private set; }
        GameObject bottle;
        AudioSource audioSource;
        AudioClip[] playlist;
        AudioClip finaleClip;
        int playlistIndex = -1;
        bool onFinale, heardPlaylist, playlistHeld, finaleChoice, ownFinale;
        readonly string[] performIds = new string[8];
        int performCount;
        float musicLevel = ReferenceLevel;
        float previousVolume;
        D22Exit[] exits = Array.Empty<D22Exit>();
        float bedGain = 1f;
        float shadowBed = 1f;
        float mixerBed = 1f;
        const float ShadowMusic = 0.25f;
        AudioSource hum;
        AudioLowPassFilter lowPass;
        AudioDistortionFilter distortion;
        AudioReverbFilter reverb;
        D22Story story;
        Volume moodVolume;
        VolumeProfile moodProfile;

        void Awake()
        {
            if (Instance) { Destroy(gameObject); return; }
            Instance = this;
            previousVolume = AudioListener.volume;
            DontDestroyOnLoad(gameObject);
            story = JsonUtility.FromJson<D22Story>(storyAsset.text);
            D22Abilities.ApplyStory(story.abilities);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.loop = false;
            audioSource.volume = musicLevel;
            BuildPlaylist();
            lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 22000;
            distortion = gameObject.AddComponent<AudioDistortionFilter>();
            distortion.distortionLevel = 0;
            reverb = gameObject.AddComponent<AudioReverbFilter>();
            reverb.reverbPreset = AudioReverbPreset.Off;
            UI = gameObject.AddComponent<D22GameUI>();
            UI.Initialize(this, uiFont, poster, cover);
            Abilities = new D22Abilities(transform, bottlePrefab, ReferenceLevel);
            Hunt = new D22Hunt(this);
            Stage = new D22Stage(this);
            Conductor = new D22Conductor();
            phantom = gameObject.AddComponent<D22PhantomShop>();
            phantom.Bind(this);
            mixer = gameObject.AddComponent<D22LoftMixer>();
            mixer.Bind(this);
            BindSfx();
        }

        public void BindSfx()
        {
            Abilities?.SetBeer(beerClip);
            Abilities?.SetKnife(grindClip);
            Abilities?.SetTouch(touchClip);
            Hunt?.SetClips(cricketClip, pigeonClip, grindClip);
            Hunt?.SetTouch(touchClip);
            Hunt?.SetWhistles(whistleClips);
        }

        void Start()
        {
            UI.ShowMenu();
            EnsurePlaylist();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                AudioListener.volume = previousVolume;
                Instance = null;
            }
            if (moodProfile) Destroy(moodProfile);
            Abilities?.Dispose();
        }

        public void Begin()
        {
            HasDrink = false;
            Sips = 0;
            ShopWish = new D22Wish("drink");
            Journey = new D22Journey();
            loftHeard = false;
            finaleChoice = false;
            ownFinale = false;
            mixer?.ResetLevels();
            D22Feel.Clear();
            cooldown = 0;
            Hunt?.Reset();
            Abilities.ResetProgress();
            Dialogue(story.intro, () => LoadSpace("D22_RecordShop"));
        }

        public void OpenPoster()
        {
            UI.ShowPuzzle(() => Dialogue(story.history, UI.ShowMenu));
        }

        void GrantSkipped(params string[] ids)
        {
            if (Abilities == null || UI == null) return;
            foreach (var id in ids)
                Abilities.Learn(id);
        }

        public void LoadSpace(string scene)
        {
            if (!Loading) StartCoroutine(LoadRoutine(scene));
        }

        public void SkipChapter()
        {
            if (Loading || UI == null || !UI.OffersLevelSkip) return;
            if (Chapter == "D22_Performance")
            {
                RollCredits();
                return;
            }
            Conductor?.End();
            finaleChoice = false;
            ownFinale = false;
            mixer?.StopBed();
            CloseAbility();
            CloseHunt();
            CloseStage();
            D22Look.Unlock();
            switch (Chapter)
            {
                case "D22_RecordShop":
                    HasDrink = true;
                    GrantSkipped("drink");
                    LoadSpace("D22_Hutong");
                    break;
                case "D22_Hutong":
                    GrantSkipped("cricket", "pigeon", "scissors");
                    LoadSpace(D22Bootstrap.SceneName);
                    break;
                case D22Bootstrap.SceneName:
                    GrantSkipped("guitar", "bass", "drums");
                    LoadSpace("D22_Performance");
                    break;
                default:
                    LoadSpace("D22_RecordShop");
                    break;
            }
        }

        IEnumerator LoadRoutine(string scene)
        {
            Loading = true;
            Shop = null;
            Field = null;
            blocked = true;
            finaleChoice = false;
            ownFinale = false;
            Conductor?.End();
            CloseAbility();
            CloseHunt();
            Hunt?.ClearMarks();
            Stage?.Clear();
            D22Look.Unlock();
            mixer?.Hide();
            UI.ShowLoading(scene == D22Bootstrap.SceneName ? "正在准备 Livehouse" : "加载中");
            var opened = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            while (opened != null && !opened.isDone)
            {
                UI.SetLoadProgress(Mathf.Clamp01(opened.progress / 0.9f) * (scene == D22Bootstrap.SceneName ? 0.2f : 1f));
                yield return null;
            }
            Chapter = scene;
            phantom?.OnChapter(scene);
            bottle = null;
            recordShop = FindAnyObjectByType<D22RecordShop>();
            if (scene == "D22_RecordShop" && recordShop)
            {
                Shop = recordShop.gameObject.AddComponent<D22ShopWish>();
                Shop.Bind(this, recordShop, phantom, story.shopWish, ShopWish);
                if (ShopWish.Phase != WishPhase.Unmet) SpawnBottle();
            }
            if (scene == "D22_Bootstrap")
            {
                var bootstrap = FindAnyObjectByType<D22Bootstrap>();
                while (!bootstrap || !bootstrap.Ready || !Camera.main)
                {
                    UI.SetLoadProgress(0.2f + (bootstrap ? bootstrap.Progress : 0f) * 0.8f);
                    yield return null;
                }
                UI.SetLoadProgress(1f);
                yield return null;
                Stage?.Bind(bootstrap);
                phantom?.PlaceLivehouse(bootstrap);
                mixer?.Show();
            }
            else Stage?.Bind(null);
            yield return null;
            // The livehouse exits belong to additive scenes loaded by the bootstrap.
            exits = FindObjectsByType<D22Exit>();
            bool choosingSong = scene == "D22_Performance" && mixer != null && mixer.HasScore;
            finaleChoice = choosingSong;
            if (choosingSong)
            {
                onFinale = true;
                heardPlaylist = false;
                playlistHeld = true;
                if (audioSource.isPlaying) audioSource.Stop();
            }
            else if (scene != "D22_Performance") EnsurePlaylist();
            if (scene == "D22_Menu")
            {
                D22Feel.Clear();
                QuietBed();
                UI.ShowMenu();
            }
            else
            {
                SetupMood();
                blocked = false;
                UI.ShowHUD();
                if (Shop) Shop.Enter();
                else if (scene == "D22_Hutong")
                {
                    Field = new GameObject("Xiaoman").AddComponent<D22LaneWish>();
                    Field.Bind(this, phantom, Journey.Lane, story.laneWish);
                }
                else if (IsLivehouse)
                {
                    Field = new GameObject("One song in the audience").AddComponent<D22VenueWish>();
                    Field.Bind(this, phantom, Journey.Band, story.bandWish);
                }
                else if (scene == "D22_Performance") OfferFinale();
            }
            Loading = false;
        }

        internal void WishModal(bool open)
        {
            blocked = open;
            if (open) D22Look.Unlock();
            else UI.ShowHUD();
        }

        void Resume()
        {
            blocked = false;
            UI.ShowHUD();
        }

        public void Dialogue(D22Line[] lines, Action after, string title = "D-22", bool autoAdvance = false)
        {
            if (MixerOpen) mixer.ClosePanel();
            ClosePanels();
            D22Look.Unlock();
            blocked = true;
            UI.ShowDialogue(title, lines, after, autoAdvance);
        }

        public void ResumeHunt(string id)
        {
            blocked = false;
            D22Look.Unlock();
            if (Hunt != null && Hunt.TryOpen(id)) UI.ShowMinigame();
            else UI.ShowHUD();
        }

        public void CloseHunt()
        {
            if (Hunt == null || !Hunt.Open) return;
            Hunt.Close();
            if (!blocked && !Loading) UI.ShowHUD();
        }

        public void ResumeStage(string id)
        {
            blocked = false;
            D22Look.Unlock();
            if (Stage != null && Stage.TryOpen(id)) UI.ShowMinigame();
            else UI.ShowHUD();
        }

        public void CloseStage()
        {
            if (Stage == null || !Stage.Open) return;
            Stage.Close();
            if (!blocked && !Loading) UI.ShowHUD();
        }

        public void Pause()
        {
            if (Loading) return;
            ClosePanels();
            D22Look.Unlock();
            blocked = true;
            UI.ShowPause(Resume);
        }

        public void NoteWalk()
        {
            Abilities.Learn("walk");
        }

        public void GrantRecorded(string id)
        {
            if (id == "drink") HasDrink = true;
            Hunt?.MarkHeard(id);
            bool fresh = Abilities != null && Abilities.Learn(id);
            if (fresh && UI != null) UI.HighlightSlot(id);
            if (Shop && id == "drink") { Shop.OnRecord(); return; }
            if (Field) { Field.Recorded(id); return; }
            D22Line[] lines = id == "drink" ? story?.wine
                : id == "cricket" ? story?.cricketTalk
                : id == "pigeon" ? story?.pigeonTalk
                : id == "scissors" ? story?.grindTalk
                : id == "guitar" ? story?.guitarTalk
                : id == "bass" ? story?.bassTalk
                : id == "drums" ? story?.drumTalk
                : null;
            if (fresh && lines != null && lines.Length > 0) Dialogue(lines, Resume);
        }

        public void RequestDrink() => ToggleAbility("drink");

        public bool ToggleAbility(string id)
        {
            if (blocked || Loading || MixerOpen || Abilities == null || !Abilities.CanOpen(id)) return false;
            bool hunt = id == "cricket" || id == "pigeon" || id == "scissors";
            bool stage = id == "guitar" || id == "bass" || id == "drums";
            string huntId = hunt ? D22Hunt.HuntId(id) : null;
            if (Abilities.OpenId == id || (stage && Stage.Game == id) || (hunt && Hunt.Game == huntId))
            {
                ClosePanels();
                return false;
            }
            if (hunt && Hunt.CooldownLeft(huntId) > 0) return false;
            if (id == "drink" && (!HasDrink || (Shop && !Shop.CanPour()))) return false;
            ClosePanels();
            if (hunt) { ResumeHunt(huntId); return HuntOpen; }
            if (stage) { ResumeStage(id); return StageOpen; }
            bool opened = Abilities.Toggle(id);
            D22Look.Unlock();
            if (opened) UI.ShowAbility();
            else UI.ShowHUD();
            return opened;
        }

        void ClosePanels()
        {
            CloseAbility();
            CloseHunt();
            CloseStage();
        }

        public void CloseAbility()
        {
            if (Abilities == null || !Abilities.Open) return;
            Abilities.Close();
            if (!blocked && !Loading) UI.ShowHUD();
        }

        void FinishPour()
        {
            if (Shop)
            {
                Resume();
                Shop.OnServed();
                return;
            }
            cooldown = Time.unscaledTime + 3;
            Sips++;
            if (Chapter != "D22_Hutong" && !IsLivehouse && Chapter != "D22_Performance" && Sips >= 5)
            {
                blocked = true;
                D22Look.Unlock();
                UI.ShowEnding("声音还在。先歇一会儿。", () => LoadSpace("D22_Menu"));
            }
            else Resume();
        }

        void Update()
        {
            var k = Keyboard.current;
            TickPlaylist();
            if (Abilities != null)
                Abilities.WalkHot = !blocked && k != null && (k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed);
            if (!Loading && UI != null && UI.OffersLevelSkip && k != null && k.rightBracketKey.wasPressedThisFrame)
            { SkipChapter(); return; }
            if ((Conductor.Running || mixer.Conducting) && k != null && k.tabKey.wasPressedThisFrame)
                Listening = !Listening;
            if (Conductor != null && Conductor.Running)
            {
                if (Journey.Band.Did("countIn") && Conductor.SecondsLeft < 2.5f)
                {
                    bedGain = Mathf.SmoothStep(0, 1, Conductor.SecondsLeft / 2.5f);
                    ApplyMusicLevel();
                }
                int slot = Listening ? -1 : ReadPerformKey(k);
                if (Conductor.Tick(Time.unscaledDeltaTime, slot, out int played) )
                {
                    if (played >= 0) Abilities?.TapSlot(played);
                    FinishSong();
                }
                else if (played >= 0) Abilities?.TapSlot(played);
                return;
            }
            if (mixer != null && mixer.BedOn)
            {
                bool conduct = mixer.Conducting;
                ReadPerformIds(conduct && !Listening && mixer.Holes ? k : null);
                bool done = mixer.TickSong(Time.unscaledDeltaTime, performIds, performCount, Listening);
                if (conduct)
                {
                    if (done) FinishSong();
                    return;
                }
            }
            if (UI != null && UI.InCredits)
            {
                if (!ownFinale && bedGain < 1f)
                {
                    bedGain = Mathf.MoveTowards(bedGain,1f,Time.unscaledDeltaTime);
                    ApplyMusicLevel();
                }
                return;
            }
            if (Shop && !Loading && Shop.HandleOverlay(k)) return;
            if (Field && !Loading && Field.Overlay(k)) return;
            if (k != null && k.escapeKey.wasPressedThisFrame)
            {
                if (UI.Paused) { Resume(); return; }
                if (MixerOpen && !blocked) { mixer.ClosePanel(); return; }
                if (!blocked && (StageOpen || HuntOpen || AbilityOpen)) { ClosePanels(); return; }
                if (!blocked) Pause();
            }
            if (!blocked && !Loading && !MixerOpen && k != null) HandleAbilityKeys(k);
            Abilities?.Tick(FinishPour);
            Hunt?.Tick(Camera.main, ReferenceLevel);
            Stage?.Tick();
            if (blocked || Loading || AbilityOpen || HuntOpen || StageOpen || MixerOpen || !Camera.main) return;
            if (k != null && k.vKey.wasPressedThisFrame) phantom?.Toggle();
            var camera = Camera.main;
            var exit = NearestExit(camera.transform.position);
            if (Shop)
            {
                Shop.Tick(camera.transform, exit);
                UI.UpdateHUD(Shop.Hint, 0);
                if (k != null && k.eKey.wasPressedThisFrame) TryInteract();
                return;
            }
            bool atExit = exit && (!IsLivehouse || exit.nextScene == "D22_Hutong");
            if (IsLivehouse && !loftHeard && InLoft(camera.transform.position) && !Field.Playing)
            { MeetLoft(); return; }
            string hint = Field ? Field.Tick(camera, atExit) : phantom?.PendingHint();
            if (Field && Field.Talking) return;
            if (Field && !Field.Playing && IsLivehouse && mixer != null && mixer.Near(camera))
                hint = "E  混音";
            else if (atExit && (!Field || IsLivehouse) && !(Field && Field.Playing))
                hint = "E  " + (string.IsNullOrEmpty(exit.label) ? "出去" : ShortLabel(exit.label));
            else if (Chapter == D22BridgeBlockout.SceneName && string.IsNullOrEmpty(hint))
                hint = phantom != null && phantom.IsRecorded("bridge") ? "走到对面" : "V 暗影";
            UI.UpdateHUD(hint, Abilities != null ? Abilities.CooldownLeft : Mathf.Max(0, cooldown - Time.unscaledTime));
            if (k != null && k.eKey.wasPressedThisFrame) TryInteract();
        }

        void LateUpdate()
        {
            if (Loading || !Camera.main) return;
            D22Feel.SetTipsy(Sips >= 2);
            bool moving = !blocked && !AbilityOpen && !HuntOpen && !StageOpen && !MixerOpen && (Conductor == null || !Conductor.Running) && (mixer == null || !mixer.Conducting);
            if (!moving) return;
            D22Feel.Apply(Camera.main, ReducedMotion);
        }

        void HandleAbilityKeys(Keyboard k)
        {
            if (k.digit1Key.wasPressedThisFrame) ToggleAbility("drink");
            else if (k.digit2Key.wasPressedThisFrame) ToggleAbility("cricket");
            else if (k.digit3Key.wasPressedThisFrame) ToggleAbility("pigeon");
            else if (k.digit4Key.wasPressedThisFrame) ToggleAbility("scissors");
            else if (k.digit5Key.wasPressedThisFrame) ToggleAbility("guitar");
            else if (k.digit6Key.wasPressedThisFrame) ToggleAbility("bass");
            else if (k.digit7Key.wasPressedThisFrame) ToggleAbility("drums");
        }

        public void TryInteract()
        {
            if (blocked || Loading || AbilityOpen || HuntOpen || StageOpen || MixerOpen || !Camera.main) return;
            var camera = Camera.main;
            if (Shop)
            {
                Shop.Interact(camera.transform, NearestExit(camera.transform.position));
                return;
            }
            if (Field && Field.Playing) return;
            if (IsLivehouse && mixer != null && mixer.Near(camera)) { mixer.OpenPanel(); return; }
            var exit = NearestExit(camera.transform.position);
            if (Field && (!IsLivehouse || !exit || exit.nextScene != "D22_Hutong"))
            {
                Field.Interact(camera, exit && exit.nextScene == D22Bootstrap.SceneName);
                return;
            }
            if (!exit) return;
            if (exit.nextScene == "END") RollCredits();
            else LoadSpace(exit.nextScene);
        }

        D22Exit NearestExit(Vector3 position)
        {
            D22Exit nearest = null;
            float distance = float.MaxValue;
            foreach (var exit in exits)
            {
                if (!exit || !exit.isActiveAndEnabled) continue;
                float candidate = Vector3.Distance(position, exit.transform.position);
                if (candidate < exit.radius && candidate < distance) { nearest = exit; distance = candidate; }
            }
            return nearest;
        }

        void MeetLoft()
        {
            if (loftHeard || story.loft == null || story.loft.Length == 0) return;
            loftHeard = true;
            Dialogue(story.loft, Resume, "二楼");
        }

        static bool InLoft(Vector3 p)
        {
            return p.y > 3.05f && p.y < 5.2f && p.x > -3.5f && p.x < 3.5f && p.z > 4f && p.z < 8.6f;
        }

        void OfferFinale()
        {
            if (Journey.Band.Did("countIn") && Camera.main &&
                Camera.main.TryGetComponent<D22ScanWalk>(out var scan))
                scan.FrameAudience(Journey.Seat);
            if (finaleChoice && story.finaleAsk != null && story.finaleAsk.choices != null && story.finaleAsk.choices.Length >= 2)
            {
                blocked = true;
                D22Look.Unlock();
                UI.ShowChoices(story.finaleAsk, PickFinale);
                return;
            }
            finaleChoice = false;
            PlayFinale();
            PlayChorus();
        }

        void PickFinale(int index)
        {
            finaleChoice = false;
            if (index == 1) PlayOwnFinale();
            else PlayFinale();
            PlayChorus();
        }

        void PlayOwnFinale()
        {
            ownFinale = true;
            finaleChoice = false;
            heardPlaylist = false;
            onFinale = true;
            playlistHeld = true;
            audioSource.Stop();
            audioSource.clip = null;
            mixer.StartBed();
        }

        void PlayChorus()
        {
            if (Journey.Band.Did("countIn")) BeginSong();
            else AskWhy(BeginSong);
        }

        internal void AskWhy(Action after)
        {
            void Continue() { Resume(); after(); }
            if (story.chorus == null || story.chorusAsk == null) { Continue(); return; }
            Dialogue(story.chorus, () =>
            {
                UI.ShowChoices(story.chorusAsk, i =>
                {
                    var follow = i == 0 ? story.remembered : i == 1 ? story.finishSong : story.unsure;
                    Dialogue(follow, Continue);
                });
            });
        }

        void BeginSong()
        {
            Listening = Journey.Band.Did("countIn");
            blocked = true;
            ClosePanels();
            D22Look.Unlock();
            if (ownFinale && mixer != null && mixer.HasScore)
            {
                mixer.StartPerformance(D22LoftMixer.PerformLoops);
                if (mixer.Conducting)
                {
                    UI.ShowConduct();
                    return;
                }
            }
            ownFinale = false;
            if (audioSource.clip != finaleClip || !audioSource.isPlaying) PlayFinale();
            Conductor.Begin();
            UI.ShowConduct();
        }

        void FinishSong()
        {
            Listening = false;
            if (Journey.Band.Did("countIn"))
            {
                mixer?.StopBed();
                // Leave space for the closing lines without losing the song position.
                audioSource.Pause();
                playlistHeld = true;
                Dialogue(story.drummerEnd, () =>
                {
                    Journey.Band.Fulfil(Journey.Seat);
                    Dialogue(story.studioEnd, RollCredits, "解忧录音室", autoAdvance:true);
                }, "鼓手", autoAdvance:true);
            }
            else if (story.aftersong != null && story.aftersong.Length > 0) Dialogue(story.aftersong, RollCredits, "演唱完", autoAdvance:true);
            else RollCredits();
        }

        void RollCredits()
        {
            if (UI.InCredits || Loading) return;
            blocked = true;
            Listening = false;
            finaleChoice = false;
            Conductor.End();
            D22Look.Unlock();
            if (ownFinale && mixer.HasScore)
            {
                // Play the full arrangement, with no rhythm-game holes.
                mixer.StopBed();
                mixer.StartBed();
            }
            else
            {
                if (finaleClip && audioSource.clip == finaleClip && !audioSource.isPlaying)
                {
                    bedGain = 0;
                    ApplyMusicLevel();
                    audioSource.UnPause();
                }
                PlayFinale();
            }
            UI.ShowCredits(story.credits, () => LoadSpace("D22_Menu"));
        }

        static int ReadPerformKey(Keyboard k)
        {
            if (k == null) return -1;
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 1;
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return 2;
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) return 3;
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) return 4;
            if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) return 5;
            if (k.digit7Key.wasPressedThisFrame || k.numpad7Key.wasPressedThisFrame) return 6;
            return -1;
        }

        void ReadPerformIds(Keyboard k)
        {
            performCount = 0;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) performIds[performCount++] = "drink";
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) performIds[performCount++] = "cricket";
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) performIds[performCount++] = "pigeon";
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) performIds[performCount++] = "scissors";
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) performIds[performCount++] = "guitar";
            if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) performIds[performCount++] = "bass";
            if (k.digit7Key.wasPressedThisFrame || k.numpad7Key.wasPressedThisFrame) performIds[performCount++] = "drums";
        }

        static string ShortLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "进去";
            int slash = label.IndexOf(" / ", StringComparison.Ordinal);
            return slash > 0 ? label.Substring(0, slash) : label;
        }

        internal void SpawnBottle()
        {
            if (bottle) return;
            var spawn = recordShop ? recordShop.bottleSpawn : null;
            var pickupPrefab = recordShop && recordShop.bottlePrefab ? recordShop.bottlePrefab : bottlePrefab;
            bottle = Instantiate(pickupPrefab, spawn ? spawn.position : new Vector3(-.36f, -.68f, -1.72f), spawn ? spawn.rotation : Quaternion.Euler(0, 160, 0));
            if (spawn)
            {
                var renderers = bottle.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    bottle.transform.position += new Vector3(spawn.position.x - bounds.center.x, spawn.position.y - bounds.min.y, spawn.position.z - bounds.center.z);
                }
            }
            bottle.name = "Wine Pickup";
            if (!ShopWish.Recorded("drink")) phantom?.AttachBottle(bottle);
        }

        public void AttachRecordSource(string id, GameObject body, AudioClip clip, float aimRange, float hearRange, Vector3 fallback, float beaconHeight)
        {
            phantom?.AttachSource(id, body, clip, aimRange, hearRange, fallback, beaconHeight);
        }

        void BuildPlaylist()
        {
            var songs = new System.Collections.Generic.List<AudioClip>();
            if (music != null)
            {
                foreach (var clip in music)
                {
                    if (!clip) continue;
                    if (IsFinale(clip)) finaleClip = clip;
                    else songs.Add(clip);
                }
            }
            playlist = songs.ToArray();
        }

        static bool IsFinale(AudioClip clip)
        {
            string name = clip.name;
            return name.IndexOf("Zhong Nan Hai", StringComparison.OrdinalIgnoreCase) >= 0 || name.Contains("中南海");
        }

        void HoldPlaylist()
        {
            heardPlaylist = false;
            playlistHeld = true;
            audioSource.Pause();
        }

        void EnsurePlaylist()
        {
            if (playlist == null || playlist.Length == 0) return;
            if (playlistHeld)
            {
                playlistHeld = false;
                if (audioSource.clip != null && audioSource.clip != finaleClip)
                {
                    onFinale = false;
                    audioSource.loop = false;
                    audioSource.UnPause();
                    if (!audioSource.isPlaying) audioSource.Play();
                    return;
                }
            }
            if (onFinale)
            {
                onFinale = false;
                heardPlaylist = false;
                playlistIndex = (playlistIndex + 1) % playlist.Length;
                PlayCurrent();
                return;
            }
            if (audioSource.isPlaying) return;
            if (playlistIndex < 0) playlistIndex = 0;
            PlayCurrent();
        }

        void PlayFinale()
        {
            ownFinale = false;
            mixer?.StopBed();
            if (!finaleClip)
            {
                EnsurePlaylist();
                return;
            }
            heardPlaylist = false;
            onFinale = true;
            audioSource.loop = true;
            if (audioSource.clip == finaleClip && audioSource.isPlaying) return;
            audioSource.clip = finaleClip;
            audioSource.Play();
        }

        void PlayCurrent()
        {
            if (playlist == null || playlist.Length == 0) return;
            playlistIndex = Mathf.Clamp(playlistIndex, 0, playlist.Length - 1);
            onFinale = false;
            audioSource.loop = false;
            audioSource.clip = playlist[playlistIndex];
            audioSource.Play();
        }

        void TickPlaylist()
        {
            if (onFinale || playlistHeld || playlist == null || playlist.Length == 0) return;
            if (audioSource.isPlaying) heardPlaylist = true;
            else if (heardPlaylist)
            {
                heardPlaylist = false;
                playlistIndex = (playlistIndex + 1) % playlist.Length;
                PlayCurrent();
            }
        }

        void SetupMood()
        {
            if (!moodVolume)
            {
                var go = new GameObject("Story Mood");
                go.transform.SetParent(transform, false);
                moodVolume = go.AddComponent<Volume>();
                moodVolume.isGlobal = true;
                moodVolume.priority = 50;
            }
            if (moodProfile) Destroy(moodProfile);
            var look = D22Feel.Current;
            moodVolume.weight = D22Feel.Active == D22Feel.Kind.None ? 0f : 1f;
            moodProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            moodVolume.sharedProfile = moodProfile;
            var color = moodProfile.Add<ColorAdjustments>(true);
            color.postExposure.Override(look.exposure);
            color.contrast.Override(look.contrast);
            color.saturation.Override(look.saturation);
            color.colorFilter.Override(look.filter);
            var vignette = moodProfile.Add<Vignette>(true);
            vignette.intensity.Override(look.vignette);
            vignette.smoothness.Override(look.vignetteSoft);
            var bloom = moodProfile.Add<Bloom>(true);
            // Keep story mood Bloom subordinate to the calibrated Livehouse
            // lighting. The old values (.7 intensity / .75 threshold) turned
            // every drum and bar lamp into a large white halo in URP.
            bloom.intensity.Override(Mathf.Min(look.bloom, .12f));
            bloom.threshold.Override(Mathf.Max(look.bloomAt, 1.45f));
            bloom.scatter.Override(.65f);
            bloom.clamp.Override(4f);
            bloom.highQualityFiltering.Override(true);
            var chroma = moodProfile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(look.chroma);
            if (look.mix == 0)
            {
                OpenBed(1.45f, .72f, 20000f, AudioReverbPreset.Off, 0f);
                Hunt?.SetBed(.4f);
            }
            else if (look.mix == 1)
            {
                OpenBed(.32f, 0f, 22000f, AudioReverbPreset.Off, 0f);
                Hunt?.SetBed(1.7f);
            }
            else if (look.mix == 2)
            {
                OpenBed(.5f, .18f, 480f, AudioReverbPreset.Cave, .34f);
                Hunt?.SetBed(.12f);
            }
            else QuietBed();
        }

        void OpenBed(float gain, float distort, float cutoff, AudioReverbPreset room, float humLevel)
        {
            bedGain = gain;
            ApplyMusicLevel();
            distortion.distortionLevel = distort;
            lowPass.cutoffFrequency = cutoff;
            reverb.reverbPreset = room;
            if (finaleChoice)
            {
                if (audioSource.isPlaying) audioSource.Stop();
                if (hum && hum.isPlaying) hum.Stop();
                return;
            }
            playlistHeld = false;
            if (audioSource.clip == null || audioSource.clip == finaleClip)
            {
                if (playlist != null && playlist.Length > 0)
                {
                    if (playlistIndex < 0) playlistIndex = 0;
                    onFinale = false;
                    audioSource.loop = false;
                    audioSource.clip = playlist[playlistIndex];
                }
            }
            if (audioSource.clip != null && audioSource.clip != finaleClip && !audioSource.isPlaying)
            {
                audioSource.UnPause();
                if (!audioSource.isPlaying) audioSource.Play();
            }
            if (humLevel > .01f)
            {
                EnsureHum();
                hum.volume = humLevel;
                if (!hum.isPlaying) hum.Play();
            }
            else if (hum && hum.isPlaying) hum.Stop();
        }

        void QuietBed()
        {
            bedGain = 1f;
            ApplyMusicLevel();
            if (distortion) distortion.distortionLevel = 0f;
            if (lowPass) lowPass.cutoffFrequency = 22000f;
            if (reverb) reverb.reverbPreset = AudioReverbPreset.Off;
            if (hum && hum.isPlaying) hum.Stop();
            Hunt?.SetBed(1f);
            if (moodVolume) moodVolume.weight = D22Feel.Active == D22Feel.Kind.None ? 0f : moodVolume.weight;
        }

        public void SetShadowMusic(bool ducked)
        {
            shadowBed = ducked ? ShadowMusic : 1f;
            ApplyMusicLevel();
        }

        public void SetMixerBed(bool on)
        {
            mixerBed = on ? 1f : 0f;
            ApplyMusicLevel();
        }

        void ApplyMusicLevel()
        {
            if (audioSource) audioSource.volume = musicLevel * bedGain * shadowBed * mixerBed;
        }

        void EnsureHum()
        {
            if (hum) return;
            hum = gameObject.AddComponent<AudioSource>();
            hum.playOnAwake = false;
            hum.loop = true;
            hum.spatialBlend = 0;
            int rate = 22050;
            int n = rate;
            var clip = AudioClip.Create("mains-hum", n, 1, rate, false);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Sin(t * 50f * Mathf.PI * 2f) * .55f
                    + Mathf.Sin(t * 100f * Mathf.PI * 2f) * .18f
                    + Mathf.Sin(t * 150f * Mathf.PI * 2f) * .08f;
            }
            clip.SetData(data, 0);
            hum.clip = clip;
        }
    }
}
