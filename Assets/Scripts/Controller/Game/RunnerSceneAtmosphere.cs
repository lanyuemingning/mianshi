using UnityEngine;

namespace SixSquare
{
    /// <summary>
    /// Maintains ambient deep-ocean bioluminescent particle motes that follow the active runner or camera along Z,
    /// matching the underwater neon sanctuary aesthetic of RunnerPanel and track-hero.png.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunnerSceneAtmosphere : MonoBehaviour
    {
        [SerializeField] float backgroundOffsetX = -10f;
        [SerializeField] float aheadOffsetZ = 14f;
        [SerializeField] float centerY = 4.5f;
        [SerializeField] Vector3 emitterBoxSize = new Vector3(16f, 11f, 52f);
        [SerializeField] Color mintTint = new Color(0.353f, 0.961f, 0.812f, 0.65f);
        [SerializeField] Color blueTint = new Color(0.435f, 0.788f, 1.0f, 0.65f);

        ParticleSystem motes;
        Material moteMaterial;

        void Awake()
        {
            EnsureParticleSystem();
        }

        void LateUpdate()
        {
            if (!motes) return;
            var cam = Camera.main;
            if (!cam) return;
            var pos = transform.position;
            pos.x = backgroundOffsetX;
            pos.y = centerY;
            pos.z = cam.transform.position.z + aheadOffsetZ;
            transform.position = pos;
        }

        void OnDestroy()
        {
            if (moteMaterial) Destroy(moteMaterial);
        }

        void EnsureParticleSystem()
        {
            motes = GetComponentInChildren<ParticleSystem>();
            if (motes) return;

            var child = new GameObject("BioluminescentMotes");
            child.transform.SetParent(transform, false);
            motes = child.AddComponent<ParticleSystem>();

            var main = motes.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(mintTint, blueTint);

            var emission = motes.emission;
            emission.rateOverTime = 22f;

            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = emitterBoxSize;

            var velocity = motes.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.2f, 0.65f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

            var colorOverLifetime = motes.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.2f),
                    new GradientAlphaKey(0.75f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = grad;

            var renderer = child.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Particles/Standard Unlit");
            if (!shader) shader = Shader.Find("Sprites/Default");
            moteMaterial = new Material(shader) { name = "BioluminescentMoteMat" };
            if (moteMaterial.HasProperty("_Mode")) moteMaterial.SetFloat("_Mode", 1f);
            moteMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            moteMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            moteMaterial.SetInt("_ZWrite", 0);
            moteMaterial.renderQueue = 3000;
            renderer.sharedMaterial = moteMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
