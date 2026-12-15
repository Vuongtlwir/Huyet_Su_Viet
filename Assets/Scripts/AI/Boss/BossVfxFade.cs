using UnityEngine;

namespace BossAI.Boss
{
    public sealed class BossVfxFade : MonoBehaviour
    {
        private static readonly int BASE_COLOR = Shader.PropertyToID("_BaseColor");

        private Renderer meshRenderer;
        private LineRenderer lineRenderer;
        private Light glow;

        private MaterialPropertyBlock propertyBlock;
        private Color tint = Color.white;
        private Color lineStart = Color.white;
        private Color lineEnd = Color.white;

        private Vector3 baseScale = Vector3.one;
        private float glowIntensity;
        private float holdTime;
        private float fadeTime;
        private float scaleStart = 1f;
        private float scaleEnd = 1f;
        private bool pulse;
        private bool destroyWhenDone = true;
        private float elapsed;
        private float spinSpeed;

        public float SpinSpeed
        {
            get { return spinSpeed; }
            set { spinSpeed = value; }
        }

        public static BossVfxFade Attach(
            GameObject target,
            Renderer mesh,
            LineRenderer line,
            Light light,
            Color color,
            float hold,
            float fade,
            float scaleFrom,
            float scaleTo,
            bool pulseAlpha,
            bool destroy)
        {
            BossVfxFade effect = target.AddComponent<BossVfxFade>();

            effect.meshRenderer = mesh;
            effect.lineRenderer = line;
            effect.glow = light;
            effect.tint = color;
            effect.holdTime = Mathf.Max(0f, hold);
            effect.fadeTime = Mathf.Max(0f, fade);
            effect.scaleStart = scaleFrom;
            effect.scaleEnd = scaleTo;
            effect.pulse = pulseAlpha;
            effect.destroyWhenDone = destroy;
            effect.baseScale = target.transform.localScale;
            effect.glowIntensity = light != null ? light.intensity : 0f;

            if (line != null)
            {
                effect.lineStart = line.startColor;
                effect.lineEnd = line.endColor;
            }

            if (mesh != null)
                effect.propertyBlock = new MaterialPropertyBlock();

            effect.Apply(1f);

            return effect;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            float total = holdTime + fadeTime;
            float k = total > 0f ? Mathf.Clamp01(elapsed / total) : 1f;

            transform.localScale = baseScale * Mathf.Lerp(scaleStart, scaleEnd, k);

            if (spinSpeed != 0f)
                transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            float alpha;

            if (elapsed > holdTime)
            {
                alpha = fadeTime > 0f
                    ? 1f - Mathf.Clamp01((elapsed - holdTime) / fadeTime)
                    : 0f;
            }
            else
            {
                alpha = pulse
                    ? 0.7f + 0.3f * Mathf.Sin(elapsed * 12f)
                    : 1f;
            }

            Apply(alpha);

            if (destroyWhenDone && elapsed >= total)
                Destroy(gameObject);
        }

        private void Apply(float alpha)
        {
            if (meshRenderer != null && propertyBlock != null)
            {
                Color color = tint;
                color.a *= alpha;
                propertyBlock.SetColor(BASE_COLOR, color);
                meshRenderer.SetPropertyBlock(propertyBlock);
            }

            if (lineRenderer != null)
            {
                Color start = lineStart;
                Color end = lineEnd;
                start.a *= alpha;
                end.a *= alpha;
                lineRenderer.startColor = start;
                lineRenderer.endColor = end;
            }

            if (glow != null)
                glow.intensity = glowIntensity * alpha;
        }
    }
}
