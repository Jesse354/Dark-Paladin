using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Root of the generated melee test arena.</summary>
    [DisallowMultipleComponent]
    public class MeleeTestArena : MonoBehaviour
    {
        public TrainingDummy[] dummies = new TrainingDummy[0];
        public Transform playerSpawn;
        public Camera fallbackCamera;
        public CombatController player;

        float _searchTimer;
        CombatController _subscribed;
        Hurtbox _playerHurtbox;

        public Hurtbox PlayerHurtbox => player != null ? _playerHurtbox : null;

        CombatController FindPlayer()
        {
            CombatController[] all = FindObjectsByType<CombatController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                CombatController c = all[i];
                if (c != null && c.gameObject.scene == gameObject.scene && c.GetComponent<TrainingDummy>() == null)
                    return c;
            }
            return null;
        }

        public void BindPlayer(CombatController c)
        {
            if (!ReferenceEquals(_subscribed, null)) _subscribed.AttackStarted -= OnPlayerAttack;
            player = c;
            _subscribed = c;
            _playerHurtbox = null;
            if (c == null) return;
            c.AttackStarted += OnPlayerAttack;
            Hurtbox[] hurtboxes = c.GetComponentsInChildren<Hurtbox>(true);
            for (int i = 0; i < hurtboxes.Length; i++)
            {
                if (hurtboxes[i] != null && hurtboxes[i].teamId == (int)CombatTeam.Player)
                {
                    _playerHurtbox = hurtboxes[i];
                    break;
                }
            }
        }

        void OnDisable()
        {
            if (!ReferenceEquals(_subscribed, null)) _subscribed.AttackStarted -= OnPlayerAttack;
            _subscribed = null;
        }

        void Update()
        {
            if (player != null)
            {
                if (!ReferenceEquals(_subscribed, player)) BindPlayer(player);
                return;
            }
            _searchTimer -= Time.deltaTime;
            if (_searchTimer > 0f) return;
            _searchTimer = 1f;
            CombatController found = FindPlayer();
            if (found != null) BindPlayer(found);
        }

        void OnPlayerAttack(AttackDefinition attack)
        {
            // Training dummies have no AI to report that combat has started.
            if (player == null) return;
            TrainingDummy best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < dummies.Length; i++)
            {
                TrainingDummy d = dummies[i];
                if (d == null || !d.IsValid) continue;
                float distance = (d.transform.position - player.transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = d;
                }
            }
            if (best != null) LockOnSystem.NotifyCombatStarted(best);
        }

        /// <summary>Restores the dummies and refills player health, preserving live dodge invulnerability.</summary>
        public void ResetArena()
        {
            for (int i = 0; i < dummies.Length; i++)
                if (dummies[i] != null) dummies[i].ResetDummy();

            if (player == null) return;
            ClankerStudios.DarkPaladin.Level.Health hp = player.GetComponent<ClankerStudios.DarkPaladin.Level.Health>();
            if (hp == null) return;
            if (hp.IsDead) hp.Revive();
            else hp.Heal(hp.MaxHealth - hp.Current);
            if (player.poise != null) player.poise.ResetPoise();
        }
    }
}
