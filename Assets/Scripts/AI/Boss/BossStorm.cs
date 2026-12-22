using UnityEngine;

namespace BossAI.Boss
{
    public class BossStorm : MonoBehaviour
    {
        private BossContext context;
        private Transform target;
        private PlayerHealth targetHealth;
        private CharacterController targetController;

        private int volleys;
        private int bolts;
        private float telegraph;
        private float telegraphStartedAt;
        private float boltRadius;
        private float damagePercent;
        private float damageFlat;
        private float predictTime;
        private float lateralSpread;

        private Vector3[] boltPositions;
        private GameObject[] telegraphs;
        private CameraController cameraController;
        private int volleyIndex;
        private float timer;
        private bool initialized;

        public void Initialize(
            BossContext ctx,
            Transform playerTarget,
            int volleyCount,
            int boltCount,
            float telegraphTime,
            float boltHitRadius,
            float damageFraction,
            float flatDamage,
            float predictionTime,
            float spread)
        {
            context = ctx;
            target = playerTarget;
            targetHealth = playerTarget != null
                ? playerTarget.GetComponent<PlayerHealth>()
                : null;
            targetController = playerTarget != null
                ? playerTarget.GetComponent<CharacterController>()
                : null;

            volleys = Mathf.Max(1, volleyCount);
            bolts = Mathf.Max(1, boltCount);
            telegraph = Mathf.Max(0.01f, telegraphTime);
            boltRadius = Mathf.Max(0.01f, boltHitRadius);
            damagePercent = Mathf.Clamp01(damageFraction);
            damageFlat = Mathf.Max(0f, flatDamage);
            predictTime = Mathf.Max(0f, predictionTime);
            lateralSpread = Mathf.Max(0f, spread);

            boltPositions = new Vector3[bolts];
            volleyIndex = 0;
            timer = telegraph;
            initialized = true;

            cameraController = FindFirstObjectByType<CameraController>();

            PlayCastAura();
            LockBolts();
        }

        private void PlayCastAura()
        {
            if (context == null)
                return;

            Vector3 feet = context.bossTransform.position;
            Vector3 ground = feet;
            ground.y = 0.05f;

            BossVfx.Ring(ground, 1.2f, 0.1f, BossVfx.Violet, 0.35f, telegraph);
            BossVfx.Burst(feet + Vector3.up * 0.2f, BossVfx.Violet, 24, 0.25f, 1.2f, telegraph, 0.9f, true);
            BossVfx.Flash(feet + Vector3.up * 1.5f, BossVfx.Violet, 2.5f, 5f, telegraph * 0.8f);
        }

        private void Update()
        {
            if (!initialized)
                return;

            timer -= Time.deltaTime;

            if (timer > 0f)
                return;

            Strike();

            volleyIndex++;

            if (volleyIndex >= volleys)
            {
                Finish();
                return;
            }

            LockBolts();
            timer = telegraph;
        }

        private void LockBolts()
        {
            Vector3 position = target != null
                ? target.position
                : transform.position;

            Vector3 velocity = targetController != null
                ? targetController.velocity
                : Vector3.zero;

            velocity.y = 0f;

            boltPositions[0] = position;

            if (bolts <= 1)
            {
                ShowTelegraphs();
                return;
            }

            Vector3 predicted = position + velocity * predictTime;

            Vector3 forward = velocity.sqrMagnitude > 0.0001f
                ? velocity.normalized
                : Vector3.forward;

            Vector3 side =
                Vector3.Cross(Vector3.up, forward) * lateralSpread;

            boltPositions[1] = predicted + side;

            if (bolts > 2)
                boltPositions[2] = predicted - side;

            for (int i = 3; i < bolts; i++)
                boltPositions[i] = predicted;

            ShowTelegraphs();
        }

        private void ShowTelegraphs()
        {
            telegraphStartedAt = Time.time;
            ClearTelegraphs();

            if (BossVfx.Additive == null)
                return;

            telegraphs = new GameObject[boltPositions.Length];

            Color discColor = new Color(BossVfx.Violet.r, BossVfx.Violet.g, BossVfx.Violet.b, 0.14f);
            Color ringColor = new Color(BossVfx.Violet.r, BossVfx.Violet.g, BossVfx.Violet.b, 0.5f);
            Color fillColor = new Color(BossVfx.Crimson.r, BossVfx.Crimson.g, BossVfx.Crimson.b, 0.35f);

            float hold = telegraph * 0.85f;
            float fade = telegraph * 0.15f;

            for (int i = 0; i < boltPositions.Length; i++)
            {
                Vector3 ground = boltPositions[i];
                ground.y = 0.05f;

                GameObject root = new GameObject("BossTelegraph");
                root.transform.SetParent(transform, false);
                root.transform.position = ground;

                telegraphs[i] = root;

                GameObject disc = BossVfx.Quad(
                    root.transform,
                    Vector3.zero,
                    Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(boltRadius * 2f, boltRadius * 2f, 1f),
                    discColor,
                    null);

                if (disc != null)
                {
                    BossVfxFade.Attach(
                        disc,
                        disc.GetComponent<Renderer>(),
                        null,
                        null,
                        discColor,
                        hold,
                        fade,
                        1f,
                        1f,
                        true,
                        true);
                }

                GameObject ring = BossVfx.Circle(root.transform, Vector3.zero, boltRadius, 0.09f, ringColor);

                if (ring != null)
                {
                    BossVfxFade.Attach(
                        ring,
                        null,
                        ring.GetComponent<LineRenderer>(),
                        null,
                        ringColor,
                        hold,
                        fade,
                        1f,
                        1.03f,
                        true,
                        true);
                }

                GameObject fill = BossVfx.Circle(root.transform, Vector3.zero, boltRadius, 0.06f, fillColor);

                if (fill != null)
                {
                    BossVfxFade.Attach(
                        fill,
                        null,
                        fill.GetComponent<LineRenderer>(),
                        null,
                        fillColor,
                        telegraph,
                        0.05f,
                        1f,
                        0.06f,
                        false,
                        true);
                }
            }
        }

        private void ClearTelegraphs()
        {
            if (telegraphs == null)
                return;

            for (int i = 0; i < telegraphs.Length; i++)
            {
                if (telegraphs[i] != null)
                    Destroy(telegraphs[i]);
            }

            telegraphs = null;
        }

        private void PlayStrikeVfx()
        {
            for (int i = 0; i < boltPositions.Length; i++)
            {
                Vector3 ground = boltPositions[i];
                ground.y = 0.05f;

                BossVfx.Bolt(ground, 9f, 0.5f, BossVfx.Violet, 0.22f);
                BossVfx.Bolt(ground, 9f, 0.2f, BossVfx.Core, 0.18f);
                BossVfx.Ring(ground, boltRadius, 0.12f, BossVfx.Crimson, 1.6f, 0.22f);
                BossVfx.Burst(ground + Vector3.up * 0.3f, BossVfx.Violet, 18, 0.22f, 3.5f, 0.3f, 0.4f, false);
                BossVfx.Flash(ground + Vector3.up * 1.5f, BossVfx.Violet, 2.5f, 5f, 0.15f);
            }

            if (cameraController != null)
                cameraController.Shake(0.15f, 0.12f);
        }

        private void Strike()
        {
            PlayStrikeVfx();
            ClearTelegraphs();

            if (targetHealth == null || target == null)
                return;

            float amount = damageFlat + targetHealth.CurrentHp * damagePercent;
            if (InsideStrike(target.position))
                targetHealth.TakeBossDamage(amount, DamageKind.Area);
            else if (amount > 0f && targetHealth.HasDodgeSince(telegraphStartedAt) &&
                     InsideStrike(targetHealth.DodgeOrigin) && !InsideStrike(targetHealth.DodgePosition))
                targetHealth.ConfirmSpatialDodge(targetHealth.DodgeId);
        }

        private bool InsideStrike(Vector3 position)
        {
            for (int i = 0; i < boltPositions.Length; i++)
            {
                Vector3 offset = boltPositions[i] - position;
                offset.y = 0f;
                if (offset.sqrMagnitude <= boltRadius * boltRadius)
                    return true;
            }
            return false;
        }

        private void Finish()
        {
            if (context != null)
            {
                context.hasActiveStorm = false;
                context.activeStorm = null;
            }

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            ClearTelegraphs();
        }
    }
}
