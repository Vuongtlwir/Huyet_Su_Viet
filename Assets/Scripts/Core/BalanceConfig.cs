public static class BalanceConfig
{
    public static class Player
    {
        public const float MaxStamina = 100f;
        public const float StaminaDrainPerSecond = 20f;
        public const float StaminaRegenPerSecond = 15f;
        public const float TurnSpeed = 10f;
        public const float Gravity = -9.81f;

        public const float DodgeDistance = 3f;
        public const float DodgeDuration = 0.2f;
        public const float DodgeStaminaCost = 20f;
        public const float DodgeInvulnerable = 0.2f;
    }

    public static class Melee
    {
        public const float MaxHp = 100f;
        public const float MoveSpeed = 3.0f;
        public const float SprintSpeed = 6.0f;

        public const float Windup = 0.45f;
        public const float Active = 0.15f;
        public const float Recover = 0.3f;
        public const float Cooldown = 0.6f;
        public const float Range = 2.5f;
        public const float Damage = 15f;
    }

    public static class Ranged
    {
        public const float MaxHp = 90f;
        public const float MoveSpeed = 1.3f;
        public const float SprintSpeed = 2.6f;

        public const float Windup = 0.3f;
        public const float Active = 0.1f;
        public const float Recover = 0.2f;
        public const float Cooldown = 0.8f;
        public const float Range = 20f;
        public const float Damage = 10f;
    }
}
