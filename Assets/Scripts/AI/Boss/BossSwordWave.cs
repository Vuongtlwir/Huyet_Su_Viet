using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace BossAI.Boss
{
    public class BossSwordWave : MonoBehaviour
    {
        private const float FADE_DURATION = 0.15f;

        [SerializeField] private Material waveMaterial;
        [SerializeField] private float waveScale = 2.2f;
        [SerializeField] private float coreScale = 1.5f;
        [SerializeField] private float waveLightIntensity = 1.5f;
        [SerializeField] private float tiltAngle = 0f;

        private Vector3 direction;
        private float speed;
        private float damage;
        private float maxDistance;
        private float traveled;
        private bool initialized;
        private bool fading;
        private bool built;
        private PlayerHealth targetHealth;
        private CharacterController playerCollider;
        private BoxCollider waveBox;
        private float attackStartedAt;
        private int escapedDodgeId;

        private Transform waveVisual;
        private Transform coreVisual;
        private Light waveLight;

        private Vector3 waveBaseScale = Vector3.one;
        private Vector3 coreBaseScale = Vector3.one;

        public void Initialize(
            Vector3 moveDirection,
            float moveSpeed,
            float hitDamage,
            float travelDistance,
            PlayerHealth target,
            float attackStart)
        {
            targetHealth = target;
            playerCollider = target != null ? target.GetComponent<CharacterController>() : null;
            waveBox = GetComponent<BoxCollider>();
            attackStartedAt = attackStart;
            escapedDodgeId = 0;
            direction = moveDirection.normalized;
            speed = moveSpeed;
            damage = hitDamage;
            maxDistance = travelDistance;
            traveled = 0f;
            initialized = true;

            if (!built)
            {
                built = true;
                BuildVisuals();
            }
        }

        private void BuildVisuals()
        {
            Material crescent = waveMaterial != null ? waveMaterial : BossVfx.Crescent;

            if (crescent == null)
                return;

            Quaternion visualRotation = Quaternion.Euler(90f, 0f, tiltAngle);

            GameObject wave = BossVfx.Quad(
                transform,
                new Vector3(0f, 0f, 0f),
                visualRotation,
                new Vector3(waveScale, waveScale, 1f),
                BossVfx.Violet,
                crescent);

            if (wave != null)
            {
                waveVisual = wave.transform;
                waveBaseScale = wave.transform.localScale;
            }

            GameObject core = BossVfx.Quad(
                transform,
                new Vector3(0f, 0f, 0.05f),
                visualRotation,
                new Vector3(coreScale, coreScale, 1f),
                BossVfx.Core,
                crescent);

            if (core != null)
            {
                coreVisual = core.transform;
                coreBaseScale = core.transform.localScale;
            }

            BuildTrail();
            BuildLight();
        }

        private void BuildTrail()
        {
            if (BossVfx.Additive == null)
                return;

            GameObject go = new GameObject("WaveTrail");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.minVertexDistance = 0.1f;
            trail.startWidth = 0.6f;
            trail.endWidth = 0f;

            Color start = BossVfx.Violet;
            start.a = 0.75f;
            Color end = BossVfx.Violet;
            end.a = 0f;

            trail.startColor = start;
            trail.endColor = end;
            trail.sharedMaterial = BossVfx.Additive;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.Clear();
            trail.emitting = true;
        }

        private void BuildLight()
        {
            GameObject go = new GameObject("WaveLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.4f);

            waveLight = go.AddComponent<Light>();
            waveLight.type = LightType.Point;
            waveLight.color = BossVfx.Violet;
            waveLight.range = 3f;
            waveLight.intensity = waveLightIntensity;
            waveLight.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (!initialized || fading)
                return;

            float step = speed * Time.deltaTime;

            transform.position += direction * step;
            traveled += step;
            CheckSpatialDodge();

            if (traveled >= maxDistance)
                BeginFade();
        }

        private bool OverlapsPlayerAt(Vector3 position)
        {
            return Physics.ComputePenetration(waveBox, transform.position, transform.rotation,
                playerCollider, position, playerCollider.transform.rotation, out _, out _);
        }

        private void CheckSpatialDodge()
        {
            if (targetHealth == null || playerCollider == null || waveBox == null || damage <= 0f ||
                !targetHealth.HasDodgeSince(attackStartedAt))
                return;

            Vector3 current = playerCollider.transform.position;
            if (OverlapsPlayerAt(current) || OverlapsPlayerAt(targetHealth.DodgePosition))
            {
                escapedDodgeId = 0;
                return;
            }

            if (OverlapsPlayerAt(targetHealth.DodgeOrigin))
                escapedDodgeId = targetHealth.DodgeId;

            if (escapedDodgeId == 0)
                return;

            float clearance = waveBox.bounds.extents.magnitude + playerCollider.bounds.extents.magnitude;
            if (traveled >= maxDistance || Vector3.Dot(transform.position - current, direction) > clearance)
            {
                targetHealth.ConfirmSpatialDodge(escapedDodgeId);
                escapedDodgeId = 0;
                targetHealth = null;
            }
        }

        private void BeginFade()
        {
            if (fading)
                return;

            fading = true;

            Collider waveCollider = GetComponent<Collider>();

            if (waveCollider != null)
                waveCollider.enabled = false;

            TrailRenderer trail = GetComponentInChildren<TrailRenderer>();

            if (trail != null)
                trail.emitting = false;

            StartCoroutine(FadeRoutine());
        }

        private IEnumerator FadeRoutine()
        {
            float elapsed = 0f;

            while (elapsed < FADE_DURATION)
            {
                elapsed += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(elapsed / FADE_DURATION);

                if (waveVisual != null)
                    waveVisual.localScale = waveBaseScale * k;

                if (coreVisual != null)
                    coreVisual.localScale = coreBaseScale * k;

                if (waveLight != null)
                    waveLight.intensity = waveLightIntensity * k;

                yield return null;
            }

            Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player") || fading)
                return;

            PlayerHealth health = other.GetComponent<PlayerHealth>();

            if (health == null)
                health = other.GetComponentInParent<PlayerHealth>();

            if (health != null)
                health.TakeBossDamage(damage, DamageKind.Projectile);

            BossVfx.Burst(
                transform.position + Vector3.up,
                BossVfx.Core,
                14,
                0.22f,
                3f,
                0.25f,
                0.35f,
                false);

            Destroy(gameObject);
        }
    }
}
