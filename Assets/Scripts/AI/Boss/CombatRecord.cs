using System.Collections.Generic;
using BossAI.Core;

namespace BossAI.Boss
{
    public struct RoundStats
    {
        public int attackAttempts;
        public int attackHits;
        public int dodges;
        public int successfulDodges;
        public int spatialDodges;
        public int skillUses;
        public int effectiveSkills;
        public int parrySuccesses;
        public int vulnerableHits;
        public float duration;
        public float combatTime;
        public float bossHpLostRatio;
        public bool victory;
        public bool usedUltimate;
        public bool engaged;
        public int maxPhase;
    }

    public class CombatRecord
    {
        public const int MAX_PHASE = 3;

        private readonly List<RoundStats> rounds = new List<RoundStats>();
        private readonly PlayerSkillModel skillModel = new PlayerSkillModel();

        private bool attached;
        private bool fightActive;
        private float fightStartTime;
        private float combatTime;
        private float bossHpLostRatio;
        private bool engaged;
        private int maxPhase;
        private int attackAttempts;
        private int attackHits;
        private int dodges;
        private int successfulDodges;
        private int spatialDodges;
        private bool pendingDodge;
        private int skillUses;
        private int effectiveSkills;
        private bool pendingSkill;
        private int parrySuccesses;
        private int vulnerableHits;
        private bool usedUltimate;

        public IReadOnlyList<RoundStats> Rounds => rounds;
        public int RoundCount => rounds.Count;
        public float? SessionScore => skillModel.HasScore ? skillModel.Score : (float?)null;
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
            EventBus.Subscribe<DodgeSuccessEvent>(OnDodgeSuccess);
            EventBus.Subscribe<EffectiveSkillEvent>(OnEffectiveSkill);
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
            EventBus.Unsubscribe<DodgeSuccessEvent>(OnDodgeSuccess);
            EventBus.Unsubscribe<EffectiveSkillEvent>(OnEffectiveSkill);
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
            skillModel.Reset();
            HasRound = false;
            LastRound = default;
            ResetRound();
            fightActive = false;
        }

        private void OnFightStarted(BossFightStartedEvent evt)
        {
            ResetRound();
            HasRound = false;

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
                successfulDodges = successfulDodges,
                spatialDodges = spatialDodges,
                skillUses = skillUses,
                effectiveSkills = effectiveSkills,
                parrySuccesses = parrySuccesses,
                vulnerableHits = vulnerableHits,
                duration = duration,
                combatTime = combatTime,
                bossHpLostRatio = bossHpLostRatio,
                victory = evt.victory,
                usedUltimate = usedUltimate,
                engaged = engaged,
                maxPhase = maxPhase
            };

            rounds.Add(stats);
            skillModel.Update(stats);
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
            pendingDodge = true;
        }

        private void OnDodgeSuccess(DodgeSuccessEvent evt)
        {
            if (!fightActive || !pendingDodge)
                return;

            pendingDodge = false;
            successfulDodges++;
            if (evt.spatial)
                spatialDodges++;
        }

        private void OnSkill(PlayerSkillEvent evt)
        {
            if (!fightActive)
                return;

            skillUses++;
            pendingSkill = true;

            if (evt.isUltimate)
                usedUltimate = true;
        }

        private void OnEffectiveSkill(EffectiveSkillEvent evt)
        {
            if (!fightActive || !pendingSkill)
                return;

            pendingSkill = false;
            effectiveSkills++;
            engaged = true;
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
                combatTime += evt.deltaTime;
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
            OnEffectiveSkill(new EffectiveSkillEvent());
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
            bossHpLostRatio = 0f;
            engaged = false;
            maxPhase = 1;
            attackAttempts = 0;
            attackHits = 0;
            dodges = 0;
            successfulDodges = 0;
            spatialDodges = 0;
            pendingDodge = false;
            skillUses = 0;
            effectiveSkills = 0;
            pendingSkill = false;
            parrySuccesses = 0;
            vulnerableHits = 0;
            usedUltimate = false;
        }
    }
}
