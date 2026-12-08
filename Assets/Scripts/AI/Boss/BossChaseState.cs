using BossAI.Core;
using UnityEngine;

namespace BossAI.Boss
{
    public class BossChaseState : IFsmState<BossContext>
    {
        private const float MIN_DIRECTION_SQR = 0.0001f;
        private const float STRAFE_STOP_DISTANCE = 0.5f;
        private const float SEARCH_ARRIVE_DISTANCE = 0.7f;
        private const float SCAN_SPEED_DEG = 60f;
        private const float SCAN_HALF_DEG = 70f;
        private const float SCAN_PAUSE_SEC = 0.7f;

        private float strafeTimer;
        private int strafeSide = 1;

        private bool searching;
        private bool arrivedToScan;
        private Vector3 scanBaseForward;
        private float scanAngle;
        private float scanDir = 1f;
        private float scanPauseTimer;

        public string StateName => "Chase";

        public void OnEnter(BossContext ctx)
        {
            ctx.agent.IsStopped = false;
            ctx.agent.StoppingDistance = STRAFE_STOP_DISTANCE;

            searching = false;
            arrivedToScan = false;

            strafeSide = -strafeSide;
            strafeTimer = Mathf.Max(
                0.01f,
                ctx.phaseData.chaseStrafeFlipInterval);
        }

        public void Tick(BossContext ctx)
        {
            if (ctx.target == null || ctx.phaseData == null)
            {
                ctx.agent.IsStopped = true;
                return;
            }

            if (!ctx.seesTarget)
            {
                TickSearch(ctx);
                return;
            }

            searching = false;

            Vector3 perceived = ctx.PerceivedTargetPosition;

            ctx.controller.FaceDirection(
                perceived - ctx.bossTransform.position);

            BossPhaseData data = ctx.phaseData;
            BossSkillData skill = ctx.seesTarget
                ? ctx.controller.SelectAttack(ctx)
                : null;

            if (skill != null)
            {
                ctx.currentAttack = skill;
                ctx.RequestState(
                    BossStateId.Attack,
                    BossTransitionPriority.Normal);
                return;
            }

            if (ctx.seesTarget &&
                ctx.currentPhase != BossPhase.Phase1 &&
                ctx.distanceToTarget > data.dWaveMax &&
                ctx.teleportCooldown <= 0f &&
                !ctx.lastActionWasTeleport)
            {
                ctx.RequestState(
                    BossStateId.Teleport,
                    BossTransitionPriority.Normal);
                return;
            }

            if (ctx.seesTarget && ctx.insideMeleeBand)
            {
                ctx.RequestState(
                    BossStateId.Idle,
                    BossTransitionPriority.Normal);
                return;
            }

            strafeTimer -= ctx.deltaTime;

            if (strafeTimer <= 0f)
            {
                strafeTimer = Mathf.Max(
                    0.01f,
                    data.chaseStrafeFlipInterval);
                strafeSide = -strafeSide;
            }

            Vector3 toTarget =
                perceived - ctx.bossTransform.position;
            toTarget.y = 0f;

            Vector3 aim = perceived;

            if (toTarget.sqrMagnitude > MIN_DIRECTION_SQR)
            {
                Vector3 direction = toTarget.normalized;
                Vector3 side =
                    Vector3.Cross(Vector3.up, direction) * strafeSide;

                aim += side * data.chaseStrafeDistance;
            }

            ctx.agent.SetDestination(aim);
        }

        private void TickSearch(BossContext ctx)
        {
            Vector3 bossPosition = ctx.bossTransform.position;
            Vector3 anchor = ctx.lastKnownTargetPosition;
            anchor.y = bossPosition.y;

            if (!searching)
            {
                searching = true;
                arrivedToScan = false;
                ctx.agent.IsStopped = false;
                ctx.agent.SetDestination(anchor);
                return;
            }

            if (!arrivedToScan)
            {
                Vector3 flat = anchor - bossPosition;
                flat.y = 0f;

                if (flat.magnitude > SEARCH_ARRIVE_DISTANCE)
                {
                    ctx.agent.SetDestination(anchor);
                    return;
                }

                arrivedToScan = true;
                ctx.agent.IsStopped = true;

                scanBaseForward = ctx.bossTransform.forward;
                scanBaseForward.y = 0f;

                if (scanBaseForward.sqrMagnitude < MIN_DIRECTION_SQR)
                    scanBaseForward = Vector3.forward;

                scanBaseForward.Normalize();
                scanAngle = 0f;
                scanDir = 1f;
                scanPauseTimer = SCAN_PAUSE_SEC;
            }

            if (scanPauseTimer > 0f)
            {
                scanPauseTimer -= ctx.deltaTime;
            }
            else
            {
                scanAngle += SCAN_SPEED_DEG * ctx.deltaTime * scanDir;

                if (scanAngle >= SCAN_HALF_DEG)
                {
                    scanAngle = SCAN_HALF_DEG;
                    scanDir = -1f;
                    scanPauseTimer = SCAN_PAUSE_SEC;
                }
                else if (scanAngle <= -SCAN_HALF_DEG)
                {
                    scanAngle = -SCAN_HALF_DEG;
                    scanDir = 1f;
                    scanPauseTimer = SCAN_PAUSE_SEC;
                }
            }

            Vector3 look = Quaternion.Euler(0f, scanAngle, 0f) * scanBaseForward;
            ctx.controller.FaceDirection(look);
        }

        public void OnExit(BossContext ctx)
        {
            searching = false;
            arrivedToScan = false;
            scanPauseTimer = 0f;
            ctx.agent.IsStopped = true;
        }
    }
}
