public enum CharacterClass
{
    Melee,
    Ranged
}

public struct ClassStats
{
    public float MaxHp;
    public float MoveSpeed;
    public float SprintSpeed;

    public float WeaponWindup;
    public float WeaponActive;
    public float WeaponRecover;
    public float WeaponCooldown;
    public float WeaponRange;
    public float WeaponDamage;
}

public static class CharacterClassTable
{
    public static readonly ClassStats Melee = new ClassStats
    {
        MaxHp = BalanceConfig.Melee.MaxHp,
        MoveSpeed = BalanceConfig.Melee.MoveSpeed,
        SprintSpeed = BalanceConfig.Melee.SprintSpeed,
        WeaponWindup = BalanceConfig.Melee.Windup,
        WeaponActive = BalanceConfig.Melee.Active,
        WeaponRecover = BalanceConfig.Melee.Recover,
        WeaponCooldown = BalanceConfig.Melee.Cooldown,
        WeaponRange = BalanceConfig.Melee.Range,
        WeaponDamage = BalanceConfig.Melee.Damage
    };

    public static readonly ClassStats Ranged = new ClassStats
    {
        MaxHp = BalanceConfig.Ranged.MaxHp,
        MoveSpeed = BalanceConfig.Ranged.MoveSpeed,
        SprintSpeed = BalanceConfig.Ranged.SprintSpeed,
        WeaponWindup = BalanceConfig.Ranged.Windup,
        WeaponActive = BalanceConfig.Ranged.Active,
        WeaponRecover = BalanceConfig.Ranged.Recover,
        WeaponCooldown = BalanceConfig.Ranged.Cooldown,
        WeaponRange = BalanceConfig.Ranged.Range,
        WeaponDamage = BalanceConfig.Ranged.Damage
    };

    public static ClassStats Get(CharacterClass characterClass)
    {
        return characterClass == CharacterClass.Ranged ? Ranged : Melee;
    }
}
