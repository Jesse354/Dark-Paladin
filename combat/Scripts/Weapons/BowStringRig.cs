using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Visual bowstring. Put this on the bow model root.
    /// Primary: moves the Bow_Nock bone (string skinned to it).
    /// Fallback: a three-point LineRenderer from Bow_Tip_Top to the nock to Bow_Tip_Bottom.
    /// Runs after animation. All references are cached at initialization; LateUpdate allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    public class BowStringRig : MonoBehaviour
    {
        public const string NockName = "Bow_Nock";
        public const string TopTipName = "Bow_Tip_Top";
        public const string BottomTipName = "Bow_Tip_Bottom";
        public const string RightHandSocketName = "Hand_Prop_R";

        [Header("Wiring")]
        [Tooltip("Empty = BowController in parents.")]
        public BowController bowController;
        [Tooltip("Bow model root searched for Bow_Nock and limb tips. Empty = this transform.")]
        public Transform bowRoot;

        [Header("Primary: skinned string")]
        [Tooltip("Override for the nock bone. Empty = find the child named Bow_Nock. Driven to defaultStringRestLocal at rest.")]
        [SerializeField] Transform bowNock;

        [Header("Fallback: placeholder line")]
        [Tooltip("Used only when no nock bone exists. Empty = LineRenderer on this object.")]
        public LineRenderer fallbackLine;
        [Tooltip("Empty = find Bow_Tip_Top.")]
        public Transform topTip;
        [Tooltip("Empty = find Bow_Tip_Bottom.")]
        public Transform bottomTip;
        [Tooltip("Optional rest position override. Empty = defaultStringRestLocal below.")]
        public Transform stringRest;
        [Tooltip("Bow-root local resting string position. +X is the archer's side of the bow; -X points toward the target.")]
        public Vector3 defaultStringRestLocal = new Vector3(CombatPresetValues.Bow.StringRestX, CombatPresetValues.Bow.StringRestY, CombatPresetValues.Bow.StringRestZ);
        [Tooltip("Fallback top limb tip when Bow_Tip_Top is missing.")]
        public Vector3 defaultTopTipLocal = new Vector3(CombatPresetValues.Bow.StringRestX, 0f, CombatPresetValues.Bow.TipHalfLength);
        [Tooltip("Fallback bottom limb tip when Bow_Tip_Bottom is missing.")]
        public Vector3 defaultBottomTipLocal = new Vector3(CombatPresetValues.Bow.StringRestX, 0f, -CombatPresetValues.Bow.TipHalfLength);

        [Header("Draw")]
        [Tooltip("Right-hand string grip override. Empty = midpoint of Index_03_R and Middle_03_R, or Hand_Prop_R if those fingers are missing.")]
        public Transform stringGrip;
        [Tooltip("Maximum distance in metres from the string rest position to the drawn nock.")]
        [Min(0f)] public float maxDrawLength = 0.55f;

        [Header("Release")]
        [Min(0.01f)] public float releaseDuration = 0.12f;

        [Header("Arrow visual")]
        [Tooltip("Separate visual arrow (not a pooled ArrowProjectile). Its pivot is the arrow's nock; local +Z points to the tip.")]
        public Transform arrowVisual;
        [Tooltip("Point on the bow the visual arrow passes through. Empty = defaultArrowRestLocal.")]
        public Transform arrowRest;
        [Tooltip("Bow-root local arrow rest: 3.5 cm to the archer's left of the riser.")]
        public Vector3 defaultArrowRestLocal = new Vector3(CombatPresetValues.Bow.ArrowRestX, CombatPresetValues.Bow.ArrowRestY, CombatPresetValues.Bow.ArrowRestZ);

        enum StringState { Rest, Drawing, Releasing }

        Transform _root;
        Transform _nock;
        Transform _indexFinger;
        Transform _middleFinger;
        BowController _subscribed;
        StringState _state;
        Vector3 _offsetLocal;      // current offset from rest, in bow-root space
        Vector3 _releaseLocal;     // offset at the moment of release, in bow-root space
        float _releaseTime;
        bool _initialized;
        int _arrowVisible = -1;

        public Transform Nock => _nock;
        public bool UsesNockBone => _nock != null;

        void Awake() { Initialize(); }

        void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _root = bowRoot != null ? bowRoot : transform;

            _nock = bowNock != null ? bowNock : FindDeep(_root, NockName);
            if (bowController == null) bowController = GetComponentInParent<BowController>();
            FindDrawHand(bowController != null ? bowController.transform : transform);
            ApplyBowDefinition();

            if (_nock == null)
            {
                if (fallbackLine == null) fallbackLine = GetComponent<LineRenderer>();
                if (topTip == null) topTip = FindDeep(_root, TopTipName);
                if (bottomTip == null) bottomTip = FindDeep(_root, BottomTipName);
                if (fallbackLine != null)
                {
                    fallbackLine.useWorldSpace = true;
                    fallbackLine.positionCount = 3;
                }
            }
            else if (fallbackLine != null)
            {
                fallbackLine.enabled = false;
            }

            SetArrowVisible(false);
        }

        void OnEnable()
        {
            Initialize();
            Subscribe();
            ResetToRest();
        }

        void OnDisable()
        {
            Unsubscribe();
            if (_initialized) ResetToRest();
        }

        /// <summary>Connects this rig to a BowController, for bows created after the character.</summary>
        public void Bind(BowController controller)
        {
            Initialize();
            Unsubscribe();
            bowController = controller;
            _indexFinger = null;
            _middleFinger = null;
            if (stringGrip == null && controller != null)
                FindDrawHand(controller.transform);
            ApplyBowDefinition();
            if (isActiveAndEnabled) Subscribe();
            ResetToRest();
        }

        void FindDrawHand(Transform search)
        {
            if (stringGrip != null) return;
            _indexFinger = FindDeep(search, CombatPresetValues.Bow.DrawIndexFinger);
            _middleFinger = FindDeep(search, CombatPresetValues.Bow.DrawMiddleFinger);
            if (_indexFinger != null && _middleFinger != null) return;

            Transform top = search;
            while (top.parent != null) top = top.parent;
            if (top != search)
            {
                _indexFinger = FindDeep(top, CombatPresetValues.Bow.DrawIndexFinger);
                _middleFinger = FindDeep(top, CombatPresetValues.Bow.DrawMiddleFinger);
                if (_indexFinger != null && _middleFinger != null) return;
            }
            _indexFinger = null;
            _middleFinger = null;
            stringGrip = FindDeep(search, RightHandSocketName);
            if (stringGrip == null && top != search)
                stringGrip = FindDeep(top, RightHandSocketName);
        }

        /// <summary>Copies string and arrow geometry from the bound BowController's definition, if present.</summary>
        void ApplyBowDefinition()
        {
            if (bowController == null || bowController.definition == null) return;
            BowDefinition d = bowController.definition;
            defaultStringRestLocal = d.stringRestLocal;
            defaultArrowRestLocal = d.arrowRestLocal;
            defaultTopTipLocal = d.topTipLocal;
            defaultBottomTipLocal = d.bottomTipLocal;
        }

        void Subscribe()
        {
            if (bowController == null || _subscribed != null) return;
            _subscribed = bowController;
            _subscribed.ArrowReleased += OnArrowReleased;
            _subscribed.ShotCancelled += OnShotCancelled;
        }

        void Unsubscribe()
        {
            if (!ReferenceEquals(_subscribed, null))
            {
                _subscribed.ArrowReleased -= OnArrowReleased;
                _subscribed.ShotCancelled -= OnShotCancelled;
            }
            _subscribed = null;
        }

        void OnArrowReleased(float drawFraction)
        {
            BeginRelease();
        }

        void OnShotCancelled()
        {
            BeginRelease();
        }

        void BeginRelease()
        {
            if (!_initialized) return;
            SetArrowVisible(false);
            if (_state == StringState.Releasing) return;

            // Covers a draw and release that happen before this rig's LateUpdate.
            if (_state != StringState.Drawing && bowController != null && bowController.DrawFraction > 0f)
                _offsetLocal = _root.InverseTransformVector(DrawnOffset());

            if (_offsetLocal.sqrMagnitude < 0.00000001f)
            {
                ResetToRest();
                return;
            }
            _releaseLocal = _offsetLocal;
            _releaseTime = 0f;
            _state = StringState.Releasing;
        }

        void LateUpdate()
        {
            BowPhase phase = bowController != null ? bowController.Phase : BowPhase.Idle;

            if (phase == BowPhase.Draw)
            {
                _state = StringState.Drawing;
                _offsetLocal = _root.InverseTransformVector(DrawnOffset());
                Apply();
                SetArrowVisible(true);
                UpdateArrow();
                return;
            }

            // Some interruptions set the bow phase directly without raising an event.
            if (_state == StringState.Drawing) BeginRelease();

            if (_state == StringState.Releasing)
            {
                _releaseTime += Time.deltaTime;
                float duration = Mathf.Max(0.01f, releaseDuration);
                float u = Mathf.Clamp01(_releaseTime / duration);
                if (u >= 1f)
                {
                    _state = StringState.Rest;
                    _offsetLocal = Vector3.zero;
                }
                else
                {
                    // Two cycles, crossing the rest position within about a frame, fading to zero.
                    float wave = (float)Math.Cos(u * 4f * Math.PI);
                    float decay = (float)Math.Exp(-4.5f * u) * (1f - u);
                    _offsetLocal = _releaseLocal * (wave * decay);
                }
            }
            else
            {
                _offsetLocal = Vector3.zero;
            }

            Apply();
            SetArrowVisible(false);
        }

        Vector3 RestPosition()
        {
            if (stringRest != null) return stringRest.position;
            return _root.TransformPoint(defaultStringRestLocal);
        }

        Vector3 DrawnOffset()
        {
            Vector3 grip;
            if (stringGrip != null) grip = stringGrip.position;
            else if (_indexFinger != null && _middleFinger != null)
                grip = (_indexFinger.position + _middleFinger.position) * 0.5f;
            else return Vector3.zero;

            Vector3 offset = grip - RestPosition();
            float max = Mathf.Max(0f, maxDrawLength);
            float sqr = offset.sqrMagnitude;
            if (sqr > max * max && sqr > 0f)
                offset = offset * (max / (float)Math.Sqrt(sqr));
            return offset;
        }

        void Apply()
        {
            Vector3 nockPosition = RestPosition() + _root.TransformVector(_offsetLocal);
            if (_nock != null)
            {
                _nock.position = nockPosition;
            }
            else if (fallbackLine != null)
            {
                fallbackLine.SetPosition(0, topTip != null ? topTip.position : _root.TransformPoint(defaultTopTipLocal));
                fallbackLine.SetPosition(1, nockPosition);
                fallbackLine.SetPosition(2, bottomTip != null ? bottomTip.position : _root.TransformPoint(defaultBottomTipLocal));
            }
        }

        void UpdateArrow()
        {
            if (arrowVisual == null) return;
            Vector3 nockPosition = RestPosition() + _root.TransformVector(_offsetLocal);
            arrowVisual.position = nockPosition;
            Vector3 target = arrowRest != null ? arrowRest.position : _root.TransformPoint(defaultArrowRestLocal);
            Vector3 dir = target - nockPosition;
            if (dir.sqrMagnitude > 0.000001f)
            {
                arrowVisual.rotation = Quaternion.LookRotation(dir);
            }
        }

        /// <summary>Immediately returns the string to rest and hides the visual arrow.</summary>
        public void ResetToRest()
        {
            if (!_initialized) Initialize();
            _state = StringState.Rest;
            _offsetLocal = Vector3.zero;
            _releaseLocal = Vector3.zero;
            _releaseTime = 0f;
            Apply();
            SetArrowVisible(false);
        }

        void SetArrowVisible(bool visible)
        {
            if (arrowVisual == null) return;
            int v = visible ? 1 : 0;
            if (_arrowVisible == v) return;
            _arrowVisible = v;
            arrowVisual.gameObject.SetActive(visible);
        }

        static Transform FindDeep(Transform root, string childName)
        {
            if (root == null) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == childName) return all[i];
            return null;
        }
    }
}
