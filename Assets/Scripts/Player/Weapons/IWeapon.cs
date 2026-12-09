public interface IWeapon
{
    float Windup { get; }
    float Active { get; }
    float Recover { get; }
    float Cooldown { get; }
    float Range { get; }
    float Damage { get; }
    bool IsReady { get; }

    void StartAttack();
}
