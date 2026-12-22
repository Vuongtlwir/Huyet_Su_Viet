using System.Collections;
using BossAI.Boss;
using UnityEngine;
using UnityEngine.InputSystem;

public class DashSkill : Skill
{
    [SerializeField] private float distance = 6f;
    [SerializeField] private float iframeTime = 0.2f;
    [SerializeField] private float slashDamage = 15f;
    [SerializeField] private float slashRange = 1.5f;
    [SerializeField] private float slashFrontDot = 0.3f;

    private BossController boss;
    private Transform cam;
    private SkillVfx vfx;

    protected override void Awake()
    {
        base.Awake();
        boss = FindFirstObjectByType<BossController>();
        cam = Camera.main != null ? Camera.main.transform : null;
        vfx = GetComponent<SkillVfx>();
    }

    protected override IEnumerator Execute()
    {
        if (Animator != null)
            Animator.PlayDash();

        Vector3 dir = ReadInputDirection();

        if (dir.sqrMagnitude < 0.0001f && Cc != null)
        {
            dir = Cc.velocity;
            dir.y = 0f;
        }

        if (dir.sqrMagnitude < 0.0001f)
            dir = transform.forward;

        dir.Normalize();

        LockMovement();
        Phase = SkillPhase.Active;

        if (Health != null)
            Health.SetInvulnerable(iframeTime, fromDash: true);

        if (vfx != null)
            vfx.PlayDashTrail();

        if (Cc != null)
            yield return MoveDash(dir);
        else
        {
            transform.position += dir * distance;
            yield return new WaitForSeconds(active);
        }

        if (vfx != null)
            vfx.StopDashTrail();

        Phase = SkillPhase.Recover;

        if (recover > 0f)
            yield return new WaitForSeconds(recover);

        UnlockMovement();

        bool hit = TrySlash();

        if (vfx != null)
            vfx.PlayDashSlash(hit);
    }

    private Vector3 ReadInputDirection()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return Vector3.zero;

        float x = 0f;
        float y = 0f;

        if (keyboard.dKey.isPressed)
            x += 1f;

        if (keyboard.aKey.isPressed)
            x -= 1f;

        if (keyboard.wKey.isPressed)
            y += 1f;

        if (keyboard.sKey.isPressed)
            y -= 1f;

        if (Mathf.Abs(x) < 0.01f && Mathf.Abs(y) < 0.01f)
            return Vector3.zero;

        if (cam == null)
            return new Vector3(x, 0f, y);

        Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up);

        return forward.normalized * y + right.normalized * x;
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

    private bool TrySlash()
    {
        if (boss == null)
            boss = FindFirstObjectByType<BossController>();

        if (boss == null)
            return false;

        Vector3 to = boss.transform.position - transform.position;
        to.y = 0f;

        if (to.sqrMagnitude > slashRange * slashRange)
            return false;

        if (to.sqrMagnitude > 0.0001f &&
            Vector3.Dot(transform.forward, to.normalized) < slashFrontDot)
            return false;

        boss.TakeSkillDamage(slashDamage);
        return true;
    }
}
