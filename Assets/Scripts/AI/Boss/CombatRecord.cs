using System.Collections.Generic;
using BossAI.Core;

namespace BossAI.Boss
{
    public struct RoundStats
    {
        public int attackAttempts;
        public int attackHits;
        public int dodges;
        public int skillUses;
        public int parrySuccesses;
        public int vulnerableHits;
        public float duration;
        public float combatTime;
        public float bossHpLostRatio;
        public bool victory;
        public bool usedUltimate;
        public bool stalled;
        public bool engaged;
        public int maxPhase;
    }

    public class CombatRecord
    {
        public const float MAX_OUT_OF_COMBAT_STREAK = 10f;
        public const float MAX_ROUND_SECONDS = 180f;
        public const int MAX_PHASE = 3;

        private readonly List<RoundStats> rounds = new List<RoundStats>();

        private bool attached;
        private bool fightActive;
        private float fightStartTime;
        private float combatTime;
        private float outOfCombatStreak;
        private float bossHpLostRatio;
        private bool stalled;
        private bool engaged;
        private int maxPhase;
        private int attackAttempts;
        private int attackHits;
        private int dodges;
        private int skillUses;
        private int parrySuccesses;
        private int vulnerableHits;
        private bool usedUltimate;

        public IReadOnlyList<RoundStats> Rounds => rounds;
        public int RoundCount => rounds.Count;
        public bool HasRound { get; private set; }
        public RoundStats LastRound { get; private set; }

        public void Attach()
        {
            if (attached)
                return;

            attached = true;

            EventBus.Subscribe<BossFightStartedEvent>(OnFightStarted);
            EventBus.Subscribe<BossFightEndedEvent>(OnFightEnded);
            EventBus.Subscribe<AttackAttemptEvent>(OnAttackAttempt);
            EventBus.Subscribe<AttackHitEvent>(OnAttackHit);
            EventBus.Subscribe<PlayerDodgeEvent>(OnDodge);
            EventBus.Subscribe<PlayerSkillEvent>(OnSkill);
            EventBus.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            EventBus.Subscribe<CombatTickEvent>(OnCombatTick);
            EventBus.Subscribe<BossPhaseEvent>(OnBossPhase);
            EventBus.Subscribe<BossHpEvent>(OnBossHp);
            EventBus.Subscribe<ParrySuccessEvent>(OnParrySuccess);
            EventBus.Subscribe<VulnerableHitEvent>(OnVulnerableHit);
        }

        public void Detach()
        {
            if (!attached)
                return;

            attached = false;

            EventBus.Unsubscribe<BossFightStartedEvent>(OnFightStarted);
            EventBus.Unsubscribe<BossFightEndedEvent>(OnFightEnded);
            EventBus.Unsubscribe<AttackAttemptEvent>(OnAttackAttempt);
            EventBus.Unsubscribe<AttackHitEvent>(OnAttackHit);
            EventBus.Unsubscribe<PlayerDodgeEvent>(OnDodge);
            EventBus.Unsubscribe<PlayerSkillEvent>(OnSkill);
            EventBus.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
            EventBus.Unsubscribe<CombatTickEvent>(OnCombatTick);
            EventBus.Unsubscribe<BossPhaseEvent>(OnBossPhase);
            EventBus.Unsubscribe<BossHpEvent>(OnBossHp);
            EventBus.Unsubscribe<ParrySuccessEvent>(OnParrySuccess);
            EventBus.Unsubscribe<VulnerableHitEvent>(OnVulnerableHit);
        }

        public void Clear()
        {
            rounds.Clear();
            HasRound = false;
            LastRound = default;
            ResetRound();
            fightActive = false;
        }

        private void OnFightStarted(BossFightStartedEvent evt)
        {
            ResetRound();

            fightActive = evt.isMeleeClass;
            fightStartTime = evt.time;
            maxPhase = 1;
        }

        private void OnFightEnded(BossFightEndedEvent evt)
        {
            if (!fightActive)
                return;

            fightActive = false;

            float duration = evt.time > fightStartTime
                ? evt.time - fightStartTime
                : 0f;

            RoundStats stats = new RoundStats
            {
                attackAttempts = attackAttempts,
                attackHits = attackHits,
                dodges = dodges,
                skillUses = skillUses,
                parrySuccesses = parrySuccesses,
                vulnerableHits = vulnerableHits,
                duration = duration,
                combatTime = combatTime,
                bossHpLostRatio = bossHpLostRatio,
                victory = evt.victory,
                usedUltimate = usedUltimate,
                stalled = stalled || duration > MAX_ROUND_SECONDS,
                engaged = engaged,
                maxPhase = maxPhase
            };

            rounds.Add(stats);
            LastRound = stats;
            HasRound = true;
        }

        private void OnAttackAttempt(AttackAttemptEvent evt)
        {
            if (!fightActive)
                return;

            attackAttempts++;
        }

        private void OnAttackHit(AttackHitEvent evt)
        {
            if (!fightActive)
                return;

            attackHits++;
            engaged = true;
        }

        private void OnDodge(PlayerDodgeEvent evt)
        {
            if (!fightActive)
                return;

            dodges++;
        }

        private void OnSkill(PlayerSkillEvent evt)
        {
            if (!fightActive)
                return;

            skillUses++;

            if (evt.isUltimate)
                usedUltimate = true;
        }

        private void OnPlayerDamaged(PlayerDamagedEvent evt)
        {
            if (!fightActive)
                return;

            engaged = true;
        }

        private void OnCombatTick(CombatTickEvent evt)
        {
            if (!fightActive || evt.deltaTime <= 0f)
                return;

            if (evt.inCombat)
            {
                combatTime += evt.deltaTime;
                outOfCombatStreak = 0f;
                return;
            }

            outOfCombatStreak += evt.deltaTime;

            if (outOfCombatStreak > MAX_OUT_OF_COMBAT_STREAK)
                stalled = true;
        }

        private void OnBossPhase(BossPhaseEvent evt)
        {
            if (!fightActive)
                return;

            int phase = evt.phase < 1
                ? 1
                : evt.phase > MAX_PHASE
                    ? MAX_PHASE
                    : evt.phase;

            if (phase > maxPhase)
                maxPhase = phase;
        }

        private void OnBossHp(BossHpEvent evt)
        {
            if (!fightActive || evt.maxHp <= 0f)
                return;

            float lost = (evt.maxHp - evt.currentHp) / evt.maxHp;

            if (lost < 0f)
                lost = 0f;

            if (lost > 1f)
                lost = 1f;

            if (lost > bossHpLostRatio)
                bossHpLostRatio = lost;
        }

        private void OnParrySuccess(ParrySuccessEvent evt)
        {
            if (!fightActive)
                return;

            parrySuccesses++;
        }

        private void OnVulnerableHit(VulnerableHitEvent evt)
        {
            if (!fightActive)
                return;

            vulnerableHits++;
        }

        private void ResetRound()
        {
            combatTime = 0f;
            outOfCombatStreak = 0f;
            bossHpLostRatio = 0f;
            stalled = false;
            engaged = false;
            maxPhase = 1;
            attackAttempts = 0;
            attackHits = 0;
            dodges = 0;
            skillUses = 0;
            parrySuccesses = 0;
            vulnerableHits = 0;
            usedUltimate = false;
        }
    }
}
