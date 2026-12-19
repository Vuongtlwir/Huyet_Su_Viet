using System.Collections;
using BossAI.Boss;
using UnityEngine;

public class ParrySkill : Skill
{
    [SerializeField] private float counterDamage = 20.25f;
    [SerializeField] private float stunDuration = 1.5f;

    private BossController boss;
    private SkillVfx vfx;
    private bool parried;

    protected override void Awake()
    {
        base.Awake();
        boss = FindFirstObjectByType<BossController>();
        vfx = GetComponent<SkillVfx>();
    }

    private void Reset()
    {
        windup = 0f;
        active = 0.45f;
        recover = 0.5f;
        cooldown = 8f;
    }

    protected override IEnumerator Execute()
    {
        if (Animator != null)
            Animator.PlayParry();

        parried = false;

        LockMovement();

        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        FaceToward(boss != null ? boss.transform : null);

        if (windup > 0f)
        {
            Phase = SkillPhase.Windup;
            yield return new WaitForSeconds(windup);
        }

        Phase = SkillPhase.Active;

        if (vfx != null)
            vfx.PlayGuard(true);

        if (Health != null)
            Health.OpenParryWindow(active, OnParrySuccess);

        float elapsed = 0f;

        while (elapsed < active && !parried)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (Health != null)
            Health.CloseParryWindow();

        if (vfx != null)
        {
            vfx.PlayGuard(false);

            if (!parried)
                vfx.PlayParryFail();
        }

        if (!parried && recover > 0f)
        {
            Phase = SkillPhase.Recover;
            yield return new WaitForSeconds(recover);
        }

        UnlockMovement();
    }

    private void OnParrySuccess()
    {
        parried = true;

        if (vfx != null)
            vfx.PlayParrySuccess();

        if (boss == null)
            return;

        boss.TakeDamage(counterDamage);
        boss.ApplyStun(stunDuration);
    }
}
