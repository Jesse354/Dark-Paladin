using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Visual bowstring with constant string length (Jesse, Jan 1, 2027: "the overall length of the
    /// string should not change. Instead, the wood of the bow should bend like a real bow.").
    /// Put this on the bow model root.
    /// Rigged bow: bends Bow_Limb_*_01/02 so the tips swing toward the archer as the nock is drawn,
    /// and moves Bow_Nock (string skinned to it).
    /// Fallback (no limb bones): bends virtual tips with the same solve, moves Bow_Tip_Top/Bottom if
    /// assigned or found, and draws a three-point LineRenderer when there is no Bow_Nock.
    /// Runs after animation. References and rest poses are cached at initialization; LateUpdate allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    public class BowStringRig : MonoBehaviour
    {
        public const string NockName = "Bow_Nock";
        public const string TopTipName = "Bow_Tip_Top";
        public const string BottomTipName = "Bow_Tip_Bottom";
        public const string GripName = "Bow_Grip";
        public const string TopLimb01Name = "Bow_Limb_Top_01";
        public const string TopLimb02Name = "Bow_Limb_Top_02";
        public const string BottomLimb01Name = "Bow_Limb_Bottom_01";
        public const string BottomLimb02Name = "Bow_Limb_Bottom_02";
        public const string RightHandSocketName = "Hand_Prop_R";

        [Header("Wiring")]
        [Tooltip("Empty = BowController in parents.")]
        public BowController bowController;
        [Tooltip("Bow model root searched for Bow_Nock and limb tips. Empty = this transform.")]
        public Transform bowRoot;

        [Header("Primary: skinned string")]
        [Tooltip("Override for the nock bone. Empty = find the child named Bow_Nock. Driven to defaultStringRestLocal at rest.")]
        [SerializeField] Transform bowNock;

        [Header("Limb bones (rigged bow)")]
        [Tooltip("Empty = find Bow_Grip under the bow root.")]
        public Transform bowGrip;
        [Tooltip("Empty = find Bow_Limb_Top_01.")]
        public Transform topLimb01;
        [Tooltip("Empty = find Bow_Limb_Top_02.")]
        public Transform topLimb02;
        [Tooltip("Empty = find Bow_Limb_Bottom_01.")]
        public Transform bottomLimb01;
        [Tooltip("Empty = find Bow_Limb_Bottom_02.")]
        public Transform bottomLimb02;
        [Tooltip("Share of the outer-segment bend applied at Limb_01. Epsilon's proxy bow uses 0.55, so Limb_02 adds 0.45 locally.")]
        [Range(0f, 1f)] public float innerLimbWeight = BowLimbSolver.DefaultInnerWeight;
        [Tooltip("Largest outer-segment bend in degrees. Epsilon's solve searches up to 1.2 rad (68.8 deg).")]
        [Min(1f)] public float maxFlexDegrees = 68.8f;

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
        [Tooltip("Maximum drawn nock distance in metres from the grip toward the archer (+X). 0.72 m from the grip is 0.55 m from the rest string.")]
        [Min(0f)] public float maxDrawFromGrip = 0.72f;

        [Header("Release")]
        [Tooltip("Kept for compatibility. The release now ends when the limb spring settles or after releaseSettleSeconds.")]
        [Min(0.01f)] public float releaseDuration = 0.12f;
        [Tooltip("Limb spring frequency in Hz.")]
        [Min(0.1f)] public float springFrequencyHz = 18f;
        [Tooltip("Limb spring damping ratio. Below 1 gives a little vibration.")]
        [Min(0f)] public float springDampingRatio = 0.35f;
        [Tooltip("Longest release spring time in seconds before the limbs are set to brace.")]
        [Min(0.05f)] public float releaseSettleSeconds = 0.45f;
        [Tooltip("Bend in degrees below which the release counts as settled once it is also slow.")]
        [Min(0f)] public float releaseSettleDegrees = 0.15f;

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
        Vector3 _offsetLocal;      // current nock offset from rest, in bow-root space
        Vector3 _releaseLocal;     // nock offset at the moment of release, in bow-root space
        float _releaseTime;
        bool _initialized;
        int _arrowVisible = -1;

        bool _hasLimbs;
        BowLimbGeometry _geometry;
        float _flex;               // current outer-segment bend, radians
        float _releaseFlex;
        float _gap;
        bool _clamped;
        float _stringLength;

        Quaternion _top01Rest, _top02Rest, _bottom01Rest, _bottom02Rest;
        Vector3 _topTipRestLocal, _bottomTipRestLocal;
        Vector3 _nockRestLocal;
        bool _tipHelpersAreBones;

        public Transform Nock => _nock;
        public bool UsesNockBone => _nock != null;
        /// <summary>True when all four limb bones were found and are driven.</summary>
        public bool UsesLimbBones => _hasLimbs;
        /// <summary>Current outer-segment limb bend in degrees.</summary>
        public float FlexDegrees => _flex * Mathf.Rad2Deg;
        /// <summary>Distance from the placed nock to the draw hand when the hand was out of reach; otherwise 0.</summary>
        public float HandGap => _gap;
        public bool NockClamped => _clamped;
        /// <summary>Current string length |top tip - nock| + |nock - bottom tip|, bow-local metres.</summary>
        public float CurrentStringLength => _stringLength;
        /// <summary>Rest string length captured at initialization.</summary>
        public float RestStringLength => _geometry.stringLength;
        /// <summary>Current nock position in bow-root local space.</summary>
        public Vector3 NockLocal => _nockRestLocal + _offsetLocal;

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

            if (fallbackLine == null) fallbackLine = GetComponent<LineRenderer>();
            if (topTip == null) topTip = FindDeep(_root, TopTipName);
            if (bottomTip == null) bottomTip = FindDeep(_root, BottomTipName);
            if (_nock == null)
            {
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

            if (bowGrip == null) bowGrip = FindDeep(_root, GripName);
            if (topLimb01 == null) topLimb01 = FindDeep(_root, TopLimb01Name);
            if (topLimb02 == null) topLimb02 = FindDeep(_root, TopLimb02Name);
            if (bottomLimb01 == null) bottomLimb01 = FindDeep(_root, BottomLimb01Name);
            if (bottomLimb02 == null) bottomLimb02 = FindDeep(_root, BottomLimb02Name);
            _hasLimbs = topLimb01 != null && topLimb02 != null && bottomLimb01 != null && bottomLimb02 != null
                && topTip != null && bottomTip != null;
            _tipHelpersAreBones = !_hasLimbs;

            CaptureRest();
            SetArrowVisible(false);
        }

        Vector3 ToLocal(Vector3 world) { return _root.InverseTransformPoint(world); }

        void CaptureRest()
        {
            Vector3 grip = bowGrip != null ? ToLocal(bowGrip.position) : Vector3.zero;
            // Same rest as before: the optional stringRest transform, otherwise the configured (+0.17, 0, 0).
            Vector3 rest = stringRest != null ? ToLocal(stringRest.position) : defaultStringRestLocal;
            _nockRestLocal = rest;

            float w = Mathf.Clamp01(innerLimbWeight);
            if (_hasLimbs)
            {
                _top01Rest = topLimb01.localRotation;
                _top02Rest = topLimb02.localRotation;
                _bottom01Rest = bottomLimb01.localRotation;
                _bottom02Rest = bottomLimb02.localRotation;
                _geometry = new BowLimbGeometry();
                _geometry.grip = P(grip);
                _geometry.nockRest = P(rest);
                _geometry.topBase = P(ToLocal(topLimb01.position));
                _geometry.topMid = P(ToLocal(topLimb02.position));
                _geometry.topTip = P(ToLocal(topTip.position));
                _geometry.bottomBase = P(ToLocal(bottomLimb01.position));
                _geometry.bottomMid = P(ToLocal(bottomLimb02.position));
                _geometry.bottomTip = P(ToLocal(bottomTip.position));
                _geometry.innerWeight = w;
                _geometry.RecalculateStringLength();
            }
            else
            {
                Vector3 tt = topTip != null ? ToLocal(topTip.position) : defaultTopTipLocal;
                Vector3 bt = bottomTip != null ? ToLocal(bottomTip.position) : defaultBottomTipLocal;
                _geometry = BowLimbGeometry.CreateVirtual(P(grip), P(rest), P(tt), P(bt), w);
            }
            _topTipRestLocal = V(_geometry.topTip);
            _bottomTipRestLocal = V(_geometry.bottomTip);
            if (_nock != null) _nock.position = _root.TransformPoint(rest);
        }

        static BowPoint P(Vector3 v) { return new BowPoint(v.x, v.y, v.z); }
        static Vector3 V(BowPoint p) { return new Vector3(p.x, p.y, p.z); }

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
            {
                BowSolveResult r = BowLimbSolver.SolveDraw(_geometry, P(_nockRestLocal + _root.InverseTransformVector(DrawnOffset())),
                    maxDrawLength, maxDrawFromGrip, MaxFlexRadians);
                Store(r);
            }

            if (_flex <= 1e-5f && _offsetLocal.sqrMagnitude < 1e-8f)
            {
                ResetToRest();
                return;
            }
            _releaseLocal = _offsetLocal;
            if (_releaseLocal.x <= 1e-4f) _releaseLocal = new Vector3(1f, 0f, 0f);
            _releaseFlex = _flex;
            _releaseTime = 0f;
            _state = StringState.Releasing;
        }

        float MaxFlexRadians => Mathf.Max(1f, maxFlexDegrees) * Mathf.Deg2Rad;

        void LateUpdate()
        {
            BowPhase phase = bowController != null ? bowController.Phase : BowPhase.Idle;

            if (phase == BowPhase.Draw)
            {
                _state = StringState.Drawing;
                BowPoint hand = P(_nockRestLocal + _root.InverseTransformVector(DrawnOffset()));
                BowSolveResult r = BowLimbSolver.SolveDraw(_geometry, hand, maxDrawLength, maxDrawFromGrip, MaxFlexRadians);
                Store(r);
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
                float x = BowLimbSolver.Spring(_releaseFlex, 0f, _releaseTime, springFrequencyHz, springDampingRatio);
                // The taut string stops the limbs at brace: rebounds only go toward the archer (Epsilon's wobble).
                float flex = Mathf.Abs(x);
                float settle = releaseSettleDegrees * Mathf.Deg2Rad;
                bool done = _releaseTime >= releaseSettleSeconds
                    || (_releaseTime > 0.5f / Mathf.Max(0.1f, springFrequencyHz) && _releaseFlex * Mathf.Exp(-springDampingRatio * 2f * Mathf.PI * springFrequencyHz * _releaseTime) < settle);
                if (done)
                {
                    _state = StringState.Rest;
                    flex = 0f;
                }
                BowSolveResult r = BowLimbSolver.SolveRelease(_geometry, flex, P(_releaseLocal), 1.5f);
                Store(r);
                _gap = 0f;
                _clamped = false;
            }
            else
            {
                Store(BowLimbSolver.SolveRelease(_geometry, 0f, new BowPoint(1f, 0f, 0f), 1.5f));
                _gap = 0f;
                _clamped = false;
            }

            Apply();
            SetArrowVisible(false);
        }

        void Store(BowSolveResult r)
        {
            _flex = r.flex;
            _offsetLocal = V(r.nock) - _nockRestLocal;
            _gap = r.gap;
            _clamped = r.clamped;
            _stringLength = r.stringLength;
            _solved = r;
        }

        BowSolveResult _solved;

        Vector3 RestPosition()
        {
            return _root.TransformPoint(_nockRestLocal);
        }

        /// <summary>World offset from the rest string to the draw hand, clamped to maxDrawLength (legacy behaviour).</summary>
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
            if (_state == StringState.Rest && _flex == 0f && _solved.stringLength == 0f)
            {
                BowSolveResult rest = BowLimbSolver.SolveRelease(_geometry, 0f, new BowPoint(1f, 0f, 0f), 1.5f);
                _solved = rest;
                _stringLength = rest.stringLength;
            }

            Vector3 nockLocal = _nockRestLocal + _offsetLocal;
            Vector3 nockPosition = _root.TransformPoint(nockLocal);
            if (_nock != null) _nock.position = nockPosition;

            Vector3 topTipPos, bottomTipPos;
            if (_hasLimbs)
            {
                ApplyLimbBones(_flex);
                topTipPos = topTip.position;
                bottomTipPos = bottomTip.position;
            }
            else
            {
                topTipPos = _root.TransformPoint(V(_solved.topTip));
                bottomTipPos = _root.TransformPoint(V(_solved.bottomTip));
                if (_tipHelpersAreBones)
                {
                    if (topTip != null) topTip.position = topTipPos;
                    if (bottomTip != null) bottomTip.position = bottomTipPos;
                }
            }

            if (_nock == null && fallbackLine != null)
            {
                fallbackLine.SetPosition(0, topTipPos);
                fallbackLine.SetPosition(1, nockPosition);
                fallbackLine.SetPosition(2, bottomTipPos);
            }
        }

        /// <summary>
        /// Rotates the limb bones about the bow root's local Y axis (perpendicular to the bow plane),
        /// independent of each bone's own local axes. Limb_01 turns by innerWeight * flex; Limb_02 ends
        /// at flex in total, matching Epsilon's bow_rig.py.
        /// </summary>
        void ApplyLimbBones(float flex)
        {
            float deg = flex * Mathf.Rad2Deg;
            float inner = Mathf.Clamp01(innerLimbWeight);
            RestoreLimbBones();
            // Read rest world rotations before any parent bone turns, because turning Limb_01 also turns Limb_02.
            Quaternion top01 = topLimb01.rotation, top02 = topLimb02.rotation;
            Quaternion bottom01 = bottomLimb01.rotation, bottom02 = bottomLimb02.rotation;
            Quaternion axisTop = Quaternion.AngleAxis(deg, _root.up);
            Quaternion axisTopInner = Quaternion.AngleAxis(deg * inner, _root.up);
            Quaternion axisBottom = Quaternion.AngleAxis(-deg, _root.up);
            Quaternion axisBottomInner = Quaternion.AngleAxis(-deg * inner, _root.up);

            topLimb01.rotation = axisTopInner * top01;
            topLimb02.rotation = axisTop * top02;
            bottomLimb01.rotation = axisBottomInner * bottom01;
            bottomLimb02.rotation = axisBottom * bottom02;
        }

        void RestoreLimbBones()
        {
            if (!_hasLimbs) return;
            topLimb01.localRotation = _top01Rest;
            topLimb02.localRotation = _top02Rest;
            bottomLimb01.localRotation = _bottom01Rest;
            bottomLimb02.localRotation = _bottom02Rest;
        }

        void UpdateArrow()
        {
            if (arrowVisual == null) return;
            Vector3 nockPosition = _root.TransformPoint(_nockRestLocal + _offsetLocal);
            arrowVisual.position = nockPosition;
            Vector3 target = arrowRest != null ? arrowRest.position : _root.TransformPoint(defaultArrowRestLocal);
            Vector3 dir = target - nockPosition;
            if (dir.sqrMagnitude > 0.000001f)
            {
                arrowVisual.rotation = Quaternion.LookRotation(dir);
            }
        }

        /// <summary>Immediately returns the string and limbs to rest and hides the visual arrow.</summary>
        public void ResetToRest()
        {
            if (!_initialized) Initialize();
            _state = StringState.Rest;
            _offsetLocal = Vector3.zero;
            _releaseLocal = Vector3.zero;
            _releaseTime = 0f;
            _flex = 0f;
            _releaseFlex = 0f;
            _gap = 0f;
            _clamped = false;
            _solved = default(BowSolveResult);
            RestoreLimbBones();
            if (_tipHelpersAreBones)
            {
                if (topTip != null) topTip.position = _root.TransformPoint(_topTipRestLocal);
                if (bottomTip != null) bottomTip.position = _root.TransformPoint(_bottomTipRestLocal);
            }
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
