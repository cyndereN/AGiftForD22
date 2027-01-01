using System;
using System.Collections.Generic;

namespace D22
{
    public enum WishPhase { Unmet, Accepted, Ready, Responding, Fulfilled }

    // Owned by the persistent game flow, never by an actor or a loaded scene.
    public sealed class D22Wish
    {
        readonly HashSet<string> required;
        readonly HashSet<string> recordings = new();
        readonly HashSet<string> actions = new();
        bool accepted;
        public string Node { get; private set; }
        public bool ClosingHeard { get; set; }
        public int Answer { get; private set; } = -1;
        public bool Fulfilled => Answer >= 0;
        public bool Recorded(string id) => recordings.Contains(id);
        public IReadOnlyList<string> Sounds { get; }
        public int RecordedCount => recordings.Count;
        public float RecordedFraction => required.Count == 0 ? 0 : (float)recordings.Count / required.Count;
        public bool Did(string id) => actions.Contains(id);
        public WishPhase Phase => Fulfilled ? WishPhase.Fulfilled
            : !accepted ? WishPhase.Unmet
            : !required.IsSubsetOf(recordings) ? WishPhase.Accepted
            : actions.Count == 0 ? WishPhase.Ready : WishPhase.Responding;

        public D22Wish(params string[] sounds)
        {
            required = new HashSet<string>(sounds);
            Sounds = Array.AsReadOnly(sounds);
        }
        public void Accept() => accepted = true;
        public bool Record(string id) => required.Contains(id) && recordings.Add(id);
        public bool Act(string id) => (Phase == WishPhase.Ready || Phase == WishPhase.Responding) && actions.Add(id);
        public bool Fulfil(int answer)
        {
            if (Phase != WishPhase.Responding || answer < 0) return false;
            Answer = answer;
            return true;
        }

        // The cursor remains on the current line until the player advances it.
        public void At(string node) => Node = node;
    }

    [Serializable] public sealed class D22EchoLine : D22Question
    {
        public string id, speaker, next;
    }

    public sealed class D22EchoDialogue
    {
        readonly Dictionary<string, D22EchoLine> lines = new();
        readonly D22Wish wish;
        public D22EchoDialogue(D22EchoLine[] script, D22Wish progress)
        {
            wish = progress;
            foreach (var line in script) lines.Add(line.id, line);
        }

        public D22EchoLine Current => string.IsNullOrEmpty(wish.Node) ? null : lines[wish.Node];
        public void Start(string id) => wish.At(id);
        public string Advance(int index)
        {
            var line = Current;
            if (line == null) return null;
            string next = line.next;
            if (line.choices != null && line.choices.Length > 0)
            {
                if (index < 0 || index >= line.choices.Length) return null;
                next = line.choices[index].note;
            }
            if (!string.IsNullOrEmpty(next) && next.StartsWith("@", StringComparison.Ordinal))
            {
                wish.At(null);
                return next;
            }
            wish.At(next);
            return null;
        }
    }
}
