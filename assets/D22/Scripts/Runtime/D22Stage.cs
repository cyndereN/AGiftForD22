using System;
using System.Collections.Generic;
using UnityEngine;

namespace D22
{
    // Free play and recording anchors. Story progression belongs to D22VenueWish.
    public sealed class D22Stage
    {
        public const float BassWalk = 2.4f;
        static readonly Vector3 ScanIntroSpot = new Vector3(-1.1f, 0f, -9f);
        static readonly Vector3 ScanStageSpot = new Vector3(-1.1f, 0f, -20f);
        static readonly Vector2[] Moles =
        {
            new Vector2(.22f, .58f),
            new Vector2(.5f, .4f),
            new Vector2(.78f, .58f)
        };

        readonly D22GameFlow flow;
        readonly List<D22WorldMark> marks = new();
        readonly bool[] swept = new bool[6];
        float strumX = -1;
        D22WorldMark drumMark, guitarMark, bassMark;
        Vector3 introSpot = ScanIntroSpot, stageSpot = ScanStageSpot;
        Vector3 drumSpot = new Vector3(-3.1f, .7f, -15.6f);
        Vector3 guitarSpot = new Vector3(-1.1f, .95f, -16.4f);
        Vector3 bassSpot = new Vector3(1.1f, .7f, -15.6f);
        float introRadius = 8, stageRadius = 7;
        float moleLife, moleGap;
        int mole = -1;

        public string Game { get; private set; }
        public bool Open => Game != null;
        public bool Spawned { get; private set; }
        public Vector3 StageSpot => stageSpot;
        public Vector3 DrumSpot => drumSpot;
        public Vector3 GuitarSpot => guitarSpot;
        public Vector3 BassSpot => bassSpot;
        public float Walker { get; private set; }
        public bool BassHeld { get; private set; }
        public int Mole => mole;
        public float MoleUp => mole < 0 ? 0 : Mathf.Clamp01(moleLife / .28f);
        public IReadOnlyList<D22WorldMark> Marks => marks;

        public D22Stage(D22GameFlow host) { flow = host; }

        public void Bind(D22Bootstrap livehouse)
        {
            introSpot = livehouse ? livehouse.introSpot : ScanIntroSpot;
            introRadius = livehouse ? livehouse.introRadius : 8;
            stageSpot = livehouse ? livehouse.stageSpot : ScanStageSpot;
            stageRadius = livehouse ? livehouse.stageRadius : 7;
            drumSpot = livehouse ? livehouse.drumSpot : new Vector3(-3.1f, .7f, -15.6f);
            guitarSpot = livehouse ? livehouse.guitarSpot : new Vector3(-1.1f, .95f, -16.4f);
            bassSpot = livehouse ? livehouse.bassSpot : new Vector3(1.1f, .7f, -15.6f);
        }

        public void Clear()
        {
            Close();
            foreach (var m in marks) if (m) UnityEngine.Object.Destroy(m.gameObject);
            marks.Clear();
            drumMark = guitarMark = bassMark = null;
            Spawned = false;
            Walker = 0;
            mole = -1;
        }

        public void Spawn()
        {
            if (Spawned) return;
            Spawned = true;
            drumMark = Make(D22MarkKind.Drum, drumSpot, 1.35f);
            guitarMark = Make(D22MarkKind.Guitar, guitarSpot, 1.35f);
            bassMark = Make(D22MarkKind.Bass, bassSpot, 1.35f);
            flow.AttachRecordSource("drums", null, flow.Abilities?.FieldLoop("drums"), 3.6f, 10f, drumSpot, 0.55f);
            flow.AttachRecordSource("guitar", null, flow.Abilities?.FieldLoop("guitar"), 3.6f, 10f, guitarSpot, 0.7f);
            flow.AttachRecordSource("bass", null, flow.Abilities?.FieldLoop("bass"), 3.6f, 10f, bassSpot, 0.7f);
        }

        public bool NearIntro(Camera camera) => camera && Flat(camera.transform.position, introSpot) < introRadius;
        public bool NearStage(Camera camera) => camera && Flat(camera.transform.position, stageSpot) < stageRadius;

        public bool TryOpen(string id)
        {
            if (Open || (id != "drums" && id != "guitar" && id != "bass")) return false;
            Game = id;
            Walker = 0;
            BassHeld = false;
            strumX = -1;
            mole = -1;
            moleGap = .35f;
            for (int i = 0; i < swept.Length; i++) swept[i] = false;
            return true;
        }

        public void Close()
        {
            Game = null;
            BassHeld = false;
            mole = -1;
        }

        public void Tick()
        {
            if (Game == "drums") TickMoles();
            else if (Game == "bass") TickBass();
        }

        public void Pointer(Vector2 n, bool down, bool drag, bool up)
        {
            if (Game == "drums" && down) Hit(n);
            else if (Game == "guitar" && (down || drag)) Strum(n, down);
            else if (Game == "guitar" && up)
            {
                for (int i = 0; i < swept.Length; i++) swept[i] = false;
                strumX = -1;
            }
            else if (Game == "bass")
            {
                if (up) BassHeld = false;
                else if (down || drag) BassHeld = n.y > .38f && n.y < .62f;
            }
        }

        public Vector2 MolePos(int i) => Moles[Mathf.Clamp(i, 0, Moles.Length - 1)];

        void TickMoles()
        {
            float dt = Time.unscaledDeltaTime;
            if (mole >= 0)
            {
                moleLife -= dt;
                if (moleLife <= 0) { mole = -1; moleGap = .2f; }
                return;
            }
            moleGap -= dt;
            if (moleGap > 0) return;
            mole = UnityEngine.Random.Range(0, Moles.Length);
            moleLife = 1.15f;
        }

        void Hit(Vector2 n)
        {
            if (mole < 0) return;
            if (Vector2.Distance(n, Moles[mole]) > .12f) return;
            mole = -1;
            moleGap = .18f;
            flow.Abilities?.PlayDrum(UnityEngine.Random.Range(0, 3));
        }

        void Strum(Vector2 n, bool fresh)
        {
            if (fresh)
            {
                for (int i = 0; i < swept.Length; i++) swept[i] = false;
                strumX = n.x;
            }
            float from = strumX < 0 ? n.x : strumX;
            strumX = n.x;
            for (int i = 0; i < 6; i++)
            {
                float x = (i + 1) / 7f;
                if (from < x == n.x < x && Mathf.Abs(n.x - x) > .04f) continue;
                if (swept[i]) continue;
                swept[i] = true;
                flow.Abilities?.PlayGuitar(i);
            }
            for (int i = 0; i < swept.Length; i++) if (!swept[i]) return;
            for (int i = 0; i < swept.Length; i++) swept[i] = false;
        }

        void TickBass()
        {
            if (!BassHeld) { Walker = 0; return; }
            Walker += Time.unscaledDeltaTime / BassWalk;
            int fret = Mathf.Clamp(Mathf.FloorToInt(Walker * 4), 0, 3);
            if (Walker < 1f) return;
            Walker = 0;
            flow.Abilities?.PlayBass(fret);
        }

        D22WorldMark Make(D22MarkKind kind, Vector3 pos, float radius)
        {
            var go = new GameObject("Mark " + kind);
            go.transform.position = pos;
            var mark = go.AddComponent<D22WorldMark>();
            mark.kind = kind;
            mark.radius = radius;
            marks.Add(mark);
            return mark;
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0;
            return Vector3.Distance(a, b);
        }
    }
}
