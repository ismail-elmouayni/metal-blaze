namespace MetalSlugX.Game
{
    /// <summary>Arcade 3-letter name entry.</summary>
    public sealed class NameEntryModel
    {
        public const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ .!";

        private readonly int[] _letters = new int[3];

        public int Cursor { get; private set; }
        public bool IsDone { get; private set; }

        public string Name
        {
            get
            {
                return new string(new[] { Alphabet[_letters[0]], Alphabet[_letters[1]], Alphabet[_letters[2]] });
            }
        }

        public char CharAt(int i) => Alphabet[_letters[i]];

        public void Cycle(int delta)
        {
            int n = Alphabet.Length;
            _letters[Cursor] = ((_letters[Cursor] + delta) % n + n) % n;
        }

        public void Move(int delta)
        {
            Cursor = System.Math.Max(0, System.Math.Min(2, Cursor + delta));
        }

        public void Confirm()
        {
            if (Cursor < 2) Cursor++;
            else IsDone = true;
        }

        public void Back()
        {
            if (Cursor > 0) Cursor--;
        }
    }
}
