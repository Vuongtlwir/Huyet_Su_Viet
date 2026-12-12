using UnityEngine;

namespace BossAI.Boss
{
    public class BossStorm : MonoBehaviour
    {
        private BossContext context;
        private Transform target;
        private PlayerHealth targetHealth;
        private CharacterController targetController;

        private int volleys;
        private int bolts;
        private float telegraph;
        private float boltRadius;
        private float damagePercent;
        private float predictTime;
        private float lateralSpread;

        private Vector3[] boltPositions;
        private int volleyIndex;
        private float timer;
        private bool initialized;

        public void Initialize(
            BossContext ctx,
            Transform playerTarget,
            int volleyCount,
            int boltCount,
            float telegraphTime,
            float boltHitRadius,
            float damageFraction,
            float predictionTime,
            float spread)
        {
            context = ctx;
            target = playerTarget;
            targetHealth = playerTarget != null
                ? playerTarget.GetComponent<PlayerHealth>()
                : null;
            targetController = playerTarget != null
                ? playerTarget.GetComponent<CharacterController>()
                : null;

            volleys = Mathf.Max(1, volleyCount);
            bolts = Mathf.Max(1, boltCount);
            telegraph = Mathf.Max(0.01f, telegraphTime);
            boltRadius = Mathf.Max(0.01f, boltHitRadius);
            damagePercent = Mathf.Clamp01(damageFraction);
            predictTime = Mathf.Max(0f, predictionTime);
            lateralSpread = Mathf.Max(0f, spread);

            boltPositions = new Vector3[bolts];
            volleyIndex = 0;
            timer = telegraph;
            initialized = true;

            LockBolts();
        }

        private void Update()
        {
            if (!initialized)
                return;

            timer -= Time.deltaTime;

            if (timer > 0f)
                return;

            Strike();

            volleyIndex++;

            if (volleyIndex >= volleys)
            {
                Finish();
                return;
            }

            LockBolts();
            timer = telegraph;
        }

        private void LockBolts()
        {
            Vector3 position = target != null
                ? target.position
                : transform.position;

            Vector3 velocity = targetController != null
                ? targetController.velocity
                : Vector3.zero;

            velocity.y = 0f;

            boltPositions[0] = position;

            if (bolts <= 1)
                return;

            Vector3 predicted = position + velocity * predictTime;

            Vector3 forward = velocity.sqrMagnitude > 0.0001f
                ? velocity.normalized
                : Vector3.forward;

            Vector3 side =
                Vector3.Cross(Vector3.up, forward) * lateralSpread;

            boltPositions[1] = predicted + side;

            if (bolts > 2)
                boltPositions[2] = predicted - side;

            for (int i = 3; i < bolts; i++)
                boltPositions[i] = predicted;
        }

        private void Strike()
        {
            if (targetHealth == null || target == null)
                return;

            Vector3 position = target.position;

            for (int i = 0; i < boltPositions.Length; i++)
            {
                Vector3 offset = boltPositions[i] - position;
                offset.y = 0f;

                if (offset.sqrMagnitude > boltRadius * boltRadius)
                    continue;

                targetHealth.TakeDamage(
                    targetHealth.CurrentHp * damagePercent,
                    DamageKind.Area);
                return;
            }
        }

        private void Finish()
        {
            if (context != null)
            {
                context.hasActiveStorm = false;
                context.activeStorm = null;
            }

            Destroy(gameObject);
        }
    }
}
