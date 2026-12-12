using UnityEngine;

namespace BossAI.Boss
{
    public class BossSwordWave : MonoBehaviour
    {
        private Vector3 direction;
        private float speed;
        private float damage;
        private float maxDistance;
        private float traveled;
        private bool initialized;

        public void Initialize(
            Vector3 moveDirection,
            float moveSpeed,
            float hitDamage,
            float travelDistance)
        {
            direction = moveDirection.normalized;
            speed = moveSpeed;
            damage = hitDamage;
            maxDistance = travelDistance;
            traveled = 0f;
            initialized = true;
        }

        private void Update()
        {
            if (!initialized)
                return;

            float step = speed * Time.deltaTime;

            transform.position += direction * step;
            traveled += step;

            if (traveled >= maxDistance)
                Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            PlayerHealth health = other.GetComponent<PlayerHealth>();

            if (health == null)
                health = other.GetComponentInParent<PlayerHealth>();

            if (health != null)
                health.TakeDamage(damage, DamageKind.Projectile);

            Destroy(gameObject);
        }
    }
}
