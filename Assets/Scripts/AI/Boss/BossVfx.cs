using UnityEngine;
using UnityEngine.Rendering;

namespace BossAI.Boss
{
    public static class BossVfx
    {
        public static readonly Color Violet = new Color(0.45f, 0.15f, 0.9f);
        public static readonly Color Crimson = new Color(0.85f, 0.06f, 0.12f);
        public static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
        public static readonly Color Core = Color.white;

        private static readonly int BASE_COLOR = Shader.PropertyToID("_BaseColor");

        private static Material additiveMaterial;
        private static Material alphaMaterial;
        private static Material crescentMaterial;
        private static Mesh quadMesh;

        public static Material Additive => additiveMaterial;

        public static Material Crescent => crescentMaterial;

        public static bool Ready => additiveMaterial != null;

        public static void Configure(Material additive, Material alpha, Material crescent)
        {
            if (additive != null)
                additiveMaterial = additive;

            if (alpha != null)
                alphaMaterial = alpha;

            if (crescent != null)
                crescentMaterial = crescent;
        }

        public static GameObject Quad(
            Transform parent,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale,
            Color color,
            Material material)
        {
            Material target = material != null ? material : additiveMaterial;

            if (target == null)
                return null;

            if (quadMesh == null)
                quadMesh = BuildQuadMesh();

            GameObject quad = new GameObject("BossVfx_Quad");
            quad.transform.SetParent(parent, false);

            if (parent != null)
            {
                quad.transform.localPosition = localPosition;
                quad.transform.localRotation = localRotation;
            }
            else
            {
                quad.transform.SetPositionAndRotation(localPosition, localRotation);
            }

            quad.transform.localScale = localScale;

            MeshFilter filter = quad.AddComponent<MeshFilter>();
            filter.sharedMesh = quadMesh;

            MeshRenderer renderer = quad.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = target;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(BASE_COLOR, color);
            renderer.SetPropertyBlock(block);

            return quad;
        }

        public static GameObject Circle(
            Transform parent,
            Vector3 localPosition,
            float radius,
            float width,
            Color color)
        {
            if (additiveMaterial == null)
                return null;

            const int SEGMENTS = 48;

            GameObject ring = new GameObject("BossVfx_Circle");
            ring.transform.SetParent(parent, false);

            if (parent != null)
                ring.transform.localPosition = localPosition;
            else
                ring.transform.position = localPosition;

            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            LineRenderer line = ring.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.sharedMaterial = additiveMaterial;
            line.startWidth = width;
            line.endWidth = width;
            line.startColor = color;
            line.endColor = color;
            line.numCornerVertices = 2;
            line.numCapVertices = 0;
            line.alignment = LineAlignment.TransformZ;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = SEGMENTS;

            for (int i = 0; i < SEGMENTS; i++)
            {
                float angle = (i / (float)SEGMENTS) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius,
                    0f));
            }

            return ring;
        }

        public static GameObject Arc(
            Transform parent,
            Vector3 localPosition,
            float radius,
            float width,
            Color color,
            float fromDeg,
            float toDeg)
        {
            if (additiveMaterial == null)
                return null;

            const int SEGMENTS = 24;

            GameObject arc = new GameObject("BossVfx_Arc");
            arc.transform.SetParent(parent, false);

            if (parent != null)
                arc.transform.localPosition = localPosition;
            else
                arc.transform.position = localPosition;

            arc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            LineRenderer line = arc.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.sharedMaterial = additiveMaterial;
            line.startWidth = width;
            line.endWidth = width;
            line.startColor = color;
            line.endColor = color;
            line.numCornerVertices = 2;
            line.numCapVertices = 0;
            line.alignment = LineAlignment.TransformZ;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = SEGMENTS;

            float from = fromDeg * Mathf.Deg2Rad;
            float to = toDeg * Mathf.Deg2Rad;

            for (int i = 0; i < SEGMENTS; i++)
            {
                float t = i / (float)(SEGMENTS - 1);
                float angle = Mathf.Lerp(from, to, t);
                line.SetPosition(i, new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius,
                    0f));
            }

            return arc;
        }

        public static void Ring(
            Vector3 position,
            float radius,
            float width,
            Color color,
            float grow,
            float duration)
        {
            GameObject ring = Circle(null, position, radius, width, color);

            if (ring == null)
                return;

            BossVfxFade.Attach(
                ring,
                null,
                ring.GetComponent<LineRenderer>(),
                null,
                color,
                0f,
                duration,
                1f,
                grow,
                false,
                true);
        }

        public static void Bolt(
            Vector3 position,
            float height,
            float width,
            Color color,
            float duration)
        {
            if (additiveMaterial == null)
                return;

            const int SEGMENTS = 7;

            GameObject bolt = new GameObject("BossVfx_Bolt");
            bolt.transform.position = position;

            LineRenderer line = bolt.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.sharedMaterial = additiveMaterial;
            line.startWidth = width;
            line.endWidth = width * 0.4f;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            line.numCornerVertices = 0;
            line.numCapVertices = 0;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = SEGMENTS;

            for (int i = 0; i < SEGMENTS; i++)
            {
                float t = i / (SEGMENTS - 1f);
                line.SetPosition(i, new Vector3(
                    Random.Range(-0.25f, 0.25f),
                    t * height,
                    Random.Range(-0.25f, 0.25f)));
            }

            BossVfxFade.Attach(
                bolt,
                null,
                line,
                null,
                color,
                0.08f,
                duration,
                1f,
                1f,
                false,
                true);
        }

        public static void Streak(
            Vector3 position,
            float height,
            float width,
            Color color,
            float duration)
        {
            if (additiveMaterial == null)
                return;

            GameObject streak = new GameObject("BossVfx_Streak");
            streak.transform.position = position;

            LineRenderer line = streak.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.sharedMaterial = additiveMaterial;
            line.startWidth = width;
            line.endWidth = width * 0.2f;
            line.numCornerVertices = 0;
            line.numCapVertices = 0;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 2;
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, new Vector3(0f, height, 0f));

            BossVfxFade.Attach(
                streak,
                null,
                line,
                null,
                color,
                0f,
                duration,
                1f,
                1f,
                false,
                true);
        }

        public static void Burst(
            Vector3 position,
            Color color,
            int count,
            float size,
            float speed,
            float lifetime,
            float radius,
            bool rising)
        {
            if (additiveMaterial == null)
                return;

            ParticleSystem system = CreateParticles(position, additiveMaterial);

            ParticleSystem.MainModule main = system.main;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = rising ? -0.2f : 0.4f;

            SpawnParticles(system, count, radius, lifetime);
        }

        public static void Puff(
            Vector3 position,
            Color color,
            int count,
            float size,
            float lifetime,
            float radius)
        {
            if (alphaMaterial == null)
                return;

            ParticleSystem system = CreateParticles(position, alphaMaterial);

            ParticleSystem.MainModule main = system.main;
            main.startSpeed = 0.8f;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = -0.15f;

            SpawnParticles(system, count, radius, lifetime);
        }

        public static void Flash(
            Vector3 position,
            Color color,
            float intensity,
            float range,
            float duration)
        {
            GameObject flash = new GameObject("BossVfx_Flash");
            flash.transform.position = position;

            Light light = flash.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;

            BossVfxFade.Attach(
                flash,
                null,
                null,
                light,
                color,
                0f,
                duration,
                1f,
                1f,
                false,
                true);
        }

        private static ParticleSystem CreateParticles(Vector3 position, Material material)
        {
            GameObject go = new GameObject("BossVfx_Particles");
            go.transform.position = position;

            ParticleSystem system = go.AddComponent<ParticleSystem>();

            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.duration = 0.2f;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radiusThickness = 1f;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.maxParticleSize = 0.5f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return system;
        }

        private static void SpawnParticles(
            ParticleSystem system,
            int count,
            float radius,
            float lifetime)
        {
            count = Mathf.Max(1, count);

            ParticleSystem.MainModule main = system.main;
            main.startLifetime = lifetime;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.radius = Mathf.Max(0.01f, radius);

            system.Play();
            system.Emit(count);

            Object.Destroy(system.gameObject, lifetime + 0.5f);
        }

        private static Mesh BuildQuadMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "BossVfxQuad";
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            mesh.normals = new[]
            {
                Vector3.back,
                Vector3.back,
                Vector3.back,
                Vector3.back
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
