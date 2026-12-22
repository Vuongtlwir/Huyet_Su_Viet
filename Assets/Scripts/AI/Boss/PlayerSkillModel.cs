using System;

namespace BossAI.Boss
{
    public enum BossTier { Normal, Easy, Hard }

    public static class BossDifficulty
    {
        public const float NORMAL_MIN = 0.40f;
        public const float HARD_MIN = 0.70f;

        public static BossTier ForNextFight(float? sessionScore)
        {
            if (sessionScore < NORMAL_MIN)
                return BossTier.Easy;
            if (sessionScore >= HARD_MIN)
                return BossTier.Hard;
            return BossTier.Normal;
        }
    }

    public class PlayerSkillModel
    {
        public const float WEIGHT_HIT = 0.20f;
        public const float WEIGHT_PROGRESS = 0.25f;
        public const float WEIGHT_DODGE = 0.15f;
        public const float WEIGHT_SKILL = 0.15f;
        public const float WEIGHT_REACTIVE = 0.25f;
        public const float WEIGHT_SUM =
            WEIGHT_HIT + WEIGHT_PROGRESS +
            WEIGHT_DODGE + WEIGHT_SKILL + WEIGHT_REACTIVE;

        public const float DEFAULT_ALPHA = 0.35f;
        public const float REACTIVE_RATE_TARGET = 0.270181f;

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

        private static float SuccessRatio(int successes, int attempts)
        {
            return attempts > 0 ? Clamp01((float)successes / attempts) : 0f;
        }

        private static float NormalizeRate(int count, float duration, float halfScoreRate)
        {
            if (duration <= 0f || count <= 0)
                return 0f;

            float rate = count / duration;
            return rate / (rate + halfScoreRate);
        }

        public static float ComputeRoundScore(RoundStats round)
        {
            float hit = SuccessRatio(round.attackHits, round.attackAttempts);

            float progress = round.victory
                ? 1f
                : Clamp01(round.bossHpLostRatio);

            float dodge = SuccessRatio(round.successfulDodges, round.dodges);
            float skill = SuccessRatio(round.effectiveSkills, round.skillUses);
            int reactiveCount = round.parrySuccesses + round.vulnerableHits;
            float reactive = NormalizeRate(reactiveCount, round.duration, REACTIVE_RATE_TARGET);

            float weighted =
                WEIGHT_HIT * hit +
                WEIGHT_PROGRESS * progress +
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
            if (!round.engaged)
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
