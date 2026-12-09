using System.Collections;
using BossAI.Boss;
using UnityEngine;

public class DashSkill : Skill
{
    [SerializeField] private float distance = 6f;
    [SerializeField] private float iframeTime = 0.15f;
    [SerializeField] private float slashDamage = 10.5f;
    [SerializeField] private float slashRange = 3f;
    [SerializeField] private float slashFrontDot = 0.3f;

    private BossController boss;

    protected override void Awake()
    {
        base.Awake();
        boss = FindFirstObjectByType<BossController>();
    }

    protected override IEnumerator Execute()
    {
        Vector3 dir = Cc != null ? Cc.velocity : Vector3.zero;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            dir = transform.forward;

        dir.Normalize();

        if (Health != null)
            Health.SetInvulnerable(iframeTime);

        if (Controller != null)
            Controller.enabled = false;

        if (Cc != null)
            yield return MoveDash(dir);
        else
        {
            transform.position += dir * distance;
            yield return new WaitForSeconds(active);
        }

        if (recover > 0f)
            yield return new WaitForSeconds(recover);

        if (Controller != null && (Health == null || !Health.IsDead))
            Controller.enabled = true;

        TrySlash();
    }

    private IEnumerator MoveDash(Vector3 dir)
    {
        float duration = Mathf.Max(0.01f, active);
        float speed = distance / duration;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float step = speed * Time.deltaTime;
            Cc.Move(dir * step);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void TrySlash()
    {
        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        if (boss == null)
            return;

        Vector3 to = boss.transform.position - transform.position;
        to.y = 0f;

        if (to.sqrMagnitude > slashRange * slashRange)
            return;

        if (to.sqrMagnitude > 0.0001f &&
            Vector3.Dot(transform.forward, to.normalized) < slashFrontDot)
            return;

        boss.TakeDamage(slashDamage);
    }
}
