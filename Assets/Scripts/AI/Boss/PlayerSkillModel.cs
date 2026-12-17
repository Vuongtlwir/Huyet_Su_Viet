using System;

namespace BossAI.Boss
{
    public class PlayerSkillModel
    {
        public const float WEIGHT_HIT = 0.20f;
        public const float WEIGHT_PROGRESS = 0.20f;
        public const float WEIGHT_ALIVE = 0.15f;
        public const float WEIGHT_DODGE = 0.10f;
        public const float WEIGHT_SKILL = 0.10f;
        public const float WEIGHT_REACTIVE = 0.25f;
        public const float WEIGHT_SUM =
            WEIGHT_HIT + WEIGHT_PROGRESS + WEIGHT_ALIVE +
            WEIGHT_DODGE + WEIGHT_SKILL + WEIGHT_REACTIVE;

        public const float DEFAULT_ALPHA = 0.3f;
        public const float DODGE_RATE_TARGET = 0.3f;
        public const float SKILL_RATE_TARGET = 0.12f;
        public const float REACTIVE_RATE_TARGET = 0.15f;

        public const float SPEED_TARGET_SECONDS = 75f;
        public const float SPEED_BONUS_WEIGHT = 0.10f;

        public const float CAP_DIED_PHASE1 = 0.4f;
        public const float CAP_DIED_PHASE2 = 0.7f;
        public const float CAP_DIED_PHASE3 = 0.75f;

        private readonly float alpha;

        public float Alpha => alpha;
        public float Score { get; private set; }
        public float LastRoundScore { get; private set; }
        public bool HasScore { get; private set; }
        public int RoundsProcessed { get; private set; }
        public int SkippedRounds { get; private set; }
        public bool LastUsedUltimate { get; private set; }

        public PlayerSkillModel(float alpha = DEFAULT_ALPHA)
        {
            if (alpha <= 0f || alpha > 1f)
                throw new ArgumentOutOfRangeException(nameof(alpha));

            this.alpha = alpha;
        }

        public static float ComputeRoundScore(RoundStats round)
        {
            float hit = round.attackAttempts > 0
                ? Clamp01((float)round.attackHits / round.attackAttempts)
                : 0f;

            float progress = round.victory
                ? 1f
                : Clamp01(round.bossHpLostRatio);

            float alive = round.victory ? 1f : 0f;

            float combatTime = round.combatTime > 0f ? round.combatTime : 0f;

            float dodge = combatTime > 0f
                ? Clamp01((round.dodges / combatTime) / DODGE_RATE_TARGET)
                : 0f;

            float skill = combatTime > 0f
                ? Clamp01((round.skillUses / combatTime) / SKILL_RATE_TARGET)
                : 0f;

            int reactiveCount = round.parrySuccesses + round.vulnerableHits;
            float reactive = combatTime > 0f
                ? Clamp01((reactiveCount / combatTime) / REACTIVE_RATE_TARGET)
                : 0f;

            float weighted =
                WEIGHT_HIT * hit +
                WEIGHT_PROGRESS * progress +
                WEIGHT_ALIVE * alive +
                WEIGHT_DODGE * dodge +
                WEIGHT_SKILL * skill +
                WEIGHT_REACTIVE * reactive;

            float score = Clamp01(weighted / WEIGHT_SUM);

            if (round.victory)
            {
                float speed = Clamp01(
                    (SPEED_TARGET_SECONDS - round.duration) / SPEED_TARGET_SECONDS);

                return Clamp01(score + SPEED_BONUS_WEIGHT * speed);
            }

            float cap = GetDeathCap(round.maxPhase);

            return score > cap ? cap : score;
        }

        public float Update(RoundStats round)
        {
            if (round.stalled || !round.engaged)
            {
                SkippedRounds++;
                return Score;
            }

            float x = ComputeRoundScore(round);

            LastRoundScore = x;
            LastUsedUltimate = round.usedUltimate;

            if (!HasScore)
            {
                Score = x;
                HasScore = true;
            }
            else
            {
                Score = alpha * x + (1f - alpha) * Score;
            }

            RoundsProcessed++;
            return Score;
        }

        public void Reset()
        {
            Score = 0f;
            LastRoundScore = 0f;
            HasScore = false;
            RoundsProcessed = 0;
            SkippedRounds = 0;
            LastUsedUltimate = false;
        }

        private static float GetDeathCap(int maxPhase)
        {
            if (maxPhase >= 3)
                return CAP_DIED_PHASE3;

            if (maxPhase == 2)
                return CAP_DIED_PHASE2;

            return CAP_DIED_PHASE1;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
                return 0f;

            if (value > 1f)
                return 1f;

            return value;
        }
    }
}
