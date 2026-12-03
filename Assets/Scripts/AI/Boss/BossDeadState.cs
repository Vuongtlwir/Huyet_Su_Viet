using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossDeadState : IFsmState<BossContext>
    {
        public string StateName => "Dead";

        public void OnEnter(BossContext ctx)
        {
            ctx.isDead = true;
            ctx.currentAttack = null;

            if (ctx.agent != null)
                ctx.agent.IsStopped = true;

            if (ctx.activeStorm != null)
            {
                UnityEngine.Object.Destroy(ctx.activeStorm.gameObject);
                ctx.activeStorm = null;
            }

            ctx.hasActiveStorm = false;
        }

        public void Tick(BossContext ctx)
        {
        }

        public void OnExit(BossContext ctx)
        {
        }
    }
}
