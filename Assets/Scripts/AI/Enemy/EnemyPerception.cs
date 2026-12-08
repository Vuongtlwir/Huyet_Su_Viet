using UnityEngine;

namespace BossAI.Enemy
{
    public class EnemyPerception : MonoBehaviour
    {
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private Transform target;
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float targetHeight = 1f;
        [SerializeField] private float viewRange = 20f;
        [SerializeField] private float fovDegrees = 90f;
        [SerializeField] private Color lineColor = Color.yellow;
        [SerializeField] private Color seenColor = Color.green;

        private bool lastSeen;
        private bool hasLast;

        private void Update()
        {
            if (target == null)
                return;

            bool seen = CanSee(target);

            if (!hasLast || seen != lastSeen)
            {
                hasLast = true;
                lastSeen = seen;
                Debug.Log(seen ? "[Perception] CAN see" : "[Perception] cannot see: " + FailReason(target));
            }
        }

        public bool CanSee(Transform t)
        {
            if (t == null)
                return false;

            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 point = t.position + Vector3.up * targetHeight;
            Vector3 dir = point - eye;

            if (dir.sqrMagnitude > viewRange * viewRange)
                return false;

            if (dir.sqrMagnitude > 0.0001f &&
                Vector3.Dot(transform.forward, dir.normalized) <
                Mathf.Cos(fovDegrees * 0.5f * Mathf.Deg2Rad))
                return false;

            return !Physics.Linecast(eye, point, obstacleMask);
        }

        private string FailReason(Transform t)
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 point = t.position + Vector3.up * targetHeight;
            Vector3 dir = point - eye;

            if (dir.sqrMagnitude > viewRange * viewRange)
                return "out of range";

            if (Vector3.Dot(transform.forward, dir.normalized) <
                Mathf.Cos(fovDegrees * 0.5f * Mathf.Deg2Rad))
                return "outside fov";

            return "blocked (no line of sight)";
        }

        private void OnDrawGizmos()
        {
            if (target == null)
                return;

            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPoint = target.position + Vector3.up * targetHeight;

            Gizmos.color = CanSee(target) ? seenColor : lineColor;
            Gizmos.DrawLine(eye, targetPoint);
            Gizmos.DrawWireSphere(eye, 0.15f);
            Gizmos.DrawWireSphere(targetPoint, 0.15f);

            DrawFovCone(eye);
        }

        private void DrawFovCone(Vector3 eye)
        {
            const int steps = 20;

            Vector3 forward = transform.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;

            forward.Normalize();

            float half = fovDegrees * 0.5f;
            Vector3 prev = Vector3.zero;
            bool hasPrev = false;

            for (int i = 0; i <= steps; i++)
            {
                float angle = -half + (2f * half) * i / steps;
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * forward;
                Vector3 point = eye + dir * viewRange;

                Gizmos.DrawLine(eye, point);

                if (hasPrev)
                    Gizmos.DrawLine(prev, point);

                prev = point;
                hasPrev = true;
            }
        }
    }
}
