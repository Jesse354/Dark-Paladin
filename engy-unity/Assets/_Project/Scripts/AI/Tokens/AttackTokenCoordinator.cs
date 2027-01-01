using System;

namespace ClankerStudios.DarkPaladin.AI
{
    public enum TokenResult
    {
        Denied = 0,
        Granted = 1,
        /// <summary>Granted, but the enemy must wait StartDelay seconds before beginning its telegraph.</summary>
        GrantedDelayed = 2,
    }

    public struct TokenDecision
    {
        public TokenResult Result;
        public float StartDelay;
        /// <summary>Multiply the telegraph duration by this (off-screen softening).</summary>
        public float TelegraphMultiplier;
        public bool Granted { get { return Result != TokenResult.Denied; } }
    }

    /// <summary>
    /// Caps simultaneous attackers so fights stay readable. Engine-free; time is passed in.
    /// Rules:
    ///  - separate melee and ranged token limits;
    ///  - no two telegraphs may resolve (enter Active) within minResolveSeparation (~0.35 s) of each other;
    ///  - off-screen attackers are delayed and their telegraph lengthened (no damage changes);
    ///  - tokens auto-expire after a timeout so a dead/disabled enemy can't leak one.
    /// Fixed-size arrays: no allocations after construction.
    /// </summary>
    public sealed class AttackTokenCoordinator
    {
        struct Slot
        {
            public bool Used;
            public int Owner;
            public TokenPool Pool;
            public float ResolveTime;   // scheduled time the telegraph ends
            public float ResolvedAt;    // actual time it resolved, or <0
            public float GrantedAt;
            public float ExpiresAt;
        }

        readonly Slot[] slots;
        public int MaxMeleeTokens { get; set; }
        public int MaxRangedTokens { get; set; }
        public float MinResolveSeparation { get; set; }
        public float OffscreenDelay { get; set; }
        public float OffscreenTelegraphMultiplier { get; set; }
        /// <summary>Longest start delay the coordinator will schedule; beyond this the request is denied.</summary>
        public float MaxStartDelay { get; set; }
        public float TokenTimeout { get; set; }

        public AttackTokenCoordinator(int capacity = 32)
        {
            slots = new Slot[Math.Max(4, capacity)];
            MaxMeleeTokens = 1;
            MaxRangedTokens = 1;
            MinResolveSeparation = 0.35f;
            OffscreenDelay = 0.5f;
            OffscreenTelegraphMultiplier = 1.35f;
            MaxStartDelay = 2.5f;
            TokenTimeout = 12f;
        }

        public int CountInPool(TokenPool pool)
        {
            int n = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Used && slots[i].Pool == pool) n++;
            return n;
        }

        public int ActiveTokens { get { return CountInPool(TokenPool.Melee) + CountInPool(TokenPool.Ranged); } }

        public bool HoldsToken(int owner)
        {
            return Find(owner) >= 0;
        }

        public bool TryGetPool(int owner, out TokenPool pool)
        {
            int i = Find(owner);
            pool = i >= 0 ? slots[i].Pool : TokenPool.None;
            return i >= 0;
        }

        int Find(int owner)
        {
            for (int i = 0; i < slots.Length; i++) if (slots[i].Used && slots[i].Owner == owner) return i;
            return -1;
        }

        /// <summary>Drop tokens whose owners never released them.</summary>
        public void ExpireStale(float now)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].Used && now >= slots[i].ExpiresAt) slots[i].Used = false;
        }

        /// <summary>
        /// Ask for permission to start an attack.
        /// telegraphDuration: the attack's base telegraph. startDelay: extra wait before telegraph (token grants/holds).
        /// </summary>
        public TokenDecision Request(int owner, TokenPool pool, float telegraphDuration, bool onScreen, float now)
        {
            var d = new TokenDecision { Result = TokenResult.Denied, StartDelay = 0f, TelegraphMultiplier = 1f };
            ExpireStale(now);
            if (pool == TokenPool.None)
            {
                d.Result = TokenResult.Granted;
                return d;
            }
            if (pool == TokenPool.Auto) pool = TokenPool.Melee;

            int existing = Find(owner);
            if (existing >= 0)
            {
                d.Result = TokenResult.Granted;
                return d;
            }

            int limit = pool == TokenPool.Melee ? MaxMeleeTokens : MaxRangedTokens;
            if (CountInPool(pool) >= limit) return d;

            int free = -1;
            for (int i = 0; i < slots.Length; i++) if (!slots[i].Used) { free = i; break; }
            if (free < 0) return d;

            float tele = Math.Max(0f, telegraphDuration);
            float teleMult = 1f;
            float delay = 0f;
            if (!onScreen)
            {
                delay += Math.Max(0f, OffscreenDelay);
                teleMult = Math.Max(1f, OffscreenTelegraphMultiplier);
            }
            tele *= teleMult;

            // Push the resolve time forward until it is >= MinResolveSeparation from every other scheduled/actual resolve.
            float resolve = now + delay + tele;
            float sep = Math.Max(0f, MinResolveSeparation);
            for (int pass = 0; pass < slots.Length + 1; pass++)
            {
                bool moved = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!slots[i].Used) continue;
                    float other = slots[i].ResolvedAt >= 0f ? slots[i].ResolvedAt : slots[i].ResolveTime;
                    // Only future/recent resolves matter.
                    if (Math.Abs(resolve - other) < sep - 1e-5f)
                    {
                        resolve = other + sep;
                        moved = true;
                    }
                }
                if (!moved) break;
            }
            delay = resolve - tele - now;
            if (delay < 0f) delay = 0f;
            if (delay > MaxStartDelay) return d;

            slots[free].Used = true;
            slots[free].Owner = owner;
            slots[free].Pool = pool;
            slots[free].ResolveTime = now + delay + tele;
            slots[free].ResolvedAt = -1f;
            slots[free].GrantedAt = now;
            slots[free].ExpiresAt = now + Math.Max(1f, TokenTimeout) + delay;

            d.StartDelay = delay;
            d.TelegraphMultiplier = teleMult;
            d.Result = delay > 1e-4f ? TokenResult.GrantedDelayed : TokenResult.Granted;
            return d;
        }

        /// <summary>Call when the owner's telegraph ends and the strike resolves, so later requests separate from the real time.</summary>
        public void NotifyResolved(int owner, float now)
        {
            int i = Find(owner);
            if (i >= 0) slots[i].ResolvedAt = now;
        }

        /// <summary>Update the scheduled resolve time if the telegraph length changed after the grant.</summary>
        public void RescheduleResolve(int owner, float resolveTime)
        {
            int i = Find(owner);
            if (i >= 0 && slots[i].ResolvedAt < 0f) slots[i].ResolveTime = resolveTime;
        }

        public void Release(int owner)
        {
            int i = Find(owner);
            if (i >= 0) slots[i].Used = false;
        }

        public void ReleaseAll()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].Used = false;
        }
    }
}
