using UnityEngine;
using UnityEngine.InputSystem;

public class SkillManager : MonoBehaviour
{
    [SerializeField] private Skill[] slots = new Skill[3];
    [SerializeField] private Key[] slotKeys = { Key.Q, Key.E, Key.R };

    public int Count => slots != null ? slots.Length : 0;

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

    public bool TryUse(int index)
    {
        Skill skill = Get(index);
        return skill != null && skill.TryActivate();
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
                slots[i].TryActivate();
            }
        }
    }
}
