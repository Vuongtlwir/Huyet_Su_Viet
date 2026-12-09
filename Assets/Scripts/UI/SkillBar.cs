using UnityEngine;
using UnityEngine.UI;

public class SkillBar : MonoBehaviour
{
    [SerializeField] private SkillManager skillManager;
    [SerializeField] private Image[] cooldownFills = new Image[3];

    private void Update()
    {
        if (skillManager == null || cooldownFills == null)
            return;

        int count = Mathf.Min(cooldownFills.Length, skillManager.Count);

        for (int i = 0; i < count; i++)
        {
            if (cooldownFills[i] != null)
                cooldownFills[i].fillAmount = skillManager.CooldownNormalized(i);
        }
    }
}
