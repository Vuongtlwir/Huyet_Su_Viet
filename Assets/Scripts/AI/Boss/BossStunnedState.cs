using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossStunnedState : IFsmState<BossContext>
    {
        private const float HEAD_HEIGHT = 1.5f;
        private const float HEAD_ARC_RADIUS = 0.3f;

        private float timer;
        private GameObject stunRoot;

        public string StateName => "Stunned";

        public void OnEnter(BossContext ctx)
        {
            ctx.isStunned = true;
            ctx.agent.IsStopped = true;
            timer = ctx.stunDuration;

            PlayStunEnter(ctx);
        }

        public void Tick(BossContext ctx)
        {
            timer -= ctx.deltaTime;

            if (timer > 0f)
                return;

            ctx.isStunned = false;

            if (ctx.controller.CanPhaseTransition())
            {
                ctx.RequestState(
                    BossStateId.PhaseTransition,
                    BossTransitionPriority.PhaseTransition);
                return;
            }

            ctx.RequestState(
                BossStateId.Idle,
                BossTransitionPriority.Normal);
        }

        public void OnExit(BossContext ctx)
        {
            ctx.isStunned = false;
            PlayStunExit(ctx);
        }

        private void PlayStunEnter(BossContext ctx)
        {
            if (ctx.bossTransform == null)
                return;

            Vector3 feet = ctx.bossTransform.position;
            float duration = Mathf.Max(0.01f, ctx.stunDuration);

            BossVfx.Flash(feet + Vector3.up * 1.5f, BossVfx.Gold, 2f, 4f, 0.15f);

            Color smoke = BossVfx.Gold;
            smoke.a = 0.6f;
            BossVfx.Puff(feet + Vector3.up * 0.3f, smoke, 8, 0.35f, 0.4f, 0.5f);

            stunRoot = new GameObject("BossStunVfx");
            stunRoot.transform.SetParent(ctx.bossTransform, false);
            stunRoot.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            GameObject headArc = BossVfx.Arc(
                stunRoot.transform,
                new Vector3(0f, HEAD_HEIGHT, 0f),
                HEAD_ARC_RADIUS,
                0.07f,
                BossVfx.Gold,
                0f,
                270f);

            if (headArc != null)
            {
                BossVfxFade spin = BossVfxFade.Attach(
                    headArc,
                    null,
                    headArc.GetComponent<LineRenderer>(),
                    null,
                    BossVfx.Gold,
                    duration,
                    0.15f,
                    1f,
                    1f,
                    false,
                    true);

                spin.SpinSpeed = 180f;
            }
        }

        private void PlayStunExit(BossContext ctx)
        {
            if (stunRoot != null)
            {
                Object.Destroy(stunRoot);
                stunRoot = null;
            }

            if (ctx.bossTransform == null)
                return;

            BossVfx.Burst(
                ctx.bossTransform.position + Vector3.up * 1f,
                BossVfx.Gold,
                12,
                0.15f,
                2f,
                0.25f,
                0.4f,
                false);
        }
    }
}
