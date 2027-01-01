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
        [Tooltip("Override for the nock bone. Empty = find the child named Bow_Nock. Its initial position is the string rest position.")]
        [SerializeField] Transform bowNock;

        [Header("Fallback: placeholder line")]
        [Tooltip("Used only when no nock bone exists. Empty = LineRenderer on this object.")]
        public LineRenderer fallbackLine;
        [Tooltip("Empty = find Bow_Tip_Top.")]
        public Transform topTip;
        [Tooltip("Empty = find Bow_Tip_Bottom.")]
        public Transform bottomTip;
        [Tooltip("Optional rest position override. Empty = Bow_Nock initial position, or the midpoint of the limb tips.")]
        public Transform stringRest;

        [Header("Draw")]
        [Tooltip("Right-hand string grip point. Empty = find Hand_Prop_R on the character.")]
        public Transform stringGrip;
        [Tooltip("Maximum distance in metres from the string rest position to the drawn nock.")]
        [Min(0f)] public float maxDrawLength = 0.55f;

        [Header("Release")]
        [Min(0.01f)] public float releaseDuration = 0.12f;

        [Header("Arrow visual")]
        [Tooltip("Separate visual arrow (not a pooled ArrowProjectile). Its pivot is the arrow's nock; local +Z points to the tip.")]
        public Transform arrowVisual;
        [Tooltip("Point on the bow the visual arrow passes through. Empty = bow root.")]
        public Transform arrowRest;

        enum StringState { Rest, Drawing, Releasing }

        Transform _root;
        Transform _nock;
        Transform _nockParent;
        Vector3 _nockRestLocal;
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
            if (_nock != null)
            {
                _nockParent = _nock.parent;
                _nockRestLocal = _nockParent != null ? _nock.localPosition : _nock.position;
            }

            if (bowController == null) bowController = GetComponentInParent<BowController>();
            if (stringGrip == null)
            {
                Transform search = bowController != null ? bowController.transform : transform;
                stringGrip = FindDeep(search, RightHandSocketName);
                if (stringGrip == null)
                {
                    while (search.parent != null) search = search.parent;
                    stringGrip = FindDeep(search, RightHandSocketName);
                }
            }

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
            if (stringGrip == null && controller != null)
                stringGrip = FindDeep(controller.transform, RightHandSocketName);
            if (isActiveAndEnabled) Subscribe();
            ResetToRest();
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
            if (_nock != null)
                return _nockParent != null ? _nockParent.TransformPoint(_nockRestLocal) : _nockRestLocal;
            if (topTip != null && bottomTip != null)
                return (topTip.position + bottomTip.position) * 0.5f;
            return _root.position;
        }

        Vector3 DrawnOffset()
        {
            if (stringGrip == null) return Vector3.zero;
            Vector3 offset = stringGrip.position - RestPosition();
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
            else if (fallbackLine != null && topTip != null && bottomTip != null)
            {
                fallbackLine.SetPosition(0, topTip.position);
                fallbackLine.SetPosition(1, nockPosition);
                fallbackLine.SetPosition(2, bottomTip.position);
            }
        }

        void UpdateArrow()
        {
            if (arrowVisual == null) return;
            Vector3 nockPosition = RestPosition() + _root.TransformVector(_offsetLocal);
            arrowVisual.position = nockPosition;
            Transform target = arrowRest != null ? arrowRest : _root;
            Vector3 dir = target.position - nockPosition;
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
