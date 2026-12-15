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

        public float EyeHeight => eyeHeight;
        public float TargetHeight => targetHeight;
        public float ViewRange => viewRange;
        public float FovDegrees => fovDegrees;
        public Color LineColor => lineColor;
        public Color SeenColor => seenColor;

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
    }
}
