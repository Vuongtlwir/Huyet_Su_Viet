using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossDormantState : IFsmState<BossContext>
    {
        public string StateName => "Dormant";

        public void OnEnter(BossContext ctx)
        {
            ctx.isInvulnerable = true;
            ctx.hasAggro = false;

            if (ctx.agent != null)
                ctx.agent.IsStopped = true;

            SetVisible(ctx, false);
        }

        public void Tick(BossContext ctx)
        {
        }

        public void OnExit(BossContext ctx)
        {
            ctx.isInvulnerable = false;
            SetVisible(ctx, true);
        }

        private static void SetVisible(BossContext ctx, bool visible)
        {
            if (ctx.bossTransform == null)
                return;

            Renderer[] renderers =
                ctx.bossTransform.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = visible;
            }
        }
    }
}
