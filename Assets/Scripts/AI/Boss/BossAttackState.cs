using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossAttackState : IFsmState<BossContext>
    {
        private const float COMBO_DISTANCE = 2.0f;
        private const float MELEE_ARC_HALF_DEGREES = 75f;
        private const float DASH_DAMAGE_RADIUS = 4f;

        private readonly SkillManager skillManager = new SkillManager();

        private bool comboUsed;
        private bool waveSpawned;
        private bool stormSpawned;
        private bool meleeDamageApplied;
        private PlayerHealth targetHealth;
        private float attackStartedAt;
        private int escapedDodgeId;
        private Vector3 dashDirection;
        private float dashRemaining;

        public string StateName => "Attack";

        public void OnEnter(BossContext ctx)
        {
            if (ctx.currentAttack == null)
            {
                ctx.RequestState(
                    BossStateId.Idle,
                    BossTransitionPriority.Normal);
                return;
            }

            comboUsed = false;
            waveSpawned = false;
            stormSpawned = false;
            meleeDamageApplied = false;
            targetHealth = ctx.target != null ? ctx.target.GetComponentInParent<PlayerHealth>() : null;
            attackStartedAt = Time.time;
            escapedDodgeId = 0;
            ctx.lastActionWasTeleport = false;
            ctx.nextAttackTime = ctx.time + ctx.controller.AttackInterval;

            BossSkillData skill = ctx.currentAttack;
            ctx.RecordSkillUse(skill.skillId);

            if (skill.isDash)
            {
                ctx.nextDashTime = ctx.time + skill.cooldown;

                Vector3 direction = ctx.target != null
                    ? ctx.target.position - ctx.bossTransform.position
                    : ctx.bossTransform.forward;

                direction.y = 0f;

                if (direction.sqrMagnitude < 0.0001f)
                    direction = ctx.bossTransform.forward;

                dashDirection = direction.normalized;
                dashRemaining = skill.dashDistance;

                ctx.agent.ResetPath();
                ctx.agent.IsStopped = false;
            }
            else
            {
                ctx.agent.IsStopped = true;
            }

            ctx.controller.SnapFaceTarget();

            skillManager.Begin(skill);
            PlaySkillClip(ctx, skill);
        }

        public void Tick(BossContext ctx)
        {
            BossSkillData skill = ctx.currentAttack;

            if (skill == null)
            {
                ctx.RequestState(
                    BossStateId.Idle,
                    BossTransitionPriority.Normal);
                return;
            }

            skillManager.Tick(ctx.deltaTime);

            if (!meleeDamageApplied &&
                !skill.isWave &&
                !skill.isStorm &&
                skillManager.Phase == BossSkillPhase.Active)
            {
                TryApplyMeleeDamage(ctx, skill);
            }
            else if (escapedDodgeId != 0)
            {
                FinishMeleeCheck();
            }

            if (skill.isWave &&
                !waveSpawned &&
                skillManager.NormalizedTime >= skill.spawnAtNormalized)
            {
                waveSpawned = true;
                ctx.nextWaveTime = ctx.time + skill.cooldown;
                ctx.controller.SpawnWave(ctx, skill, attackStartedAt);
            }

            if (skill.isStorm &&
                !stormSpawned &&
                (skillManager.NormalizedTime >= skill.spawnAtNormalized ||
                 skillManager.IsDone))
            {
                stormSpawned = true;
                ctx.controller.SpawnStorm(ctx, skill);
            }

            if (skill.isDash &&
                skillManager.Phase == BossSkillPhase.Active)
            {
                MoveDash(ctx, skill);
            }

            if (!comboUsed &&
                skill == ctx.phaseData.attackB &&
                ctx.phaseData.attackC != null &&
                skillManager.Phase == BossSkillPhase.Active)
            {
                float normalized = skillManager.NormalizedTime;

                if (normalized >= ctx.phaseData.comboWindowStart &&
                    normalized <= ctx.phaseData.comboWindowEnd &&
                    ctx.distanceToTarget <= COMBO_DISTANCE)
                {
                    comboUsed = true;
                    FinishMeleeCheck();
                    attackStartedAt = Time.time;
                    meleeDamageApplied = false;
                    ctx.currentAttack = ctx.phaseData.attackC;
                    ctx.RecordSkillUse(ctx.currentAttack.skillId);
                    skillManager.Begin(ctx.currentAttack);
                    PlaySkillClip(ctx, ctx.currentAttack);
                    return;
                }
            }

            if (skillManager.IsDone)
            {
                ctx.RequestState(
                    BossStateId.Recover,
                    BossTransitionPriority.Normal);
            }
        }

        public void OnExit(BossContext ctx)
        {
            skillManager.Cancel();
            ctx.agent.IsStopped = true;
        }

        private static void PlaySkillClip(BossContext ctx, BossSkillData skill)
        {
            if (ctx.animator == null || skill == null || skill.clip == null)
                return;

            float total = skill.windup + skill.active + skill.recover;

            float timeScale = total > 0f ? skill.clip.length / total : 1f;

            ctx.animator.PlayAction(skill.clip, timeScale);
        }

        private void FinishMeleeCheck()
        {
            if (!meleeDamageApplied && targetHealth != null)
                targetHealth.ConfirmSpatialDodge(escapedDodgeId);
            escapedDodgeId = 0;
        }

        private bool InMeleeZone(BossContext ctx, BossSkillData skill, Vector3 position)
        {
            float radius = skill.isDash ? DASH_DAMAGE_RADIUS : skill.range;
            if (Vector3.Distance(ctx.bossTransform.position, position) > radius)
                return false;

            if (!skill.isSweep)
            {
                Vector3 to = position - ctx.bossTransform.position;
                to.y = 0f;

                Vector3 forward = skill.isDash ? dashDirection : ctx.bossTransform.forward;
                forward.y = 0f;

                if (to.sqrMagnitude > 0.0001f &&
                    forward.sqrMagnitude > 0.0001f &&
                    Vector3.Dot(forward.normalized, to.normalized) <
                    Mathf.Cos(MELEE_ARC_HALF_DEGREES * Mathf.Deg2Rad))
                {
                    return false;
                }
            }
            return true;
        }

        private void TryApplyMeleeDamage(BossContext ctx, BossSkillData skill)
        {
            if (ctx.target == null || targetHealth == null || ctx.bossTransform == null)
                return;

            if (!InMeleeZone(ctx, skill, ctx.target.position))
            {
                if (skill.damage > 0f && targetHealth.HasDodgeSince(attackStartedAt) &&
                    InMeleeZone(ctx, skill, targetHealth.DodgeOrigin) &&
                    !InMeleeZone(ctx, skill, targetHealth.DodgePosition))
                    escapedDodgeId = targetHealth.DodgeId;
                return;
            }

            targetHealth.TakeBossDamage(skill.damage, DamageKind.Melee);
            meleeDamageApplied = true;
        }

        private void MoveDash(BossContext ctx, BossSkillData skill)
        {
            if (dashRemaining <= 0f || skill.dashSpeed <= 0f)
                return;

            float step = skill.dashSpeed * ctx.deltaTime;

            if (step > dashRemaining)
                step = dashRemaining;

            ctx.agent.Move(dashDirection * step);
            dashRemaining -= step;
        }
    }
}
