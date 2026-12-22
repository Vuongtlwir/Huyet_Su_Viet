using BossAI.Enemy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BossAI.Boss
{
    public class BossIntroSword : MonoBehaviour
    {
        [SerializeField] private BossController boss;
        [SerializeField] private float interactRange = 2.5f;

        private const float INTRO_DISTANCE = 12f;
        private const float NEAR_DISTANCE = 8f;
        private const float MIN_DISTANCE = 7f;
        private const float ANGLE_STEP = 15f;
        private const int SIDE_STEPS = 3;
        private bool activated;

        private void Awake()
        {
            if (boss == null)
                boss = FindFirstObjectByType<BossController>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (activated || boss == null || !boss.IsDormant ||
                keyboard == null || !keyboard.fKey.wasPressedThisFrame)
                return;

            Transform target = boss.Target;
            if (target == null || !target.TryGetComponent(out PlayerHealth player) || player.IsDead)
                return;

            Vector3 delta = player.transform.position - transform.position;
            delta.y = 0f;

            if (delta.sqrMagnitude > interactRange * interactRange)
                return;

            if (!PlaceBoss(target))
                return;
            boss.ActivateBoss();
            if (boss.IsDormant)
                return;

            activated = true;
            gameObject.SetActive(false);
        }

        private bool PlaceBoss(Transform target)
        {
            if (!boss.TryGetComponent(out EnemyPathAgent agent))
                return false;

            Camera view = Camera.main;
            Vector3 forward = view != null ? view.transform.forward : target.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 origin = target.position;
            origin.y = boss.transform.position.y;

            for (int i = 0; i <= SIDE_STEPS * 2; i++)
            {
                int step = (i + 1) / 2;
                float angle = (i % 2 == 0 ? -step : step) * ANGLE_STEP;
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * forward;
                if (TryPlace(agent, origin, direction * INTRO_DISTANCE) ||
                    TryPlace(agent, origin, direction * NEAR_DISTANCE))
                    return true;
            }

            return false;
        }

        private bool TryPlace(EnemyPathAgent agent, Vector3 origin, Vector3 offset)
        {
            if (!agent.TryGetNearestWalkable(origin + offset, out Vector3 point))
                return false;

            Vector3 towardPlayer = origin - point;
            if (towardPlayer.sqrMagnitude < MIN_DISTANCE * MIN_DISTANCE ||
                Physics.Linecast(origin + Vector3.up, point + Vector3.up,
                    LayerConfig.WallMask, QueryTriggerInteraction.Ignore))
                return false;

            boss.transform.SetPositionAndRotation(point, Quaternion.LookRotation(towardPlayer));
            return true;
        }
    }
}
