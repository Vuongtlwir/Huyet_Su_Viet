using BossAI.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BossAI.Boss
{
    public class BossTeleportState : IFsmState<BossContext>
    {
        private float timer;

        public string StateName => "Teleport";

        public void OnEnter(BossContext ctx)
        {
            ctx.agent.isStopped = true;

            BossPhaseData data = ctx.phaseData;

            ctx.teleportCooldown = data.teleportCooldown;
            ctx.lastActionWasTeleport = true;
            timer = data.teleportRecover;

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

            NavMeshHit hit;
            // Cần lưu ý vì nếu kh tìm được vị trí thích hợp thì kh dịch chuyển nhưng vẫn cooldown cần lưu ý xử lý sau 
            if (NavMesh.SamplePosition(
                    destination,
                    out hit,
                    2f,
                    NavMesh.AllAreas))
            {
                ctx.agent.Warp(hit.position);
            }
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
            ctx.agent.isStopped = false;
        }
    }
}
