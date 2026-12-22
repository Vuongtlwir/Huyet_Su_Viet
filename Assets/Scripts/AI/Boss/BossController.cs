using BossAI.Core;
using BossAI.Enemy;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace BossAI.Boss
{
    [RequireComponent(typeof(BossHealth))]
    public class BossController : MonoBehaviour, IDamageable
    {
        private const float DISTANCE_BAND_HYSTERESIS = 0.4f;
        private const float MIN_FACING_SQR = 0.0001f;
        private const float RECOVER_VULNERABLE_GRACE = 0.5f;
        private const float ENRAGE_SEE_RANGE = 5f;

        private const float SKILL_RANGE_WEIGHT = 3f;
        private const float SKILL_SECOND_LAST_PENALTY = 2f;
        private const float SKILL_THIRD_LAST_PENALTY = 0.75f;
        private const float SKILL_RANDOM_JITTER = 0.35f;

        [SerializeField] private Transform target;
        [SerializeField] private BossPhaseData phase1Data;
        [SerializeField] private BossPhaseData phase2Data = null;
        [SerializeField] private BossPhaseData phase3Data = null;
        [SerializeField] private float stunDuration = 1.5f;
        [SerializeField] private float turnSpeed = 540f;
        [SerializeField] private BossSwordWave wavePrefab;
        [SerializeField] private EnemyPerception perception;
        [SerializeField] private float detectConfirmTime = 0.5f;

        [Header("Boss difficulty")]
        [SerializeField] private bool enableDda = true;
        [SerializeField] private BossTier fixedTier = BossTier.Normal;
        [SerializeField] private BossTimingProfile easy = new BossTimingProfile(1.25f, 1.30f, 1.25f);
        [SerializeField] private BossTimingProfile hard = new BossTimingProfile(0.80f, 0.75f, 0.60f);

        [Header("VFX")]
        [SerializeField] private Material vfxAdditiveMaterial;
        [SerializeField] private Material vfxAlphaMaterial;
        [SerializeField] private Material vfxCrescentMaterial;

        [Header("Sword Wave Spawn")]
        [SerializeField] private float waveSpawnHeight = 1.3f;
        [SerializeField] private float waveSpawnForward = 0.5f;


        private BossContext context;
        private Fsm<BossContext> fsm;
        private EnemyPathAgent pathAgent;
        private float seenTimer;
        private float vulnerableUntil;

        private static readonly BossTimingProfile NormalTiming = new BossTimingProfile(1f, 1f, 1f);
        private BossTimingProfile timing = NormalTiming;
        public BossTier ActiveTier { get; private set; } = BossTier.Normal;
        public string TierSource { get; private set; } = "pending";
        public float? ScoreAtStart { get; private set; }
        public float AttackInterval => (context?.phaseData?.attackInterval ?? 0f) * timing.attackIntervalMultiplier;
        public float ReactionDelay => (context?.phaseData?.idleReactionDelay ?? 0f) * timing.reactionMultiplier;
        public float StormSpread => (context?.phaseData?.stormLateralSpread ?? 0f) * timing.stormSpreadMultiplier;

        public float RecoveryTime(float baseSeconds) => baseSeconds * timing.attackIntervalMultiplier;

        private void ConfigureFight(bool isMelee)
        {
            ScoreAtStart = isMelee ? GameManager.SessionScore : null;
            ActiveTier = enableDda ? BossDifficulty.ForNextFight(ScoreAtStart) : fixedTier;
            TierSource = !enableDda ? "fixed" : ScoreAtStart.HasValue ? "ema" : "default";

            timing = ActiveTier == BossTier.Easy ? easy : ActiveTier == BossTier.Hard ? hard : NormalTiming;
        }

        public string CurrentStateName =>
            fsm != null ? fsm.CurrentStateName : "None";

        public bool IsDead => context != null && context.isDead;

        public bool IsDormant =>
            context != null && context.currentPhase == BossPhase.Dormant;

        public bool SeesTarget => context != null && context.seesTarget;

        public bool HasAggro => context != null && context.hasAggro;

        public float DistanceToTarget =>
            context != null ? context.distanceToTarget : 0f;

        public Vector3 LastKnownTargetPosition =>
            context != null ? context.lastKnownTargetPosition : transform.position;

        public string CurrentPhaseName =>
            context != null ? context.currentPhase.ToString() : "None";

        public Transform Target => target;

        public bool IsStunned => context != null && context.isStunned;

        public bool IsInvulnerable => context != null && context.isInvulnerable;

        public bool IsRecovering => CurrentStateName == "Recover";

        public bool IsVulnerable =>
            IsStunned || IsRecovering || Time.time < vulnerableUntil;

        public void MarkRecoverEnd()
        {
            vulnerableUntil = Time.time + RECOVER_VULNERABLE_GRACE;
        }

        private void Awake()
        {
            BossVfx.Configure(vfxAdditiveMaterial, vfxAlphaMaterial, vfxCrescentMaterial);

            pathAgent = GetComponent<EnemyPathAgent>();

            if (pathAgent == null)
                pathAgent = gameObject.AddComponent<EnemyPathAgent>();

            if (perception == null)
                perception = GetComponent<EnemyPerception>();

            NavMeshAgent legacyAgent = GetComponent<NavMeshAgent>();

            if (legacyAgent != null)
                legacyAgent.enabled = false;

            if (phase1Data == null)
                phase1Data = new BossPhaseData();

            phase1Data.phase = BossPhase.Phase1;

            if (phase2Data != null)
                phase2Data.phase = BossPhase.Phase2;

            if (phase3Data != null)
                phase3Data.phase = BossPhase.Enrage;
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");

                if (player != null)
                    target = player.transform;
            }

            context = new BossContext
            {
                controller = this,
                bossTransform = transform,
                target = target,
                agent = pathAgent,
                perception = perception,
                health = GetComponent<BossHealth>(),
                animator = GetComponent<BossAnimator>(),
                currentPhase = BossPhase.Dormant,
                phaseData = phase1Data,
                stunDuration = stunDuration
            };

            BossStateSet states = new BossStateSet();
            context.states = states;

            fsm = new Fsm<BossContext>(context);
            context.fsm = fsm;

            fsm.Initialize(states.Get(BossStateId.Dormant));
        }

        public void ActivateBoss()
        {
            if (context == null || context.currentPhase != BossPhase.Dormant)
                return;

            context.currentPhase = BossPhase.Phase1;
            context.phaseData = phase1Data;
            context.hasAggro = true;
            context.lastKnownTargetPosition = target != null
                ? target.position
                : transform.position;

            PlayAppearVfx();

            PlayerHealth playerHealth = target != null
                ? target.GetComponent<PlayerHealth>()
                : null;

            bool isMelee = playerHealth == null ||
                           playerHealth.Class == CharacterClass.Melee;

            ConfigureFight(isMelee);
            context.health.InitializeForTier(ActiveTier);
            EventBus.Publish(new BossFightStartedEvent
            {
                time = Time.time,
                isMeleeClass = isMelee
            });

            context.RequestState(
                BossStateId.Chase,
                BossTransitionPriority.Normal);
        }

        private void PlayAppearVfx()
        {
            Vector3 feet = transform.position;
            Vector3 ground = feet;
            ground.y = 0.05f;

            Color smoke = BossVfx.Violet;
            smoke.a = 0.8f;

            BossVfx.Puff(feet + Vector3.up * 0.8f, smoke, 18, 0.6f, 0.5f, 0.5f);
            BossVfx.Ring(ground, 0.4f, 0.1f, BossVfx.Violet, 6f, 0.3f);
            BossVfx.Burst(feet + Vector3.up * 0.8f, BossVfx.Violet, 16, 0.2f, 2.5f, 0.3f, 0.4f, true);
            BossVfx.Flash(feet + Vector3.up * 1.2f, BossVfx.Violet, 2f, 4f, 0.2f);
        }

        private void Update()
        {
            if (context == null || fsm == null)
                return;

            context.deltaTime = Time.deltaTime;
            context.time = Time.time;

            context.distanceToTarget = target != null
                ? Vector3.Distance(transform.position, target.position)
                : float.PositiveInfinity;

            if (context.currentPhase == BossPhase.Dormant)
            {
                fsm.Tick();
                return;
            }

            UpdatePerception();
            UpdateMeleeBand();

            context.teleportCooldown = Mathf.Max(
                0f,
                context.teleportCooldown - Time.deltaTime);

            ApplyGlobalRequests();
            fsm.Tick();
        }

        private void ApplyGlobalRequests()
        {
            if (context.isDead)
                return;

            if (context.currentPhase == BossPhase.Enrage &&
                context.health != null &&
                context.health.CurrentHp <= 0f)
            {
                context.RequestState(
                    BossStateId.Dead,
                    BossTransitionPriority.Dead);
                return;
            }

            if (context.isStunned ||
                context.isInvulnerable ||
                context.isPhaseTransitionRecover)
                return;

            if (CanPhaseTransition())
            {
                context.RequestState(
                    BossStateId.PhaseTransition,
                    BossTransitionPriority.PhaseTransition);
            }
        }

        public bool CanPhaseTransition()
        {
            if (context == null || context.health == null)
                return false;

            float threshold = context.health.GetThreshold(context.currentPhase);

            return threshold > 0f &&
                   context.health.NormalizedHp <= threshold;
        }

        private void UpdatePerception()
        {
            if (context == null || target == null)
                return;

            bool sees = perception != null && perception.CanSee(target);

            if (!sees &&
                context.currentPhase == BossPhase.Enrage &&
                context.distanceToTarget < ENRAGE_SEE_RANGE)
            {
                sees = true;
            }

            context.seesTarget = sees;

            if (!sees)
            {
                seenTimer = 0f;
                return;
            }

            context.lastKnownTargetPosition = target.position;

            if (context.hasAggro)
                return;

            seenTimer += Time.deltaTime;

            if (seenTimer >= detectConfirmTime)
                context.hasAggro = true;
        }

        private void UpdateMeleeBand()
        {
            if (target == null || context.phaseData == null)
                return;

            Vector3 flat = target.position - transform.position;
            flat.y = 0f;

            context.UpdateMeleeBand(
                flat.magnitude,
                context.phaseData.dMelee,
                DISTANCE_BAND_HYSTERESIS);
        }

        public void FaceTarget()
        {
            if (target == null)
                return;

            FaceDirection(target.position - transform.position);
        }

        public void SnapFaceTarget()
        {
            if (target == null)
                return;

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < MIN_FACING_SQR)
                return;

            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        public void FaceDirection(Vector3 direction)
        {
            direction.y = 0f;

            if (direction.sqrMagnitude < MIN_FACING_SQR)
                return;

            Quaternion look = Quaternion.LookRotation(direction, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                look,
                turnSpeed * Time.deltaTime);
        }

        public BossSkillData SelectAttack(BossContext ctx)
        {
            if (ctx == null || ctx.phaseData == null)
                return null;

            return SelectBest(ctx);
        }

        private static BossSkillData SelectBest(BossContext ctx)
        {
            BossSkillData best = null;
            float bestScore = float.NegativeInfinity;

            BossPhaseData data = ctx.phaseData;

            EvaluateSkill(ctx, data.attackB, ref best, ref bestScore);
            EvaluateSkill(ctx, data.attackC, ref best, ref bestScore);
            EvaluateSkill(ctx, data.attackDash, ref best, ref bestScore);
            EvaluateSkill(ctx, data.attackSweep, ref best, ref bestScore);
            EvaluateSkill(ctx, data.attackWave, ref best, ref bestScore);
            EvaluateSkill(ctx, data.attackStorm, ref best, ref bestScore);

            return best;
        }

        private static void EvaluateSkill(
            BossContext ctx,
            BossSkillData skill,
            ref BossSkillData best,
            ref float bestScore)
        {
            float score = ScoreSkill(ctx, skill);

            if (score > bestScore)
            {
                bestScore = score;
                best = skill;
            }
        }

        private static float ScoreSkill(
            BossContext ctx,
            BossSkillData skill)
        {
            if (skill == null || skill.skillId <= 0)
                return float.NegativeInfinity;

            bool enrage = ctx.currentPhase == BossPhase.Enrage;

            if (skill.skillId == ctx.lastUsedSkillId)
                return float.NegativeInfinity;

            if (skill.isStorm)
            {
                if (!enrage)
                    return float.NegativeInfinity;

                if (ctx.hasActiveStorm)
                    return float.NegativeInfinity;

                if (ctx.time < ctx.nextAttackTime)
                    return float.NegativeInfinity;

                if (ctx.distanceToTarget <= ctx.phaseData.dStormGate)
                    return float.NegativeInfinity;
            }
            else if (skill.isWave)
            {
                if (enrage)
                {
                    if (ctx.time < ctx.nextAttackTime)
                        return float.NegativeInfinity;
                }
                else if (ctx.time < ctx.nextWaveTime)
                {
                    return float.NegativeInfinity;
                }

                if (ctx.distanceToTarget < ctx.phaseData.dWaveMin ||
                    ctx.distanceToTarget > ctx.phaseData.dWaveMax)
                {
                    return float.NegativeInfinity;
                }
            }
            else if (skill.isSweep)
            {
                if (ctx.time < ctx.nextAttackTime)
                    return float.NegativeInfinity;

                if (ctx.distanceToTarget > ctx.phaseData.dPolearm)
                    return float.NegativeInfinity;
            }
            else if (skill.isDash)
            {
                if (enrage)
                {
                    if (ctx.time < ctx.nextAttackTime)
                        return float.NegativeInfinity;
                }
                else if (ctx.time < ctx.nextDashTime)
                {
                    return float.NegativeInfinity;
                }

                if (ctx.distanceToTarget < ctx.phaseData.dMelee ||
                    ctx.distanceToTarget > ctx.phaseData.dSweep)
                {
                    return float.NegativeInfinity;
                }
            }
            else
            {
                if (ctx.time < ctx.nextAttackTime)
                    return float.NegativeInfinity;

                if (ctx.distanceToTarget > skill.range)
                    return float.NegativeInfinity;
            }

            float score = DistanceScore(ctx, skill);

            if (skill.skillId == ctx.previousSkillId)
                score -= SKILL_SECOND_LAST_PENALTY;
            else if (skill.skillId == ctx.thirdLastSkillId)
                score -= SKILL_THIRD_LAST_PENALTY;

            score += UnityEngine.Random.value * SKILL_RANDOM_JITTER;
            return score;
        }

        private static float DistanceScore(
            BossContext ctx,
            BossSkillData skill)
        {
            BossPhaseData data = ctx.phaseData;
            float distance = ctx.distanceToTarget;

            if (skill.isStorm)
            {
                float gate = data.dStormGate;
                float span = Mathf.Max(0.01f, data.dWaveMax - gate);
                float fit = Mathf.Clamp01((distance - gate) / span);
                return fit * SKILL_RANGE_WEIGHT;
            }

            if (skill.isWave)
            {
                float mid = (data.dWaveMin + data.dWaveMax) * 0.5f;
                float half = Mathf.Max(
                    0.01f,
                    (data.dWaveMax - data.dWaveMin) * 0.5f);

                float fit = 1f - Mathf.Abs(distance - mid) / half;
                return Mathf.Clamp01(fit) * SKILL_RANGE_WEIGHT;
            }

            if (skill.isSweep)
            {
                float sweepRange = Mathf.Max(0.01f, data.dPolearm);
                float sweepFit = 1f - Mathf.Clamp01(distance / sweepRange);
                return sweepFit * SKILL_RANGE_WEIGHT;
            }

            if (skill.isDash)
            {
                float mid = (data.dMelee + data.dSweep) * 0.5f;
                float half = Mathf.Max(
                    0.01f,
                    (data.dSweep - data.dMelee) * 0.5f);

                float fit = 1f - Mathf.Abs(distance - mid) / half;
                return Mathf.Clamp01(fit) * SKILL_RANGE_WEIGHT;
            }

            float range = Mathf.Max(0.01f, skill.range);
            float nearFit = 1f - Mathf.Clamp01(distance / range);
            return nearFit * SKILL_RANGE_WEIGHT;
        }

        public BossPhaseData GetPhaseData(BossPhase phase)
        {
            if (phase == BossPhase.Phase1)
                return phase1Data;

            if (phase == BossPhase.Phase2)
                return phase2Data;

            if (phase == BossPhase.Enrage)
                return phase3Data;

            return null;
        }

        public void ResetCooldownsForNewPhase()
        {
            if (context == null)
                return;

            context.nextAttackTime = context.time;
            context.nextDashTime = context.time;
            context.nextWaveTime = context.time;
            context.teleportCooldown = 0f;
            context.lastActionWasTeleport = false;
        }

        public void SpawnWave(BossContext ctx, BossSkillData skill, float attackStartedAt)
        {
            if (wavePrefab == null || ctx == null || skill == null)
                return;

            Vector3 origin = ctx.bossTransform.position;

            Vector3 targetPosition = ctx.target != null
                ? ctx.target.position
                : origin + ctx.bossTransform.forward * skill.waveMaxDistance;

            Vector3 direction = targetPosition - origin;
            direction.y = 0f;

            if (direction.sqrMagnitude < MIN_FACING_SQR)
            {
                direction = ctx.bossTransform.forward;
                direction.y = 0f;
            }

            if (direction.sqrMagnitude < MIN_FACING_SQR)
                direction = Vector3.forward;

            direction.Normalize();

            Vector3 spawnPosition =
                origin +
                Vector3.up * waveSpawnHeight +
                direction * waveSpawnForward;

            Vector3 launchDirection = targetPosition - spawnPosition;
            launchDirection.y = 0f;

            if (launchDirection.sqrMagnitude < MIN_FACING_SQR)
                launchDirection = direction;

            launchDirection.Normalize();

            Quaternion spawnRotation =
                Quaternion.LookRotation(launchDirection, Vector3.up);

            BossVfx.Burst(spawnPosition, BossVfx.Violet, 12, 0.18f, 2.5f, 0.25f, 0.25f, false);
            BossVfx.Flash(spawnPosition, BossVfx.Violet, 1.5f, 3f, 0.15f);

            BossSwordWave wave = Instantiate(
                wavePrefab,
                spawnPosition,
                spawnRotation);

            wave.Initialize(
                launchDirection,
                skill.waveSpeed,
                skill.damage,
                skill.waveMaxDistance,
                ctx.target != null ? ctx.target.GetComponentInParent<PlayerHealth>() : null,
                attackStartedAt);
        }

        public void SpawnStorm(BossContext ctx, BossSkillData skill)
        {
            if (ctx == null || skill == null || ctx.target == null)
                return;

            if (ctx.hasActiveStorm)
                return;

            if (ctx.distanceToTarget <= ctx.phaseData.dStormGate)
                return;

            GameObject stormObject = new GameObject("BossStorm");
            BossStorm storm = stormObject.AddComponent<BossStorm>();

            storm.Initialize(
                ctx,
                ctx.target,
                ctx.phaseData.stormVolleys,
                ctx.phaseData.stormBolts,
                ctx.phaseData.stormTelegraph,
                ctx.phaseData.stormBoltRadius,
                ctx.phaseData.stormDamagePercent,
                ctx.phaseData.stormDamageFlat,
                ctx.phaseData.stormPredictTime,
                StormSpread);

            ctx.hasActiveStorm = true;
            ctx.activeStorm = storm;
        }

        public void ApplyStun(float duration = -1f)
        {
            if (context == null || context.isDead)
                return;

            if (context.isInvulnerable ||
                context.isPhaseTransitionRecover ||
                context.isStunned)
                return;

            context.stunDuration = duration > 0f ? duration : stunDuration;
            context.isStunned = true;

            context.RequestState(
                BossStateId.Stunned,
                BossTransitionPriority.Stunned);
        }

        public void TakeDamage(float amount)
        {
            ApplyDamage(amount, false);
        }

        public void TakeSkillDamage(float amount)
        {
            ApplyDamage(amount, true);
        }

        private void ApplyDamage(float amount, bool fromSkill)
        {
            if (context == null || context.isDead || context.isInvulnerable)
                return;

            bool wasVulnerable = IsVulnerable;
            float actual = context.health.TakeDamage(amount, context.currentPhase);

            if (actual > 0f)
            {
                if (fromSkill)
                    EventBus.Publish(new EffectiveSkillEvent());

                EventBus.Publish(new BossHpEvent
                {
                    time = Time.time,
                    maxHp = context.health.MaxHp,
                    currentHp = context.health.CurrentHp
                });

                if (wasVulnerable)
                    EventBus.Publish(new VulnerableHitEvent { time = Time.time });

                AlertToTarget();
            }
        }

        private void AlertToTarget()
        {
            if (context == null || target == null)
                return;

            if (context.currentPhase == BossPhase.Dormant)
                return;

            context.hasAggro = true;
            context.lastKnownTargetPosition = target.position;

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > MIN_FACING_SQR)
                transform.rotation =
                    Quaternion.LookRotation(direction, Vector3.up);
        }

        public void StopForGameOver()
        {
            if (pathAgent != null)
                pathAgent.IsStopped = true;

            if (context != null && context.animator != null)
                context.animator.StopAction();

            enabled = false;
        }

        [ContextMenu("Test Damage 100")]
        private void TestDamage()
        {
            TakeDamage(100f);
        }

        [ContextMenu("Test Stun")]
        private void TestStun()
        {
            ApplyStun();
        }

        [ContextMenu("Log Current State")]
        private void LogCurrentState()
        {
            Debug.Log(CurrentStateName);
        }
    }
}
