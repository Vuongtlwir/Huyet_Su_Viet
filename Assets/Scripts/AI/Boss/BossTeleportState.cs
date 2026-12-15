using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossTeleportState : IFsmState<BossContext>
    {
        private float timer;

        public string StateName => "Teleport";

        public void OnEnter(BossContext ctx)
        {
            ctx.agent.IsStopped = true;

            BossPhaseData data = ctx.phaseData;

            ctx.teleportCooldown = data.teleportCooldown;
            ctx.lastActionWasTeleport = true;
            timer = data.teleportRecover;

            Vector3 origin = ctx.bossTransform.position;
            Vector3 destination;

            bool approach =
                ctx.currentPhase != BossPhase.Phase1 &&
                ctx.target != null &&
                ctx.distanceToTarget >= data.dMelee;

            if (approach)
            {
                Vector3 toTarget =
                    ctx.target.position - ctx.bossTransform.position;

                toTarget.y = 0f;

                if (toTarget.sqrMagnitude < 0.0001f)
                    toTarget = ctx.bossTransform.forward;

                toTarget.Normalize();

                destination =
                    ctx.target.position -
                    toTarget * data.teleportApproachDistance;
            }
            else
            {
                Vector3 direction = ctx.target != null
                    ? ctx.bossTransform.position - ctx.target.position
                    : ctx.bossTransform.forward;

                direction.y = 0f;

                if (direction.sqrMagnitude < 0.0001f)
                    direction = ctx.bossTransform.forward;

                destination =
                    ctx.bossTransform.position +
                    direction.normalized * data.teleportDistance;
            }

            Vector3 walkablePoint;
            // Cần lưu ý vì nếu kh tìm được vị trí thích hợp thì kh dịch chuyển nhưng vẫn cooldown cần lưu ý xử lý sau 
            if (ctx.agent.TryGetNearestWalkable(
                    destination,
                    out walkablePoint))
            {
                PlayVanish(origin);
                ctx.agent.Warp(walkablePoint);
                PlayAppear(ctx.bossTransform.position);
            }
        }

        private static void PlayVanish(Vector3 origin)
        {
            Vector3 ground = origin;
            ground.y = 0.05f;

            Color smoke = BossVfx.Violet;
            smoke.a = 0.8f;

            BossVfx.Puff(origin + Vector3.up * 0.8f, smoke, 16, 0.6f, 0.45f, 0.45f);
            BossVfx.Ring(ground, 0.6f, 0.09f, BossVfx.Violet, 0.1f, 0.22f);
            BossVfx.Flash(origin + Vector3.up, BossVfx.Violet, 1.5f, 3f, 0.15f);
        }

        private static void PlayAppear(Vector3 position)
        {
            Vector3 ground = position;
            ground.y = 0.05f;

            Color smoke = BossVfx.Crimson;
            smoke.a = 0.75f;

            BossVfx.Puff(position + Vector3.up * 0.8f, smoke, 18, 0.6f, 0.5f, 0.5f);
            BossVfx.Ring(ground, 0.2f, 0.1f, BossVfx.Violet, 7.5f, 0.28f);
            BossVfx.Streak(position + Vector3.up * 0.1f, 2.4f, 0.35f, BossVfx.Violet, 0.25f);
            BossVfx.Burst(position + Vector3.up * 0.8f, BossVfx.Violet, 16, 0.2f, 2.5f, 0.3f, 0.4f, true);
            BossVfx.Flash(position + Vector3.up * 1.2f, BossVfx.Violet, 2f, 4f, 0.2f);
        }

        public void Tick(BossContext ctx)
        {
            ctx.controller.FaceTarget();

            timer -= ctx.deltaTime;

            if (timer <= 0f)
            {
                ctx.RequestState(
                    BossStateId.Idle,
                    BossTransitionPriority.Normal);
            }
        }

        public void OnExit(BossContext ctx)
        {
            ctx.agent.IsStopped = false;
        }
    }
}
