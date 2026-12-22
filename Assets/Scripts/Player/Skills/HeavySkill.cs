using System.Collections;
using BossAI.Boss;
using UnityEngine;

public class HeavySkill : Skill
{
    [SerializeField] private float damage = 70f;
    [SerializeField] private float range = 3f;
    [SerializeField] private float frontDot = 0.2f;
    [SerializeField] private float vulnerableBonus = 1.5f;

    private BossController boss;
    private SkillVfx vfx;

    protected override void Awake()
    {
        base.Awake();
        boss = FindFirstObjectByType<BossController>();
        vfx = GetComponent<SkillVfx>();
    }

    private void Reset()
    {
        windup = 0.7f;
        active = 0.2f;
        recover = 0.4f;
        cooldown = 13f;
    }

    protected override IEnumerator Execute()
    {
        if (Animator != null)
            Animator.PlayHeavy();

        LockMovement();

        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        FaceToward(boss != null ? boss.transform : null);

        if (windup > 0f)
        {
            Phase = SkillPhase.Windup;

            if (vfx != null)
                vfx.PlayHeavyCharge();

            yield return new WaitForSeconds(windup);
        }

        Phase = SkillPhase.Active;

        bool vulnerableHit;
        TryHit(out vulnerableHit);

        if (vfx != null)
            vfx.PlayHeavyRelease(vulnerableHit);

        if (active > 0f)
            yield return new WaitForSeconds(active);

        if (recover > 0f)
        {
            Phase = SkillPhase.Recover;
            yield return new WaitForSeconds(recover);
        }

        UnlockMovement();
    }

    private bool TryHit(out bool vulnerableHit)
    {
        vulnerableHit = false;

        if (boss == null)
            return false;

        Vector3 to = boss.transform.position - transform.position;
        to.y = 0f;

        if (to.sqrMagnitude > range * range)
            return false;

        if (to.sqrMagnitude > 0.0001f &&
            Vector3.Dot(transform.forward, to.normalized) < frontDot)
            return false;

        float amount = damage;

        if (boss.IsVulnerable)
        {
            amount *= vulnerableBonus;
            vulnerableHit = true;
        }

        boss.TakeSkillDamage(amount);
        return true;
    }
}
