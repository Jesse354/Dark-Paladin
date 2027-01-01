using System;

namespace ClankerStudios.DarkPaladin.Narrative
{
    public enum OpeningCardPhase { NotStarted, FadeIn, Hold, FadeOut, Done }

    /// <summary>
    /// Engine-free timing for the opening card. Feed unscaled seconds.
    /// Each line fades in over FadeInDuration; the last line starts LastLineDelay later.
    /// Hold begins once the last line is fully visible. Skipping is allowed after SkipAfter seconds
    /// from the start, during fade-in or hold, and ends the card immediately.
    /// </summary>
    public sealed class OpeningCardTimeline
    {
        public float FadeInDuration { get; private set; }
        public float HoldDuration { get; private set; }
        public float FadeOutDuration { get; private set; }
        public float SkipAfter { get; private set; }
        public float LastLineDelay { get; private set; }
        public float Elapsed { get; private set; }
        public OpeningCardPhase Phase { get; private set; }
        public bool WasSkipped { get; private set; }

        public OpeningCardTimeline(float fadeIn = 1.5f, float hold = 4f, float fadeOut = 1f, float skipAfter = 1f, float lastLineDelay = 0f)
        {
            Configure(fadeIn, hold, fadeOut, skipAfter, lastLineDelay);
            Phase = OpeningCardPhase.NotStarted;
        }

        public void Configure(float fadeIn, float hold, float fadeOut, float skipAfter, float lastLineDelay)
        {
            FadeInDuration = Math.Max(0f, fadeIn);
            HoldDuration = Math.Max(0f, hold);
            FadeOutDuration = Math.Max(0f, fadeOut);
            SkipAfter = Math.Max(0f, skipAfter);
            LastLineDelay = Math.Max(0f, lastLineDelay);
        }

        public float FadeOutStart { get { return LastLineDelay + FadeInDuration + HoldDuration; } }
        public float TotalDuration { get { return FadeOutStart + FadeOutDuration; } }
        public bool IsRunning { get { return Phase == OpeningCardPhase.FadeIn || Phase == OpeningCardPhase.Hold || Phase == OpeningCardPhase.FadeOut; } }

        public bool CanSkip
        {
            get { return (Phase == OpeningCardPhase.FadeIn || Phase == OpeningCardPhase.Hold) && Elapsed + 1e-5f >= SkipAfter; }
        }

        public void Start()
        {
            Elapsed = 0f;
            WasSkipped = false;
            Phase = OpeningCardPhase.FadeIn;
            UpdatePhase();
        }

        public void Tick(float unscaledDelta)
        {
            if (!IsRunning || unscaledDelta <= 0f) return;
            Elapsed = Math.Min(TotalDuration, Elapsed + unscaledDelta);
            UpdatePhase();
        }

        /// <summary>Returns true if the skip was accepted.</summary>
        public bool TrySkip()
        {
            if (!CanSkip) return false;
            WasSkipped = true;
            Phase = OpeningCardPhase.Done;
            return true;
        }

        public void Abort()
        {
            Phase = OpeningCardPhase.NotStarted;
        }

        public float AlphaFor(int line)
        {
            return AlphaForDelay(line == 0 ? 0f : LastLineDelay);
        }

        public float AlphaForDelay(float delay)
        {
            if (Phase == OpeningCardPhase.NotStarted || Phase == OpeningCardPhase.Done) return 0f;
            float t = Elapsed - delay;
            if (t < 0f) return 0f;
            float a = FadeInDuration <= 0f ? 1f : Clamp01(t / FadeInDuration);
            if (Phase == OpeningCardPhase.FadeOut)
            {
                float o = FadeOutDuration <= 0f ? 1f : Clamp01((Elapsed - FadeOutStart) / FadeOutDuration);
                a *= 1f - o;
            }
            return a;
        }

        void UpdatePhase()
        {
            const float e = 1e-5f;
            if (Elapsed + e >= TotalDuration) Phase = OpeningCardPhase.Done;
            else if (Elapsed + e >= FadeOutStart) Phase = OpeningCardPhase.FadeOut;
            else if (Elapsed + e >= LastLineDelay + FadeInDuration) Phase = OpeningCardPhase.Hold;
            else Phase = OpeningCardPhase.FadeIn;
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        /// <summary>Split text into sentences after ., ! or ?, keeping punctuation.</summary>
        public static string[] SplitSentences(string text)
        {
            if (string.IsNullOrEmpty(text)) return new string[0];
            var lines = new System.Collections.Generic.List<string>();
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != '.' && c != '!' && c != '?') continue;
                // Keep ellipses and repeated punctuation together.
                if (i + 1 < text.Length && (text[i + 1] == '.' || text[i + 1] == '!' || text[i + 1] == '?')) continue;
                if (i + 1 < text.Length && !char.IsWhiteSpace(text[i + 1])) continue;
                string part = text.Substring(start, i - start + 1).Trim();
                if (part.Length > 0) lines.Add(part);
                start = i + 1;
            }
            if (start < text.Length)
            {
                string rest = text.Substring(start).Trim();
                if (rest.Length > 0) lines.Add(rest);
            }
            return lines.ToArray();
        }
    }
}
