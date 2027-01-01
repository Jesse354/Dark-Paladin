using System;
using UnityEngine;
using ClankerStudios.DarkPaladin.Player;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// The only combat file that depends directly on Engy's ThirdPersonController.
    /// - Sets ThirdPersonController.CanDodgeGate to CombatController.CanDodge.
    /// - On ThirdPersonController.Dodged, tells combat to cancel the current attack or bow draw.
    /// - Forwards dodge i-frame begin/end to every Hurtbox on the paladin.
    /// Does not touch Health: Engy's DodgeInvulnerabilityBridge drives Health invulnerability.
    /// </summary>
    [DisallowMultipleComponent]
    public class ControllerCombatBridge : MonoBehaviour
    {
        [Tooltip("Engy's controller. Empty = search this object and parents once in Awake.")]
        public ThirdPersonController controller;
        [Tooltip("Empty = search this object, parents, then children, once in Awake.")]
        public CombatController combat;
        [Tooltip("Paladin hurtboxes. Empty = all Hurtboxes under the combat object, collected once in Awake.")]
        public Hurtbox[] hurtboxes;

        Func<bool> _gate;
        Func<bool> _isDodging;
        ThirdPersonController _subscribedTo;
        CombatController _boundCombat;

        void Awake()
        {
            if (controller == null) controller = GetComponentInParent<ThirdPersonController>();
            if (combat == null) combat = GetComponentInParent<CombatController>();
            if (combat == null) combat = GetComponentInChildren<CombatController>();
            if ((hurtboxes == null || hurtboxes.Length == 0) && combat != null)
                hurtboxes = combat.GetComponentsInChildren<Hurtbox>(true);

            _gate = Gate;
            _isDodging = ControllerIsDodging;
        }

        void OnEnable()
        {
            if (controller == null) return;
            _subscribedTo = controller;
            _boundCombat = combat;

            controller.Dodged += OnDodged;
            controller.DodgeIFramesBegan += OnIFramesBegan;
            controller.DodgeIFramesEnded += OnIFramesEnded;

            if (combat != null)
            {
                controller.CanDodgeGate = _gate;
                combat.SetDodgeStateSource(_isDodging);
                combat.SetMotor(controller); // ThirdPersonController implements ICombatMotor
            }
        }

        void OnDisable()
        {
            ThirdPersonController c = _subscribedTo;
            _subscribedTo = null;
            if (!ReferenceEquals(c, null))
            {
                c.Dodged -= OnDodged;
                c.DodgeIFramesBegan -= OnIFramesBegan;
                c.DodgeIFramesEnded -= OnIFramesEnded;
                if (c != null && c.CanDodgeGate == _gate) c.CanDodgeGate = null;
            }
            if (_boundCombat != null) _boundCombat.SetDodgeStateSource(null);
            _boundCombat = null;

            // Leave hurtboxes in a known state so they can't stay stuck ignoring hits.
            if (hurtboxes != null)
                for (int i = 0; i < hurtboxes.Length; i++)
                    if (hurtboxes[i] != null) hurtboxes[i].NotifyDodgeIFramesEnded();
        }

        bool Gate() => combat == null || !combat.enabled || combat.CanDodge();
        bool ControllerIsDodging() => controller != null && controller.IsDodging;

        void OnDodged()
        {
            if (combat != null) combat.NotifyControllerDodged();
        }

        void OnIFramesBegan()
        {
            if (hurtboxes == null) return;
            for (int i = 0; i < hurtboxes.Length; i++)
                if (hurtboxes[i] != null) hurtboxes[i].NotifyDodgeIFramesBegan();
        }

        void OnIFramesEnded()
        {
            if (hurtboxes == null) return;
            for (int i = 0; i < hurtboxes.Length; i++)
                if (hurtboxes[i] != null) hurtboxes[i].NotifyDodgeIFramesEnded();
        }
    }
}
