using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ClankerStudios.DarkPaladin.Narrative;

namespace ClankerStudios.DarkPaladin.Narrative.Tests
{
    [TestFixture]
    public class OpeningCardTests
    {
        [Test]
        public void DefaultText_MatchesJessesFinalTextExactly()
        {
            const string expected = "The shadow of evil grows. Root out the dark priests and break them.";
            Assert.AreEqual(expected, OpeningCard.DefaultText);
            var go = new GameObject("OpeningCardTest");
            var card = go.AddComponent<OpeningCard>();
            Assert.AreEqual(expected, card.Text);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void DefaultText_SplitsIntoTwoSentences()
        {
            string[] l = OpeningCardTimeline.SplitSentences(OpeningCard.DefaultText);
            Assert.AreEqual(2, l.Length);
            Assert.AreEqual("The shadow of evil grows.", l[0]);
            Assert.AreEqual("Root out the dark priests and break them.", l[1]);
        }

        [Test]
        public void Defaults_AreSerializedAsExpected()
        {
            var go = new GameObject("OpeningCardTest");
            var card = go.AddComponent<OpeningCard>();
            Assert.AreEqual(1.5f, (float)Get(card, "fadeInDuration"), 1e-5f);
            Assert.AreEqual(4f, (float)Get(card, "holdDuration"), 1e-5f);
            Assert.AreEqual(1f, (float)Get(card, "fadeOutDuration"), 1e-5f);
            Assert.AreEqual(1f, (float)Get(card, "skipAfter"), 1e-5f);
            Assert.AreEqual(0.8f, (float)Get(card, "lineStagger"), 1e-5f);
            Assert.IsFalse(card.UsesImages);
            Object.DestroyImmediate(go);
        }

        static object Get(OpeningCard c, string n)
        {
            return typeof(OpeningCard).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(c);
        }

        [Test]
        public void ImageMode_TakesPriorityWhenAssigned()
        {
            var go = new GameObject("OpeningCardTest");
            var card = go.AddComponent<OpeningCard>();
            var f = typeof(OpeningCard).GetField("lineImages", BindingFlags.Instance | BindingFlags.NonPublic);
            f.SetValue(card, new Texture[] { new Texture2D(), new Texture2D() });
            Assert.IsTrue(card.UsesImages);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Fades_AreLinearThroughFadeInHoldAndFadeOut()
        {
            var t = new OpeningCardTimeline(1.5f, 4f, 1f, 1f);
            Assert.AreEqual(0f, t.AlphaFor(0), 1e-5f);
            t.Start();
            Assert.AreEqual(0f, t.AlphaFor(0), 1e-5f);
            t.Tick(0.75f);
            Assert.AreEqual(0.5f, t.AlphaFor(0), 1e-5f);
            Assert.AreEqual(OpeningCardPhase.FadeIn, t.Phase);
            t.Tick(0.75f);
            Assert.AreEqual(1f, t.AlphaFor(0), 1e-5f);
            Assert.AreEqual(OpeningCardPhase.Hold, t.Phase);
            t.Tick(4f);
            Assert.AreEqual(OpeningCardPhase.FadeOut, t.Phase);
            Assert.AreEqual(1f, t.AlphaFor(0), 1e-5f);
            t.Tick(0.25f);
            Assert.AreEqual(0.75f, t.AlphaFor(0), 1e-5f);
            t.Tick(0.75f);
            Assert.AreEqual(OpeningCardPhase.Done, t.Phase);
            Assert.AreEqual(0f, t.AlphaFor(0), 1e-5f);
            Assert.IsFalse(t.WasSkipped);
        }

        [Test]
        public void Stagger_SecondLineStartsLaterAndBothFadeOutTogether()
        {
            var t = new OpeningCardTimeline(1.5f, 4f, 1f, 1f, 0.8f);
            t.Start();
            t.Tick(0.8f);
            Assert.AreEqual(0.8f / 1.5f, t.AlphaFor(0), 1e-4f);
            Assert.AreEqual(0f, t.AlphaFor(1), 1e-5f);
            t.Tick(0.75f);
            Assert.AreEqual(1f, t.AlphaFor(0), 1e-4f);
            Assert.AreEqual(0.5f, t.AlphaFor(1), 1e-4f);
            t.Tick(0.75f);
            Assert.AreEqual(OpeningCardPhase.Hold, t.Phase);
            t.Tick(4f);
            t.Tick(0.5f);
            Assert.AreEqual(0.5f, t.AlphaFor(0), 1e-4f);
            Assert.AreEqual(0.5f, t.AlphaFor(1), 1e-4f);
            Assert.AreEqual(7.3f, t.TotalDuration, 1e-4f);
        }

        [Test]
        public void Skip_IsAllowedOnlyAfterOneSecond()
        {
            var t = new OpeningCardTimeline(1.5f, 4f, 1f, 1f, 0.8f);
            t.Start();
            t.Tick(0.99f);
            Assert.IsFalse(t.TrySkip());
            Assert.IsTrue(t.IsRunning);
            t.Tick(0.01f);
            Assert.IsTrue(t.TrySkip());
            Assert.IsTrue(t.WasSkipped);
            Assert.AreEqual(OpeningCardPhase.Done, t.Phase);
            Assert.IsFalse(t.TrySkip());
        }

        [Test]
        public void NegativeOrZeroDelta_DoesNotAdvance()
        {
            var t = new OpeningCardTimeline();
            t.Start();
            t.Tick(-1f);
            t.Tick(0f);
            Assert.AreEqual(0f, t.Elapsed, 1e-5f);
            t.Tick(100f);
            Assert.AreEqual(OpeningCardPhase.Done, t.Phase);
        }
    }
}
