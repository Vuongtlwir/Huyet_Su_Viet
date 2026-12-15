using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossPhaseTransitionRecoverState : IFsmState<BossContext>
    {
        private float timer;

        public string StateName => "PhaseTransitionRecover";

        public void OnEnter(BossContext ctx)
        {
            ctx.isPhaseTransitionRecover = true;
            ctx.isInvulnerable = false;
            ctx.agent.IsStopped = true;
            timer = ctx.phaseData.phaseTransitionRecoverDuration;

            PlayRecover(ctx);
        }

        public void Tick(BossContext ctx)
        {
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
            ctx.isPhaseTransitionRecover = false;
        }

        private static void PlayRecover(BossContext ctx)
        {
            if (ctx.bossTransform == null)
                return;

            Vector3 feet = ctx.bossTransform.position;
            Vector3 ground = feet;
            ground.y = 0.05f;

            Color tint = ctx.currentPhase == BossPhase.Enrage
                ? BossVfx.Crimson
                : BossVfx.Gold;

            BossVfx.Ring(ground, 0.6f, 0.1f, tint, 1f, 0.4f);
            BossVfx.Flash(feet + Vector3.up * 1.5f, tint, 1.5f, 4f, 0.2f);
        }
    }
}
