using UnityEngine;
using UnityEngine.InputSystem;

namespace BossAI.Boss
{
    public class BossIntroSword : MonoBehaviour
    {
        [SerializeField] private BossController boss;
        [SerializeField] private float interactRange = 2.5f;

        private bool activated;

        private void Awake()
        {
            if (boss == null)
                boss = FindFirstObjectByType<BossController>();
        }

        private void Update()
        {
            if (activated || boss == null)
                return;

            PlayerHealth player = FindFirstObjectByType<PlayerHealth>();

            if (player == null || player.IsDead)
                return;

            Vector3 delta = player.transform.position - transform.position;
            delta.y = 0f;

            if (delta.sqrMagnitude > interactRange * interactRange)
                return;

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || !keyboard.fKey.wasPressedThisFrame)
                return;

            activated = true;
            boss.ActivateBoss();
            gameObject.SetActive(false);
        }
    }
}
