using System;
using UnityEngine;
using UnityEngine.Events;
using ClankerStudios.DarkPaladin.Player;

namespace ClankerStudios.DarkPaladin.Narrative
{
    /// <summary>
    /// Opening card: full-screen black, centered white text. Fade in, hold (skippable), fade out,
    /// then raise Completed. Runs on unscaled time and pauses gameplay input until it finishes.
    /// Renders with Unity's built-in immediate GUI, so it needs no UI package or outside assets.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/Narrative/Opening Card")]
    public class OpeningCard : MonoBehaviour
    {
        public const string DefaultText = "The shadow of evil grows. Root out the dark priests and break them.";

        [Header("Text")]
        [SerializeField, TextArea(2, 4)] string text = DefaultText;

        // TODO: the final stylized font must be made by the team and approved by Jesse before shipping.
        // The empty slot falls back to Unity's built-in GUI font as a placeholder only.
        [Tooltip("Placeholder slot. The final stylized font must be made by the team and approved by Jesse.")]
        [SerializeField] Font font;
        [SerializeField, Min(8)] int fontSize = 54;

        [Header("Per-line lettering (takes priority over the font)")]
        [Tooltip("One texture per sentence, e.g. Epsilon's hand-lettered white display lettering.")]
        [SerializeField] Texture[] lineImages = new Texture[0];
        [Tooltip("Alternative to Line Images: one sprite per sentence.")]
        [SerializeField] Sprite[] lineSprites = new Sprite[0];
        [Tooltip("@2x textures, one per sentence. Used above 1440p height when both sets are assigned.")]
        [SerializeField] Texture[] lineImages2x = new Texture[0];
        [Tooltip("Alternative @2x sprites, one per sentence.")]
        [SerializeField] Sprite[] lineSprites2x = new Sprite[0];
        [Tooltip("Fraction of screen width filled by the widest line. All lines use the same uniform scale. Clamped to 0.75-0.80.")]
        [SerializeField, Range(0.75f, 0.80f)] float imageWidthFraction = OpeningCardImageLayout.DefaultWidthFraction;
        [Tooltip("Gap between image lines, as a fraction of screen height.")]
        [SerializeField, Range(0f, 0.1f)] float imageLineGap = 0.02f;

        [Header("Timing (unscaled seconds)")]
        [SerializeField] bool playOnStart = true;
        [SerializeField, Min(0f)] float fadeInDuration = 1.5f;
        [SerializeField, Min(0f)] float holdDuration = 4f;
        [SerializeField, Min(0f)] float fadeOutDuration = 1f;
        [Tooltip("Seconds from the start of the card before skipping is allowed.")]
        [SerializeField, Min(0f)] float skipAfter = 1f;
        [SerializeField] bool staggerLines = true;
        [SerializeField, Min(0f)] float lineStagger = 0.8f;

        [Header("Audio (Jesse records voice and composes music)")]
        [SerializeField] AudioClip voiceClip;
        [Tooltip("Optional music clip to start with the card.")]
        [SerializeField] AudioClip musicClip;
        [Tooltip("Optional music cue id sent to the audio system through MusicCueRequested.")]
        [SerializeField] string musicCueId = "";
        [SerializeField] AudioSource voiceSource;
        [SerializeField] AudioSource musicSource;
        [Tooltip("Stop the music started by this card if the card is skipped. The voice clip is always stopped.")]
        [SerializeField] bool stopMusicOnSkip = false;

        [Header("Input")]
        [Tooltip("Paladin controller. Its input actions are disabled while the card is shown. Empty = looked up once on play.")]
        [SerializeField] ThirdPersonController playerController;
        [Tooltip("Other gameplay input components to disable while the card is shown (for example camera and combat).")]
        [SerializeField] Behaviour[] pauseComponents = new Behaviour[0];
        [Tooltip("Freeze game simulation while the card is shown. The card itself uses unscaled time.")]
        [SerializeField] bool pauseSimulation = true;

        [Header("Completion")]
        [SerializeField] UnityEvent onCompleted = new UnityEvent();

        /// <summary>Raised once each time the card finishes or is skipped, after gameplay input is restored.</summary>
        public event Action Completed;
        /// <summary>Raised when the card starts, with the optional music cue id.</summary>
        public event Action<string> MusicCueRequested;
        /// <summary>Raised when the card is skipped, so other systems can stop any voice/music they started.</summary>
        public event Action Skipped;

        readonly OpeningCardTimeline timeline = new OpeningCardTimeline();
        string[] lines = new string[0];
        GUIStyle style;
        bool inputPaused;
        bool controllerWasEnabled;
        bool[] componentWasEnabled = new bool[0];
        float previousTimeScale = 1f;
        int completedFrame = -1;
        bool releasePending;

        public string Text { get { return text; } }
        public bool IsPlaying { get { return timeline.IsRunning; } }
        public OpeningCardTimeline Timeline { get { return timeline; } }
        public string[] Lines { get { return lines; } }

        public bool UsesImages
        {
            get { return HasImages(lineImages, lineSprites) || HasImages(lineImages2x, lineSprites2x); }
        }

        static bool HasImages(Texture[] images, Sprite[] sprites)
        {
            if (images != null) for (int i = 0; i < images.Length; i++) if (images[i] != null) return true;
            if (sprites != null) for (int i = 0; i < sprites.Length; i++) if (sprites[i] != null) return true;
            return false;
        }

        static int Count(Texture[] images, Sprite[] sprites)
        {
            return Math.Max(images != null ? images.Length : 0, sprites != null ? sprites.Length : 0);
        }

        bool usesImages;
        bool imageLayoutValid;
        int cachedScreenWidth, cachedScreenHeight;
        float cachedUniformScale;
        int imageLineCount;
        float[] sourceWidths = new float[0];
        float[] sourceHeights = new float[0];
        Texture[] activeTextures = new Texture[0];
        Rect[] activeCoords = new Rect[0];
        Rect[] activeRects = new Rect[0];
        OpeningCardLineRect[] layoutRects = new OpeningCardLineRect[0];

        public float CurrentImageScale { get { return cachedUniformScale; } }

        /// <summary>Force the image layout to be rebuilt before the next draw, e.g. after changing images at runtime.</summary>
        public void InvalidateImageLayout() { imageLayoutValid = false; }

        void OnValidate()
        {
            imageWidthFraction = OpeningCardImageLayout.ClampWidthFraction(imageWidthFraction);
            imageLayoutValid = false;
        }

        /// <summary>True while any opening card is holding gameplay input.</summary>
        public static bool GameplayInputBlocked { get; private set; }

        void Start()
        {
            if (playOnStart) Play();
        }

        public void Play()
        {
            if (timeline.IsRunning) return;
            if (releasePending) ReleaseInput();
            StopVoice();

            usesImages = UsesImages;
            lines = OpeningCardTimeline.SplitSentences(text);
            int count = lines.Length;
            if (usesImages)
            {
                imageLayoutValid = false;
                EnsureImageLayout(Screen.width, Screen.height);
                count = imageLineCount;
            }
            timeline.Configure(fadeInDuration, holdDuration, fadeOutDuration, skipAfter,
                staggerLines && count > 1 ? lineStagger : 0f);
            PauseInput();
            timeline.Start();

            if (voiceClip != null)
            {
                if (voiceSource == null) voiceSource = CreateSource();
                voiceSource.clip = voiceClip;
                voiceSource.Play();
            }
            if (musicClip != null)
            {
                if (musicSource == null) musicSource = CreateSource();
                musicSource.clip = musicClip;
                musicSource.Play();
            }
            var m = MusicCueRequested;
            if (m != null) m(musicCueId);
        }

        AudioSource CreateSource()
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.ignoreListenerPause = true;
            return a;
        }

        void Update()
        {
            if (releasePending)
            {
                // Restore one frame later so the key that skipped the card doesn't also trigger a gameplay action.
                if (Time.frameCount > completedFrame) FinishRelease();
                return;
            }
            if (!timeline.IsRunning) return;

            KeepInputPaused();
            if (timeline.CanSkip && SkipPressed())
            {
                Skip();
                return;
            }
            timeline.Tick(Time.unscaledDeltaTime);
            if (timeline.Phase == OpeningCardPhase.Done) Complete();
        }

        /// <summary>Skip if allowed. Stops the voice clip and completes the card.</summary>
        public bool Skip()
        {
            if (!timeline.TrySkip()) return false;
            StopVoice();
            if (stopMusicOnSkip && musicSource != null && musicClip != null) musicSource.Stop();
            var s = Skipped;
            if (s != null) s();
            Complete();
            return true;
        }

        void Complete()
        {
            releasePending = true;
            completedFrame = Time.frameCount;
        }

        void FinishRelease()
        {
            ReleaseInput();
            var c = Completed;
            if (c != null) c();
            if (onCompleted != null) onCompleted.Invoke();
        }

        void StopVoice()
        {
            if (voiceSource != null) voiceSource.Stop();
        }

        void PauseInput()
        {
            if (inputPaused) return;
            inputPaused = true;
            GameplayInputBlocked = true;
            if (playerController == null) playerController = FindFirstObjectByType<ThirdPersonController>();
            if (playerController != null)
            {
                controllerWasEnabled = playerController.enabled;
                playerController.enabled = false;
            }
            else controllerWasEnabled = false;

            int n = pauseComponents != null ? pauseComponents.Length : 0;
            if (componentWasEnabled.Length != n) componentWasEnabled = new bool[n];
            for (int i = 0; i < n; i++)
            {
                Behaviour b = pauseComponents[i];
                componentWasEnabled[i] = b != null && b.enabled;
                if (b != null) b.enabled = false;
            }
            if (pauseSimulation)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
        }

        void KeepInputPaused()
        {
            // Another system may re-enable the controller; keep it paused while the card is up.
            if (playerController != null && playerController.enabled)
            {
                controllerWasEnabled = true;
                playerController.enabled = false;
            }
        }

        void ReleaseInput()
        {
            releasePending = false;
            if (!inputPaused) return;
            inputPaused = false;
            GameplayInputBlocked = false;
            if (pauseSimulation) Time.timeScale = previousTimeScale;
            if (playerController != null) playerController.enabled = controllerWasEnabled;
            int n = pauseComponents != null ? pauseComponents.Length : 0;
            for (int i = 0; i < n && i < componentWasEnabled.Length; i++)
                if (pauseComponents[i] != null && componentWasEnabled[i]) pauseComponents[i].enabled = true;
        }

        void OnDisable()
        {
            if (inputPaused)
            {
                StopVoice();
                ReleaseInput();
                timeline.Abort();
            }
        }

        static bool SkipPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)) return true;
            var pads = UnityEngine.InputSystem.Gamepad.all;
            for (int i = 0; i < pads.Count; i++)
            {
                var g = pads[i];
                if (g == null) continue;
                if (g.buttonSouth.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame ||
                    g.buttonEast.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame ||
                    g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame ||
                    g.startButton.wasPressedThisFrame || g.selectButton.wasPressedThisFrame ||
                    g.leftStickButton.wasPressedThisFrame || g.rightStickButton.wasPressedThisFrame ||
                    g.dpad.up.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame ||
                    g.dpad.left.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame)
                    return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.anyKeyDown) return true;
#endif
            return false;
        }

        void OnGUI()
        {
            if (!timeline.IsRunning && !releasePending) return;
            int oldDepth = GUI.depth;
            Color oldColor = GUI.color;
            GUI.depth = -1000;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.blackTexture);

            if (timeline.IsRunning) DrawLines();

            GUI.color = oldColor;
            GUI.depth = oldDepth;
        }

        void EnsureImageLayout(int screenWidth, int screenHeight)
        {
            if (imageLayoutValid && screenWidth == cachedScreenWidth && screenHeight == cachedScreenHeight) return;

            bool hasStandard = HasImages(lineImages, lineSprites);
            bool hasHigh = HasImages(lineImages2x, lineSprites2x);
            bool high = OpeningCardImageLayout.UseHighResolution(screenHeight, hasStandard, hasHigh);
            Texture[] images = high ? lineImages2x : lineImages;
            Sprite[] sprites = high ? lineSprites2x : lineSprites;
            int count = Count(images, sprites);

            if (sourceWidths.Length != count)
            {
                sourceWidths = new float[count];
                sourceHeights = new float[count];
                activeTextures = new Texture[count];
                activeCoords = new Rect[count];
                activeRects = new Rect[count];
                layoutRects = new OpeningCardLineRect[count];
            }
            imageLineCount = count;

            for (int i = 0; i < count; i++)
            {
                activeTextures[i] = null;
                sourceWidths[i] = 0f;
                sourceHeights[i] = 0f;
                Texture image = images != null && i < images.Length ? images[i] : null;
                if (image != null)
                {
                    activeTextures[i] = image;
                    activeCoords[i] = new Rect(0f, 0f, 1f, 1f);
                    sourceWidths[i] = image.width;
                    sourceHeights[i] = image.height;
                    continue;
                }
                Sprite sprite = sprites != null && i < sprites.Length ? sprites[i] : null;
                if (sprite != null && sprite.texture != null)
                {
                    Rect sr = sprite.textureRect;
                    Texture tex = sprite.texture;
                    activeTextures[i] = tex;
                    activeCoords[i] = new Rect(sr.x / tex.width, sr.y / tex.height, sr.width / tex.width, sr.height / tex.height);
                    sourceWidths[i] = sr.width;
                    sourceHeights[i] = sr.height;
                }
            }

            cachedUniformScale = OpeningCardImageLayout.Compute(sourceWidths, sourceHeights, count,
                screenWidth, screenHeight, imageWidthFraction, Mathf.Max(0f, imageLineGap) * screenHeight, layoutRects);
            for (int i = 0; i < count; i++)
            {
                OpeningCardLineRect r = layoutRects[i];
                activeRects[i] = new Rect(r.X, r.Y, r.Width, r.Height);
            }
            cachedScreenWidth = screenWidth;
            cachedScreenHeight = screenHeight;
            imageLayoutValid = true;
        }

        void DrawLines()
        {
            if (usesImages)
            {
                EnsureImageLayout(Screen.width, Screen.height);
                for (int i = 0; i < imageLineCount; i++)
                {
                    float alpha = timeline.AlphaFor(i);
                    if (alpha <= 0f || activeTextures[i] == null) continue;
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTextureWithTexCoords(activeRects[i], activeTextures[i], activeCoords[i], true);
                }
                return;
            }

            int count = lines.Length;
            if (count == 0) return;

            float w = Screen.width, h = Screen.height;
            float lineHeight = h * 0.12f;
            float top = h * 0.5f - lineHeight * count * 0.5f;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.MiddleCenter;
                style.wordWrap = true;
                style.normal.textColor = Color.white;
            }
            style.font = font;
            style.fontSize = Mathf.Max(8, Mathf.RoundToInt(fontSize * h / 1080f));

            for (int i = 0; i < count; i++)
            {
                float alpha = timeline.AlphaFor(i);
                if (alpha <= 0f) continue;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(new Rect(w * 0.1f, top + i * lineHeight, w * 0.8f, lineHeight), lines[i], style);
            }
        }
    }
}
