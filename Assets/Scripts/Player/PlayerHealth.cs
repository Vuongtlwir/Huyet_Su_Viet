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
    private float invulnerableUntil;
    private float parryOpenUntil;
    private Action parrySuccess;

    public CharacterClass Class => characterClass;
    public float MaxHp => maxHp;
    public float CurrentHp { get; private set; }
    public float NormalizedHp =>
        maxHp > 0f ? CurrentHp / maxHp : 0f;
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public bool IsParrying =>
        parrySuccess != null && Time.time < parryOpenUntil;

    public void SetInvulnerable(float duration)
    {
        if (duration <= 0f)
            return;

        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);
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
        TakeDamage(amount, DamageKind.Area);
    }

    public void TakeDamage(float amount, DamageKind kind)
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
            return;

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
