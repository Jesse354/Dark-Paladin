// LOCAL COMPILE-CHECK STUBS ONLY. Never copy into Assets.
// Extends the single Unity stub set in enemy-ai/Stubs with GUI, audio and input members used by OpeningCard.
using System;

namespace UnityEngine
{
    public class Font : Object { }
    public class Texture : Object { public virtual int width { get; set; } public virtual int height { get; set; } }
    public class Texture2D : Texture { public static Texture2D blackTexture { get { return new Texture2D(); } } }
    public class Sprite : Object { public Texture2D texture; public Rect textureRect; }
    public class AudioClip : Object { }
    public class AudioSource : Behaviour
    {
        public AudioClip clip;
        public bool playOnAwake;
        public float spatialBlend;
        public bool ignoreListenerPause;
        public void Play() { }
        public void Stop() { }
    }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }
    public enum TextAnchor { MiddleCenter }
    public enum ScaleMode { ScaleToFit }
    public class GUIStyleState { public Color textColor; }
    public class GUIStyle
    {
        public TextAnchor alignment;
        public bool wordWrap;
        public Font font;
        public int fontSize;
        public GUIStyleState normal = new GUIStyleState();
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
    }
    public class GUISkin : Object { public GUIStyle label = new GUIStyle(); }
    public static class GUI
    {
        public static int depth;
        public static Color color;
        public static GUISkin skin = new GUISkin();
        public static void DrawTexture(Rect r, Texture t) { }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool alphaBlend) { }
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect coords, bool alphaBlend) { }
        public static void Label(Rect r, string text, GUIStyle style) { }
    }
    public static class Screen { public static int width { get { return 1920; } } public static int height { get { return 1080; } } }
    public static partial class Input { public static bool anyKeyDown { get { return false; } } }
    public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a, int b) { } }
}

namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool wasPressedThisFrame { get { return false; } } }
}

namespace UnityEngine.InputSystem
{
    public class Keyboard
    {
        public static Keyboard current { get { return null; } }
        public Controls.ButtonControl anyKey { get { return null; } }
    }
    public class Mouse
    {
        public static Mouse current { get { return null; } }
        public Controls.ButtonControl leftButton { get { return null; } }
        public Controls.ButtonControl rightButton { get { return null; } }
        public Controls.ButtonControl middleButton { get { return null; } }
    }
    public class DpadStub
    {
        public Controls.ButtonControl up { get { return null; } }
        public Controls.ButtonControl down { get { return null; } }
        public Controls.ButtonControl left { get { return null; } }
        public Controls.ButtonControl right { get { return null; } }
    }
}
