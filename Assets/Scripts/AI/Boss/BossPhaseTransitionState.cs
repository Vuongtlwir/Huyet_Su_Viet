using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossPhaseTransitionState : IFsmState<BossContext>
    {
        private float timer;
        private float totalDuration;
        private BossPhase nextPhase;
        private GameObject auraRoot;

        public string StateName => "PhaseTransition";

        public void OnEnter(BossContext ctx)
        {
            ctx.isInvulnerable = true;
            ctx.agent.IsStopped = true;
            ctx.currentAttack = null;

            BossPhaseData data = ctx.phaseData;
            timer = data.phaseTransitionDuration;
            totalDuration = timer;
            nextPhase = ctx.currentPhase == BossPhase.Phase1
                ? BossPhase.Phase2
                : BossPhase.Enrage;

            PlayEnter(ctx);
        }

        public void Tick(BossContext ctx)
        {
            timer -= ctx.deltaTime;

            if (timer > 0f)
                return;

            PlayFinish(ctx);

            BossPhaseData nextData = ctx.controller.GetPhaseData(nextPhase);

            ctx.currentPhase = nextPhase;
            ctx.phaseData = nextData;

            EventBus.Publish(new BossPhaseEvent
            {
                time = ctx.time,
                phase = (int)nextPhase
            });

            ctx.controller.ResetCooldownsForNewPhase();
            ctx.isInvulnerable = false;

            ctx.RequestState(
                BossStateId.PhaseTransitionRecover,
                BossTransitionPriority.Normal);
        }

        public void OnExit(BossContext ctx)
        {
            ctx.isInvulnerable = false;

            if (auraRoot != null)
            {
                Object.Destroy(auraRoot);
                auraRoot = null;
            }
        }

        private Color GetTint()
        {
            return nextPhase == BossPhase.Enrage
                ? BossVfx.Crimson
                : BossVfx.Gold;
        }

        private void PlayEnter(BossContext ctx)
        {
            if (ctx.bossTransform == null)
                return;

            Vector3 feet = ctx.bossTransform.position;
            Vector3 ground = feet;
            ground.y = 0.05f;
            Color tint = GetTint();

            BossVfx.Flash(feet + Vector3.up * 1.5f, tint, 3f, 6f, 0.4f);

            BossVfx.Ring(ground, 0.2f, 0.1f, tint, 4.5f, 0.45f);
            BossVfx.Ring(ground, 0.35f, 0.1f, tint, 4.5f, 0.5f);
            BossVfx.Ring(ground, 0.5f, 0.1f, tint, 4.5f, 0.55f);

            BossVfx.Burst(feet + Vector3.up * 0.3f, tint, 26, 0.25f, 1.2f, 1.2f, 1.2f, true);

            Color smoke = tint;
            smoke.a = 0.55f;
            BossVfx.Puff(feet + Vector3.up * 0.4f, smoke, 12, 0.6f, 0.5f, 0.8f);

            auraRoot = new GameObject("BossPhaseAura");
            auraRoot.transform.SetParent(ctx.bossTransform, false);
            auraRoot.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            float duration = Mathf.Max(0.01f, totalDuration);

            GameObject ring = BossVfx.Circle(
                auraRoot.transform,
                Vector3.zero,
                0.8f,
                0.12f,
                tint);

            if (ring != null)
            {
                BossVfxFade.Attach(
                    ring,
                    null,
                    ring.GetComponent<LineRenderer>(),
                    null,
                    tint,
                    duration,
                    0.25f,
                    1f,
                    1f,
                    true,
                    true);
            }

            GameObject glow = new GameObject("BossPhaseLight");
            glow.transform.SetParent(auraRoot.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = tint;
            light.range = 5f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;

            BossVfxFade.Attach(
                glow,
                null,
                null,
                light,
                tint,
                duration,
                0.25f,
                1f,
                1f,
                true,
                true);
        }

        private void PlayFinish(BossContext ctx)
        {
            if (ctx.bossTransform == null)
                return;

            Vector3 feet = ctx.bossTransform.position;
            Vector3 ground = feet;
            ground.y = 0.05f;
            Color tint = GetTint();

            BossVfx.Ring(ground, 0.8f, 0.14f, tint, 2.5f, 0.3f);
            BossVfx.Flash(feet + Vector3.up * 1.5f, tint, 2.5f, 5f, 0.25f);
            BossVfx.Burst(feet + Vector3.up * 1f, tint, 20, 0.22f, 2.5f, 0.3f, 1f, false);

            if (nextPhase == BossPhase.Enrage)
            {
                CameraController camera = Object.FindFirstObjectByType<CameraController>();

                if (camera != null)
                    camera.Shake(0.2f, 0.2f);
            }
        }
    }
}
