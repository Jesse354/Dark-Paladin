using NUnit.Framework;
using ClankerStudios.DarkPaladin.Narrative;

namespace ClankerStudios.DarkPaladin.Narrative.Tests
{
    [TestFixture]
    public class OpeningCardImageLayoutTests
    {
        static readonly float[] W = { 1827f, 3018f };
        static readonly float[] H = { 179f, 176f };

        [Test]
        public void Width1920_WidestLineIs1497Point6_AndBothLinesShareScale()
        {
            var r = new OpeningCardLineRect[2];
            float scale = OpeningCardImageLayout.Compute(W, H, 2, 1920f, 1080f, OpeningCardImageLayout.DefaultWidthFraction, 20f, r);
            Assert.AreEqual(1497.6f, r[1].Width, 0.01f);
            Assert.AreEqual(1497.6f / 3018f, scale, 1e-6f);
            Assert.AreEqual(1827f * scale, r[0].Width, 0.01f);
            Assert.AreEqual(scale, r[0].Height / 179f, 1e-6f);
            Assert.AreEqual(scale, r[1].Height / 176f, 1e-6f);
        }

        [Test]
        public void Width3840_UsesSameFraction()
        {
            var r = new OpeningCardLineRect[2];
            float scale = OpeningCardImageLayout.Compute(W, H, 2, 3840f, 2160f, OpeningCardImageLayout.DefaultWidthFraction, 40f, r);
            Assert.AreEqual(2995.2f, r[1].Width, 0.02f);
            Assert.AreEqual(1827f * scale, r[0].Width, 0.02f);
        }

        [Test]
        public void HighResolutionSources_ProduceSameScreenWidth()
        {
            float[] w2 = { 3606f, 5989f };
            float[] h2 = { 310f, 303f };
            var r = new OpeningCardLineRect[2];
            OpeningCardImageLayout.Compute(w2, h2, 2, 3840f, 2160f, 0.78f, 40f, r);
            Assert.AreEqual(2995.2f, r[1].Width, 0.02f);
            Assert.AreEqual(3606f / 310f, r[0].Width / r[0].Height, 1e-3f);
        }

        [Test]
        public void Lines_AreCenteredAndStackedWithGap()
        {
            var r = new OpeningCardLineRect[2];
            OpeningCardImageLayout.Compute(W, H, 2, 1920f, 1080f, 0.78f, 24f, r);
            Assert.AreEqual(960f, r[0].X + r[0].Width * 0.5f, 0.01f);
            Assert.AreEqual(960f, r[1].X + r[1].Width * 0.5f, 0.01f);
            Assert.AreEqual(r[0].Y + r[0].Height + 24f, r[1].Y, 0.01f);
            float bottom = r[1].Y + r[1].Height;
            Assert.AreEqual(540f, (r[0].Y + bottom) * 0.5f, 0.01f);
        }

        [Test]
        public void Fraction_IsClampedBetween075And080()
        {
            Assert.AreEqual(0.78f, OpeningCardImageLayout.DefaultWidthFraction, 1e-6f);
            Assert.AreEqual(0.75f, OpeningCardImageLayout.ClampWidthFraction(0.2f), 1e-6f);
            Assert.AreEqual(0.80f, OpeningCardImageLayout.ClampWidthFraction(1.5f), 1e-6f);
            Assert.AreEqual(0.77f, OpeningCardImageLayout.ClampWidthFraction(0.77f), 1e-6f);
            Assert.AreEqual(0.78f, OpeningCardImageLayout.ClampWidthFraction(float.NaN), 1e-6f);
            Assert.AreEqual(1440f, OpeningCardImageLayout.ComputeScale(W, 2, 1920f, 0.1f) * 3018f, 0.02f);
            Assert.AreEqual(1536f, OpeningCardImageLayout.ComputeScale(W, 2, 1920f, 2f) * 3018f, 0.02f);
        }

        [Test]
        public void HighResolution_IsSelectedOnlyAbove1440p()
        {
            Assert.IsFalse(OpeningCardImageLayout.UseHighResolution(1080, true, true));
            Assert.IsFalse(OpeningCardImageLayout.UseHighResolution(1440, true, true));
            Assert.IsTrue(OpeningCardImageLayout.UseHighResolution(1441, true, true));
            Assert.IsTrue(OpeningCardImageLayout.UseHighResolution(2160, true, true));
            Assert.IsFalse(OpeningCardImageLayout.UseHighResolution(2160, true, false));
            Assert.IsTrue(OpeningCardImageLayout.UseHighResolution(1080, false, true));
        }

        [Test]
        public void EmptyInput_ReturnsZeroScale()
        {
            Assert.AreEqual(0f, OpeningCardImageLayout.ComputeScale(new float[0], 0, 1920f, 0.78f), 1e-6f);
            Assert.AreEqual(0f, OpeningCardImageLayout.ComputeScale(W, 2, 0f, 0.78f), 1e-6f);
        }

        [Test]
        public void Component_CachesLayoutUntilResolutionChanges()
        {
            var go = new UnityEngine.GameObject("OpeningCardLayoutTest");
            var card = go.AddComponent<OpeningCard>();
            var t = typeof(OpeningCard);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            t.GetField("lineImages", flags).SetValue(card, new UnityEngine.Texture[] {
                new UnityEngine.Texture2D { width = 1827, height = 179 },
                new UnityEngine.Texture2D { width = 3018, height = 176 } });
            t.GetField("lineImages2x", flags).SetValue(card, new UnityEngine.Texture[] {
                new UnityEngine.Texture2D { width = 3606, height = 310 },
                new UnityEngine.Texture2D { width = 5989, height = 303 } });
            var m = t.GetMethod("EnsureImageLayout", flags);
            var valid = t.GetField("imageLayoutValid", flags);
            var active = t.GetField("activeTextures", flags);

            m.Invoke(card, new object[] { 1920, 1080 });
            Assert.AreEqual(1497.6f / 3018f, card.CurrentImageScale, 1e-6f);
            Assert.IsTrue((bool)valid.GetValue(card));
            Assert.AreEqual(3018, ((UnityEngine.Texture[])active.GetValue(card))[1].width);

            // Same resolution: cached value is kept.
            t.GetField("cachedUniformScale", flags).SetValue(card, 0.123f);
            m.Invoke(card, new object[] { 1920, 1080 });
            Assert.AreEqual(0.123f, card.CurrentImageScale, 1e-6f);

            m.Invoke(card, new object[] { 3840, 2160 });
            Assert.AreEqual(2995.2f / 5989f, card.CurrentImageScale, 1e-6f);
            Assert.AreEqual(5989, ((UnityEngine.Texture[])active.GetValue(card))[1].width);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
