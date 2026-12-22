using UnityEngine;

namespace BossAI.Enemy
{
    public class EnemyPerception : MonoBehaviour
    {
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float targetHeight = 1f;
        [SerializeField] private float viewRange = 20f;
        [SerializeField] private float fovDegrees = 90f;
        [SerializeField] private Color lineColor = Color.yellow;
        [SerializeField] private Color seenColor = Color.green;

        public float EyeHeight => eyeHeight;
        public float TargetHeight => targetHeight;
        public float ViewRange => viewRange;
        public float FovDegrees => fovDegrees;
        public Color LineColor => lineColor;
        public Color SeenColor => seenColor;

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
    }
}
