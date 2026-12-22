using BossAI.Boss;
using BossAI.Enemy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BossAI.AiDebug
{
    public class AiDebugOverlay : MonoBehaviour
    {
        private const float LABEL_UPDATE_INTERVAL = 0.1f;
        private const int FOV_STEPS = 16;

        [SerializeField] private BossController boss;
        [SerializeField] private EnemyPathAgent agent;
        [SerializeField] private EnemyPerception perception;
        [SerializeField] private bool visibleOnStart = false;

        private bool visible;
        private float labelTimer;
        private string labelText = string.Empty;

        private void Awake()
        {
            visible = visibleOnStart;
            ResolveRefs();
        }

        private void ResolveRefs()
        {
            if (boss == null)
                boss = FindFirstObjectByType<BossController>();

            if (boss == null)
                return;

            if (agent == null)
                agent = boss.GetComponent<EnemyPathAgent>();

            if (perception == null)
                perception = boss.GetComponent<EnemyPerception>();
        }

        private void Update()
        {
            if (Keyboard.current != null &&
                Keyboard.current.f1Key.wasPressedThisFrame)
            {
                visible = !visible;
            }

            if (!visible)
                return;

            labelTimer -= Time.deltaTime;

            if (labelTimer > 0f)
                return;

            labelTimer = LABEL_UPDATE_INTERVAL;
            labelText = BuildLabel();
        }

        private string BuildLabel()
        {
            if (boss == null)
                return "AI Debug: no boss";

            Vector3 lkp = boss.LastKnownTargetPosition;

            return
                "State: " + boss.CurrentStateName +
                "  |  Phase: " + boss.CurrentPhaseName +
                "  |  Aggro: " + boss.HasAggro +
                "  |  CanSee: " + boss.SeesTarget +
                "\nDist: " + boss.DistanceToTarget.ToString("0.00") +
                "  |  Stunned: " + boss.IsStunned +
                "  |  Vulnerable: " + boss.IsVulnerable +
                "\nLKP: (" + lkp.x.ToString("0.0") + ", " +
                lkp.z.ToString("0.0") + ")" +
                "\nTier: " + boss.ActiveTier + " (" + boss.TierSource + ")" +
                "  |  EMA in: " + (boss.ScoreAtStart?.ToString("F4") ?? "-") +
                "  |  Interval: " + boss.AttackInterval.ToString("F3") +
                "  |  Reaction: " + boss.ReactionDelay.ToString("F3") +
                "  |  Storm spread: " + boss.StormSpread.ToString("F2");
        }

        private void OnGUI()
        {
            if (!visible || string.IsNullOrEmpty(labelText))
                return;

            GUI.Label(new Rect(10f, 10f, 900f, 100f), labelText);
        }

        private void OnDrawGizmos()
        {
            if (!visible)
                return;

            ResolveRefs();

            Transform bossTransform = boss != null ? boss.transform : transform;
            Vector3 bossPosition = bossTransform.position;
            Vector3 eye = bossPosition + Vector3.up * (perception != null ? perception.EyeHeight : 1.6f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(bossPosition + Vector3.up * 0.1f,
                bossPosition + Vector3.up * 0.1f + bossTransform.forward * 2.5f);

            if (perception != null)
            {
                bool sees = boss != null && boss.SeesTarget;
                Color coneColor = sees ? perception.SeenColor : perception.LineColor;

                Vector3 forward = bossTransform.forward;
                forward.y = 0f;

                if (forward.sqrMagnitude < 0.0001f)
                    forward = Vector3.forward;

                forward.Normalize();

                float half = perception.FovDegrees * 0.5f;
                float range = perception.ViewRange;

                Gizmos.color = coneColor;
                Gizmos.DrawWireSphere(eye, 0.15f);

                Vector3 prev = Vector3.zero;

                for (int i = 0; i <= FOV_STEPS; i++)
                {
                    float angle = -half + (2f * half) * i / FOV_STEPS;
                    Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
                    Vector3 point = eye + dir * range;

                    Gizmos.DrawLine(eye, point);

                    if (i > 0)
                        Gizmos.DrawLine(prev, point);

                    prev = point;
                }

                if (boss != null && boss.Target != null)
                {
                    Vector3 targetPoint =
                        boss.Target.position +
                        Vector3.up * perception.TargetHeight;

                    Gizmos.color = sees ? perception.SeenColor : Color.red;
                    Gizmos.DrawLine(eye, targetPoint);
                    Gizmos.DrawWireSphere(targetPoint, 0.15f);
                }
            }

            if (agent != null && agent.HasPath)
            {
                Gizmos.color = Color.yellow;

                Vector3 prevPoint = bossPosition;
                var waypoints = agent.Waypoints;

                for (int i = 0; i < waypoints.Count; i++)
                {
                    Gizmos.DrawLine(prevPoint, waypoints[i]);
                    Gizmos.DrawWireSphere(waypoints[i], 0.2f);
                    prevPoint = waypoints[i];
                }
            }

            if (boss != null)
            {
                Vector3 lkp = boss.LastKnownTargetPosition;

                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(lkp + Vector3.up * 0.1f, 0.4f);
                Gizmos.DrawLine(lkp, lkp + Vector3.up * 1.5f);
            }
        }
    }
}
