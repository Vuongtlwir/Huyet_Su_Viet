using System;
using BossAI.Core;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private CharacterClass characterClass = CharacterClass.Melee;
    [SerializeField] private PlayerAnimator playerAnimator;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat playerCombat;

    private float maxHp;
    private float dodgeUntil;
    private float dodgeStartedAt;
    public int DodgeId { get; private set; }
    public Vector3 DodgeOrigin { get; private set; }
    public Vector3 DodgePosition { get; private set; }

    public bool HasDodgeSince(float attackStart)
    {
        return !IsDead && DodgeId != 0 && dodgeStartedAt >= attackStart && DodgePosition != DodgeOrigin;
    }

    public void TrackDodgePosition()
    {
        DodgePosition = transform.position;
    }

    public void ConfirmSpatialDodge(int id)
    {
        if (!IsDead && id != 0 && id == DodgeId)
            EventBus.Publish(new DodgeSuccessEvent { spatial = true });
    }
    private float dashUntil;
    private float parryOpenUntil;
    private Action parrySuccess;

    public CharacterClass Class => characterClass;
    public float MaxHp => maxHp;
    public float CurrentHp { get; private set; }
    public float NormalizedHp =>
        maxHp > 0f ? CurrentHp / maxHp : 0f;
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < dodgeUntil || Time.time < dashUntil;
    public bool IsParrying =>
        parrySuccess != null && Time.time < parryOpenUntil;

    public void SetInvulnerable(float duration, bool fromDash = false)
    {
        if (duration <= 0f)
            return;

        if (fromDash)
            dashUntil = Mathf.Max(dashUntil, Time.time + duration);
        else
        {
            DodgeId++;
            dodgeStartedAt = Time.time;
            DodgeOrigin = DodgePosition = transform.position;
            dodgeUntil = Mathf.Max(dodgeUntil, Time.time + duration);
        }
    }

    public void OpenParryWindow(float duration, Action onSuccess)
    {
        if (duration <= 0f || onSuccess == null)
            return;

        parryOpenUntil = Time.time + duration;
        parrySuccess = onSuccess;
    }

    public void CloseParryWindow()
    {
        parryOpenUntil = 0f;
        parrySuccess = null;
    }

    private void Awake()
    {
        maxHp = CharacterClassTable.Get(characterClass).MaxHp;
        CurrentHp = maxHp;

        if (playerAnimator == null)
            playerAnimator = GetComponent<PlayerAnimator>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (playerCombat == null)
            playerCombat = GetComponent<PlayerCombat>();
    }

    public void TakeDamage(float amount)
    {
        ApplyDamage(amount, DamageKind.Area, false);
    }

    public void TakeBossDamage(float amount, DamageKind kind)
    {
        ApplyDamage(amount, kind, true);
    }

    private void ApplyDamage(float amount, DamageKind kind, bool fromBoss)
    {
        if (amount <= 0f || IsDead)
            return;

        if (kind == DamageKind.Melee && IsParrying)
        {
            Action onSuccess = parrySuccess;
            CloseParryWindow();
            EventBus.Publish(new ParrySuccessEvent { time = Time.time });
            onSuccess();
            return;
        }

        if (IsInvulnerable)
        {
            if (fromBoss && Time.time < dashUntil)
                EventBus.Publish(new EffectiveSkillEvent());
            else if (fromBoss)
                EventBus.Publish(new DodgeSuccessEvent());
            return;
        }

        CurrentHp -= amount;

        EventBus.Publish(new PlayerDamagedEvent { time = Time.time });

        if (CurrentHp <= 0f)
        {
            CurrentHp = 0f;
            Die();
        }
    }

    public void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        CurrentHp = 0f;
        CloseParryWindow();

        if (playerCombat != null)
            playerCombat.enabled = false;

        if (playerController != null)
            playerController.enabled = false;

        SkillManager skillManager = GetComponent<SkillManager>();

        if (skillManager != null)
            skillManager.enabled = false;

        Skill[] skills = GetComponents<Skill>();

        for (int i = 0; i < skills.Length; i++)
            skills[i].Cancel();

        if (playerAnimator != null)
            playerAnimator.PlayDeath();
    }

    [ContextMenu("Test Damage 100")]
    private void TestDamage()
    {
        TakeDamage(100f);
    }
}
