public static class BalanceConfig
{
    public static class Player
    {
        public const float MaxStamina = 100f;
        public const float StaminaDrainPerSecond = 20f;
        public const float StaminaRegenPerSecond = 12f;
        public const float TurnSpeed = 10f;
        public const float Gravity = -9.81f;

        public const float DodgeDistance = 3f;
        public const float DodgeDuration = 0.2f;
        public const float DodgeStaminaCost = 25f;
        public const float DodgeInvulnerable = 0.2f;
        public const float DodgeRegenDelay = 0.5f;
    }

    public static class Melee
    {
        public const float MaxHp = 100f;
        public const float MoveSpeed = 2.0f;
        public const float SprintSpeed = 4.0f;

        public const float Windup = 0.45f;
        public const float Active = 0.15f;
        public const float Recover = 0.3f;
        public const float Cooldown = 0.4f;
        public const float Range = 2f;
        public const float Damage = 25f;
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
