using System;
using System.Collections.Generic;
using System.Globalization;
using static TempestOrigins.Core.DialogueGraph;

namespace TempestOrigins.Core
{
    public sealed class DialogueSession
    {
        public const int HistoryLimit = 120;
        public const int PageSize = 4;
        public const int LinesPerSave = 4096;
        private const double LettersPerSecond = 36;
        private readonly List<(string Speaker, string Text)> history = new List<(string, string)>();
        private readonly HashSet<string> read;
        private int[] ends;
        private string key;
        private double elapsed;
        private double wait;

        public IReadOnlyList<(string Speaker, string Text)> History => history;
        public int Page { get; private set; }
        public int Pages => Math.Max(1, (history.Count + PageSize - 1) / PageSize);
        public Conversation Current { get; private set; }
        public int Index { get; private set; }
        public Node Line => Current.nodes[Index];
        public int Visible { get; private set; }
        public bool Finished { get; private set; }
        public bool Revealed => Visible == Line.text.Length;
        public bool CanChoose => !Finished && Revealed && Index == Current.nodes.Length-1 && Current.choices.Length != 0;
        public bool WasRead { get; private set; }
        public bool Auto { get; private set; }
        public bool Hidden { get; private set; }
        public bool LogOpen { get; private set; }
        public int Selection { get; private set; }
        public bool Paused => Hidden || LogOpen || Finished;

        public DialogueSession(HashSet<string> readLines)
        {
            read = readLines ?? throw new ArgumentNullException(nameof(readLines));
            Finished = true;
        }

        public void Begin(Conversation conversation)
        {
            if (conversation?.nodes == null || conversation.nodes.Length == 0)
                throw new ArgumentException("Dialogue requires at least one line");
            Current = conversation;
            Index = Selection = Page = 0;
            Hidden = LogOpen = Finished = false;
            Prepare();
        }

        private void Prepare()
        {
            Visible = 0;
            wait = elapsed = 0;
            // TMP consumes code points. Keep combining marks with their base character.
            int[] starts = StringInfo.ParseCombiningCharacters(Line.text);
            ends = new int[starts.Length];
            for (int i = 0; i < ends.Length; i++) ends[i] = i+1 == ends.Length ? Line.text.Length : starts[i+1];

            // Include the text so variants of room, Echo and memory dialogue never skip one another.
            ulong stamp = 14695981039346656037UL;
            foreach (char c in Current.id + "|" + Index + "|" + Line.speaker + "|" + Line.text)
                stamp = unchecked((stamp ^ c) * 1099511628211UL);
            key = stamp.ToString("x16", CultureInfo.InvariantCulture);
            WasRead = read.Contains(key);
        }

        private void Append(string who, string text)
        {
            if (history.Count == HistoryLimit) history.RemoveAt(0);
            history.Add((who, text));
        }

        private void Reveal()
        {
            if (Revealed) return;
            Visible = Line.text.Length;
            if (read.Count < LinesPerSave) read.Add(key);
            Append(Line.speaker, Line.text);
            wait = 0;
        }

        public void ToggleLog()
        {
            if (Finished || Hidden) return;
            LogOpen = !LogOpen;
            Page = 0;
        }

        public void Scroll(int direction)
        {
            if (LogOpen) Page = Math.Max(0, Math.Min(Pages - 1, Page + Math.Sign(direction)));
        }

        public void ToggleHide()
        {
            if (!Finished && !LogOpen) Hidden = !Hidden;
        }

        public void ToggleAuto()
        {
            if (Paused) return;
            Auto = !Auto;
            wait = 0;
        }

        public void Move(int direction)
        {
            if (Paused || !CanChoose) return;
            int count = Current.choices.Length;
            Selection = (Selection + Math.Sign(direction) + count) % count;
        }

        public void MoveRow(int direction)
        {
            if (Paused || !CanChoose || direction == 0) return;
            int count = Current.choices.Length;
            if (count <= 2) { Move(direction); return; }
            int row = Selection / 2;
            Selection = Math.Min((1 - row)*2 + Selection%2, count-1);
        }

        public void Tick(double seconds, bool skipRead)
        {
            if (Paused || CanChoose || seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return;
            elapsed += seconds;
            if (skipRead && WasRead)
            {
                Reveal();
                if (!CanChoose && elapsed >= 0.12) Advance();
                return;
            }
            if (!Revealed)
            {
                int count = (int)Math.Min(ends.Length, elapsed * LettersPerSecond);
                if (count == ends.Length) Reveal();
                else if (count > 0) Visible = ends[count-1];
                return;
            }
            if (!Auto || skipRead) return;
            wait += seconds;
            if (wait >= 1.15 + ends.Length * 0.023) Advance();
        }

        public void Advance()
        {
            if (Paused) return;
            if (!Revealed) { Reveal(); return; }
            if (CanChoose) return;
            if (Index + 1 == Current.nodes.Length) { Finished = true; return; }
            Index++;
            Prepare();
        }

        public void Choose(int index)
        {
            if (Paused || !CanChoose || index < 0 || index >= Current.choices.Length) return;
            Selection = index;
            Append("Your choice", Current.choices[index].label);
            Finished = true;
        }
    }
}
