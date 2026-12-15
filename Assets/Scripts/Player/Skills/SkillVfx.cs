using System.Collections;
using UnityEngine;

public class SkillVfx : MonoBehaviour
{
    private static readonly int BASE_COLOR = Shader.PropertyToID("_BaseColor");
    private static readonly Color HEAVY_NORMAL = new Color(1f, 0.55f, 0.15f);
    private static readonly Color HEAVY_VULNERABLE = new Color(1f, 0.85f, 0.2f);

    [Header("Dash Q")]
    [SerializeField] private ParticleSystem dashDust;
    [SerializeField] private TrailRenderer dashTrail;
    [SerializeField] private ParticleSystem dashHit;
    [SerializeField] private Transform dashArc;
    [SerializeField] private float dashArcDuration = 0.12f;

    [Header("Parry E")]
    [SerializeField] private GameObject parryShield;
    [SerializeField] private ParticleSystem parrySuccess;
    [SerializeField] private ParticleSystem parryFail;
    [SerializeField] private Light parryLight;
    [SerializeField] private float parryLightIntensity = 3f;
    [SerializeField] private float parryLightDuration = 0.15f;

    [Header("Heavy R")]
    [SerializeField] private ParticleSystem heavyCharge;
    [SerializeField] private ParticleSystem heavyBurst;
    [SerializeField] private Transform heavyArc;
    [SerializeField] private Renderer heavyArcRenderer;
    [SerializeField] private Transform heavyRing;
    [SerializeField] private Light weaponLight;
    [SerializeField] private float weaponLightIntensity = 2f;
    [SerializeField] private float weaponLightDuration = 0.2f;
    [SerializeField] private float heavyArcDuration = 0.2f;
    [SerializeField] private float heavyRingGrow = 3f;

    [Header("Camera")]
    [SerializeField] private CameraController cameraController;
    [SerializeField] private float shakeMagnitude = 0.15f;
    [SerializeField] private float shakeDuration = 0.15f;

    [Header("Sword Anchor")]
    [SerializeField] private Transform swordAnchor;
    [SerializeField] private string swordBoneName = "hand_r";

    private MaterialPropertyBlock propertyBlock;
    private Coroutine dashArcRoutine;
    private Coroutine parryLightRoutine;
    private Coroutine heavyArcRoutine;
    private Coroutine heavyRingRoutine;
    private Coroutine weaponLightRoutine;

    private Vector3 dashArcBaseScale = Vector3.one;
    private Vector3 heavyArcBaseScale = Vector3.one;
    private Vector3 heavyRingBaseScale = Vector3.one;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (dashArc != null)
            dashArcBaseScale = dashArc.localScale;

        if (heavyArc != null)
            heavyArcBaseScale = heavyArc.localScale;

        if (heavyRing != null)
            heavyRingBaseScale = heavyRing.localScale;

        if (cameraController == null)
            cameraController = FindFirstObjectByType<CameraController>();

        AttachToSwordBone();
    }

    private void AttachToSwordBone()
    {
        Transform anchor = swordAnchor;

        if (anchor == null && !string.IsNullOrEmpty(swordBoneName))
            anchor = FindBone(swordBoneName);

        if (anchor == null)
            return;

        Attach(dashTrail != null ? dashTrail.transform : null, anchor);
        Attach(parryLight != null ? parryLight.transform : null, anchor);
        Attach(weaponLight != null ? weaponLight.transform : null, anchor);
    }

    private Transform FindBone(string boneName)
    {
        Transform[] all = GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == boneName)
                return all[i];
        }

        return null;
    }

    private static void Attach(Transform target, Transform anchor)
    {
        if (target == null || anchor == null || target.parent == anchor)
            return;

        target.SetParent(anchor, false);
    }

    public void PlayDashTrail()
    {
        Emit(dashDust);

        if (dashTrail == null)
            return;

        dashTrail.Clear();
        dashTrail.emitting = true;
    }

    public void StopDashTrail()
    {
        if (dashTrail != null)
            dashTrail.emitting = false;
    }

    public void PlayDashSlash(bool hit)
    {
        PlayArc(dashArc, dashArcDuration, dashArcBaseScale, ref dashArcRoutine, null);

        if (hit)
            Emit(dashHit);
    }

    public void PlayGuard(bool active)
    {
        if (parryShield != null)
            parryShield.SetActive(active);
    }

    public void PlayParrySuccess()
    {
        Emit(parrySuccess);
        FlashLight(parryLight, parryLightIntensity, parryLightDuration, Color.white, ref parryLightRoutine);
        Shake();
    }

    public void PlayParryFail()
    {
        Emit(parryFail);
    }

    public void PlayHeavyCharge()
    {
        Emit(heavyCharge);
    }

    public void PlayHeavyRelease(bool strong)
    {
        Color tint = strong ? HEAVY_VULNERABLE : HEAVY_NORMAL;

        Emit(heavyBurst, tint);
        Tint(heavyArcRenderer, tint);
        FlashLight(weaponLight, weaponLightIntensity, weaponLightDuration, tint, ref weaponLightRoutine);
        PlayArc(heavyArc, heavyArcDuration, heavyArcBaseScale, ref heavyArcRoutine, tint);
        PlayRing(heavyRing, heavyRingGrow, heavyArcDuration, heavyRingBaseScale);
    }

    private void Emit(ParticleSystem ps, Color? tint = null)
    {
        if (ps == null)
            return;

        if (tint.HasValue)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = tint.Value;
        }

        ps.Play();
    }

    private void Tint(Renderer renderer, Color color)
    {
        if (renderer == null || propertyBlock == null)
            return;

        renderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(BASE_COLOR, color);
        renderer.SetPropertyBlock(propertyBlock);
    }

    private void PlayArc(Transform arc, float duration, Vector3 baseScale, ref Coroutine routine, Color? tint)
    {
        if (arc == null)
            return;

        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(ArcRoutine(arc, duration, baseScale, tint));
    }

    private IEnumerator ArcRoutine(Transform arc, float duration, Vector3 baseScale, Color? tint)
    {
        if (tint.HasValue)
            Tint(arc.GetComponent<Renderer>(), tint.Value);

        arc.gameObject.SetActive(true);
        arc.localScale = Vector3.zero;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            arc.localScale = baseScale * k;
            yield return null;
        }

        arc.localScale = baseScale;
        arc.gameObject.SetActive(false);
    }

    private void PlayRing(Transform ring, float grow, float duration, Vector3 baseScale)
    {
        if (ring == null)
            return;

        if (heavyRingRoutine != null)
            StopCoroutine(heavyRingRoutine);

        heavyRingRoutine = StartCoroutine(RingRoutine(ring, grow, duration, baseScale));
    }

    private IEnumerator RingRoutine(Transform ring, float grow, float duration, Vector3 baseScale)
    {
        ring.gameObject.SetActive(true);
        ring.localScale = Vector3.zero;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            ring.localScale = baseScale * Mathf.Lerp(0f, grow, k);
            yield return null;
        }

        ring.localScale = baseScale * grow;
        ring.gameObject.SetActive(false);
    }

    private void FlashLight(Light light, float intensity, float duration, Color color, ref Coroutine routine)
    {
        if (light == null)
            return;

        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(FlashLightRoutine(light, intensity, duration, color));
    }

    private IEnumerator FlashLightRoutine(Light light, float intensity, float duration, Color color)
    {
        light.color = color;
        light.enabled = true;
        light.intensity = intensity;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            light.intensity = Mathf.Lerp(intensity, 0f, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        light.intensity = 0f;
        light.enabled = false;
    }

    private void Shake()
    {
        if (cameraController != null)
            cameraController.Shake(shakeMagnitude, shakeDuration);
    }
}
