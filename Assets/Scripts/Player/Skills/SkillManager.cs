using BossAI.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public class SkillManager : MonoBehaviour
{
    private const int ULTIMATE_SLOT_INDEX = 2;

    [SerializeField] private Skill[] slots = new Skill[3];
    [SerializeField] private Key[] slotKeys = { Key.Q, Key.E, Key.R };

    private PlayerController playerController;
    private PlayerHealth playerHealth;
    private int movementLocks;

    public int Count => slots != null ? slots.Length : 0;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerHealth = GetComponent<PlayerHealth>();
    }

    public Skill Get(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length)
            return null;

        return slots[index];
    }

    public float CooldownNormalized(int index)
    {
        Skill skill = Get(index);
        return skill != null ? skill.CooldownNormalized : 0f;
    }

    public void AcquireMovementLock()
    {
        movementLocks++;

        if (movementLocks == 1 && playerController != null)
            playerController.enabled = false;
    }

    public void ReleaseMovementLock()
    {
        if (movementLocks > 0)
            movementLocks--;

        if (movementLocks > 0 || playerController == null)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        playerController.enabled = true;
    }

    public bool TryUse(int index)
    {
        Skill skill = Get(index);

        if (skill == null || !skill.IsReady)
            return false;

        if (playerHealth != null && playerHealth.IsDead)
            return false;

        if (!CanStart(index))
            return false;

        for (int i = 0; i < slots.Length; i++)
        {
            if (i == index)
                continue;

            Skill other = slots[i];

            if (other != null && other.IsCancellable)
                other.Cancel();
        }

        bool activated = skill.TryActivate();

        if (activated)
        {
            EventBus.Publish(new PlayerSkillEvent
            {
                time = Time.time,
                isUltimate = index == ULTIMATE_SLOT_INDEX
            });
        }

        return activated;
    }

    private bool CanStart(int index)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (i == index)
                continue;

            Skill other = slots[i];

            if (other != null && other.IsRunning && !other.IsCancellable)
                return false;
        }

        return true;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || slots == null || slotKeys == null)
            return;

        int count = Mathf.Min(slots.Length, slotKeys.Length);

        for (int i = 0; i < count; i++)
        {
            if (slots[i] != null &&
                keyboard[slotKeys[i]].wasPressedThisFrame)
            {
                TryUse(i);
            }
        }
    }
}
