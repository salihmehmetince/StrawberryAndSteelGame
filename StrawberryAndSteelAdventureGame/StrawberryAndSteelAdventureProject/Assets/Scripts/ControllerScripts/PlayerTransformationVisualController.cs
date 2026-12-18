using UnityEngine;

public class PlayerTransformationVisualController : MonoBehaviour
{
    private const float BeamHalfLength = 2.25f;
    private const float BeamRotationSpeed = 24f;
    private const float SwordTravelSpeed = 0.55f;
    private const float SparkEmissionInterval = 0.16f;

    private static readonly int TransformationAmountId =
        Shader.PropertyToID("_TransformationAmount");

    private static readonly Vector2[] SwordOutline =
    {
        new Vector2(0f, 0.29f),
        new Vector2(0.045f, 0.14f),
        new Vector2(0.045f, -0.035f),
        new Vector2(0.13f, -0.095f),
        new Vector2(0.08f, -0.14f),
        new Vector2(0.035f, -0.12f),
        new Vector2(0.035f, -0.28f),
        new Vector2(0.018f, -0.32f),
        new Vector2(-0.018f, -0.32f),
        new Vector2(-0.035f, -0.28f),
        new Vector2(-0.035f, -0.12f),
        new Vector2(-0.08f, -0.14f),
        new Vector2(-0.13f, -0.095f),
        new Vector2(-0.045f, -0.035f),
        new Vector2(-0.045f, 0.14f)
    };

    private static readonly Vector2[] SwordHighlight =
    {
        new Vector2(0f, 0.23f),
        new Vector2(0f, 0.02f),
        new Vector2(0f, -0.11f),
        new Vector2(0f, -0.28f)
    };

    [Header("References")]
    [SerializeField] private PlayerTransformationController transformationController;
    [SerializeField] private SpriteRenderer heroSpriteRenderer;
    [SerializeField] private Transform transformationEffectRoot;
    [SerializeField] private Texture2D sparkTexture;

    private readonly LineRenderer[] beamGlowLines = new LineRenderer[2];
    private readonly LineRenderer[] beamCoreLines = new LineRenderer[2];
    private readonly LineRenderer[] swordGlowLines = new LineRenderer[2];
    private readonly LineRenderer[] swordCoreLines = new LineRenderer[2];

    private MaterialPropertyBlock heroPropertyBlock;
    private ParticleSystem transformationParticleSystem;
    private Material lineMaterial;
    private Material particleMaterial;
    private float currentBeamAngle;
    private float sparkEmissionTimer;
    private bool isEffectActive;

    private void Awake()
    {
        if (transformationController == null)
            transformationController = GetComponent<PlayerTransformationController>();

        if (heroSpriteRenderer == null)
            heroSpriteRenderer = GetComponent<SpriteRenderer>();

        heroPropertyBlock = new MaterialPropertyBlock();
        CreateLineGeometry();
        CacheOrCreateParticleSystem();
        SetTransformationVisual(false);
    }

    private void OnEnable()
    {
        if (transformationController == null)
            return;

        transformationController.OnTransformationStarted += HandleTransformationStarted;
        transformationController.OnTransformationEnded += HandleTransformationEnded;
        SetTransformationVisual(transformationController.IsTransformed);
    }

    private void OnDisable()
    {
        if (transformationController != null)
        {
            transformationController.OnTransformationStarted -= HandleTransformationStarted;
            transformationController.OnTransformationEnded -= HandleTransformationEnded;
        }

        SetTransformationVisual(false);
    }

    private void Update()
    {
        if (!isEffectActive || transformationEffectRoot == null)
            return;

        currentBeamAngle = 45f + Time.time * BeamRotationSpeed;
        UpdateBeamLines();
        UpdateMovingSwords();
        UpdateEnergyPulse();
        EmitEnergySpark();
    }

    private void HandleTransformationStarted()
    {
        SetTransformationVisual(true);
    }

    private void HandleTransformationEnded()
    {
        SetTransformationVisual(false);
    }

    private void SetTransformationVisual(bool active)
    {
        isEffectActive = active;

        if (heroSpriteRenderer != null)
        {
            heroSpriteRenderer.GetPropertyBlock(heroPropertyBlock);
            heroPropertyBlock.SetFloat(
                TransformationAmountId,
                active ? 1f : 0f
            );
            heroSpriteRenderer.SetPropertyBlock(heroPropertyBlock);
        }

        SetLinesEnabled(active);

        if (transformationParticleSystem == null)
            return;

        if (active)
        {
            sparkEmissionTimer = 0f;
            currentBeamAngle = 45f + Time.time * BeamRotationSpeed;
            UpdateBeamLines();
            UpdateMovingSwords();
            transformationParticleSystem.Play(true);
            transformationParticleSystem.Emit(3);
        }
        else
        {
            transformationParticleSystem.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    private void CreateLineGeometry()
    {
        if (transformationEffectRoot == null)
            return;

        Shader spriteShader = Shader.Find(
            "Universal Render Pipeline/2D/Sprite-Unlit-Default"
        );

        if (spriteShader == null)
            spriteShader = Shader.Find("Sprites/Default");

        if (spriteShader != null)
        {
            lineMaterial = new Material(spriteShader)
            {
                name = "Transformation Beam (Runtime)"
            };
            lineMaterial.mainTexture = Texture2D.whiteTexture;
        }

        for (int i = 0; i < 2; i++)
        {
            beamGlowLines[i] = CreateLineRenderer(
                "Transformation Beam Glow " + (i + 1),
                2,
                false,
                0.18f,
                heroSpriteRenderer != null
                    ? heroSpriteRenderer.sortingOrder - 3
                    : 4
            );
            beamCoreLines[i] = CreateLineRenderer(
                "Transformation Beam Core " + (i + 1),
                2,
                false,
                0.045f,
                heroSpriteRenderer != null
                    ? heroSpriteRenderer.sortingOrder - 2
                    : 5
            );
            swordGlowLines[i] = CreateLineRenderer(
                "Transformation Sword Glow " + (i + 1),
                SwordOutline.Length,
                true,
                0.09f,
                heroSpriteRenderer != null
                    ? heroSpriteRenderer.sortingOrder - 2
                    : 5
            );
            swordCoreLines[i] = CreateLineRenderer(
                "Transformation Sword Core " + (i + 1),
                SwordHighlight.Length,
                false,
                0.035f,
                heroSpriteRenderer != null
                    ? heroSpriteRenderer.sortingOrder - 1
                    : 6
            );
        }

        SetLinesEnabled(false);
    }

    private LineRenderer CreateLineRenderer(
        string objectName,
        int positionCount,
        bool loop,
        float width,
        int sortingOrder)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.layer = transformationEffectRoot.gameObject.layer;
        lineObject.transform.SetParent(transformationEffectRoot, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();

        if (line == null)
        {
            Destroy(lineObject);
            Debug.LogError(
                "PlayerTransformationVisualController: Could not add a LineRenderer."
            );
            return null;
        }

        line.useWorldSpace = false;
        line.positionCount = positionCount;
        line.loop = loop;
        line.widthMultiplier = width;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sortingLayerID = heroSpriteRenderer != null
            ? heroSpriteRenderer.sortingLayerID
            : 0;
        line.sortingOrder = sortingOrder;
        line.sharedMaterial = lineMaterial;
        line.enabled = false;
        return line;
    }

    private void UpdateBeamLines()
    {
        for (int i = 0; i < 2; i++)
        {
            Vector2 axis = GetBeamAxis(i);
            Vector3 start = new Vector3(
                -axis.x * BeamHalfLength,
                -axis.y * BeamHalfLength,
                0f
            );
            Vector3 end = new Vector3(
                axis.x * BeamHalfLength,
                axis.y * BeamHalfLength,
                0f
            );

            beamGlowLines[i].SetPosition(0, start);
            beamGlowLines[i].SetPosition(1, end);
            beamCoreLines[i].SetPosition(0, start);
            beamCoreLines[i].SetPosition(1, end);
        }
    }

    private void UpdateMovingSwords()
    {
        for (int i = 0; i < 2; i++)
        {
            float travelCycle = Mathf.Repeat(
                Time.time * SwordTravelSpeed + i * 0.5f,
                2f
            );
            float travelProgress = Mathf.PingPong(travelCycle, 1f);
            bool movingForward = travelCycle < 1f;
            Vector2 beamAxis = GetBeamAxis(i);
            Vector2 swordDirection = movingForward ? beamAxis : -beamAxis;
            Vector2 swordRight = new Vector2(
                swordDirection.y,
                -swordDirection.x
            );
            Vector2 swordPosition = beamAxis * Mathf.Lerp(
                -BeamHalfLength * 0.78f,
                BeamHalfLength * 0.78f,
                travelProgress
            );

            for (int pointIndex = 0; pointIndex < SwordOutline.Length; pointIndex++)
            {
                Vector2 outlinePoint = SwordOutline[pointIndex];
                Vector2 point = swordPosition +
                                swordRight * outlinePoint.x +
                                swordDirection * outlinePoint.y;
                Vector3 position = new Vector3(point.x, point.y, 0f);
                swordGlowLines[i].SetPosition(pointIndex, position);
            }

            for (int pointIndex = 0; pointIndex < SwordHighlight.Length; pointIndex++)
            {
                Vector2 highlightPoint = SwordHighlight[pointIndex];
                Vector2 point = swordPosition +
                                swordRight * highlightPoint.x +
                                swordDirection * highlightPoint.y;
                swordCoreLines[i].SetPosition(
                    pointIndex,
                    new Vector3(point.x, point.y, 0f)
                );
            }
        }
    }

    private void UpdateEnergyPulse()
    {
        float pulse = (Mathf.Sin(Time.time * 5f) + 1f) * 0.5f;
        Color glowColor = new Color(0.34f, 0.74f, 1f, Mathf.Lerp(0.25f, 0.48f, pulse));
        Color beamCoreColor = new Color(0.86f, 0.95f, 1f, Mathf.Lerp(0.85f, 1f, pulse));
        Color swordCoreColor = new Color(0.94f, 0.98f, 1f, Mathf.Lerp(0.9f, 1f, pulse));

        for (int i = 0; i < 2; i++)
        {
            beamGlowLines[i].startColor = glowColor;
            beamGlowLines[i].endColor = glowColor;
            beamCoreLines[i].startColor = beamCoreColor;
            beamCoreLines[i].endColor = beamCoreColor;
            swordGlowLines[i].startColor = glowColor;
            swordGlowLines[i].endColor = glowColor;
            swordCoreLines[i].startColor = swordCoreColor;
            swordCoreLines[i].endColor = swordCoreColor;
        }
    }

    private void EmitEnergySpark()
    {
        sparkEmissionTimer += Time.deltaTime;

        if (sparkEmissionTimer < SparkEmissionInterval)
            return;

        sparkEmissionTimer -= SparkEmissionInterval;

        int beamIndex = Random.Range(0, 2);
        Vector2 axis = GetBeamAxis(beamIndex);
        float distance = Random.Range(-BeamHalfLength, BeamHalfLength);
        float direction = Random.value < 0.5f ? -1f : 1f;

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
        {
            position = axis * distance,
            velocity = axis * (direction * Random.Range(0.12f, 0.38f)),
            startSize = Random.Range(0.07f, 0.12f),
            startLifetime = Random.Range(0.28f, 0.52f),
            startColor = Random.value < 0.5f
                ? new Color(0.66f, 0.86f, 1f, 0.95f)
                : Color.white
        };

        transformationParticleSystem.Emit(emit, 1);
    }

    private Vector2 GetBeamAxis(int beamIndex)
    {
        float angle = (currentBeamAngle + beamIndex * 90f) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    private void SetLinesEnabled(bool enabled)
    {
        for (int i = 0; i < 2; i++)
        {
            if (beamGlowLines[i] != null)
                beamGlowLines[i].enabled = enabled;
            if (beamCoreLines[i] != null)
                beamCoreLines[i].enabled = enabled;
            if (swordGlowLines[i] != null)
                swordGlowLines[i].enabled = enabled;
            if (swordCoreLines[i] != null)
                swordCoreLines[i].enabled = enabled;
        }
    }

    private void CacheOrCreateParticleSystem()
    {
        if (transformationEffectRoot == null)
            return;

        transformationParticleSystem =
            transformationEffectRoot.GetComponent<ParticleSystem>();

        if (transformationParticleSystem == null)
        {
            transformationParticleSystem =
                transformationEffectRoot.gameObject.AddComponent<ParticleSystem>();
        }

        ConfigureParticleSystem(transformationParticleSystem);
    }

    private void ConfigureParticleSystem(ParticleSystem particleSystem)
    {
        ParticleSystem.MainModule main = particleSystem.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 14;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.13f);
        main.startColor = new Color(0.72f, 0.9f, 1f, 0.9f);

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.enabled = false;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime =
            particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(
            CreateSparkGradient()
        );

        ParticleSystemRenderer particleRenderer =
            particleSystem.GetComponent<ParticleSystemRenderer>();

        if (particleRenderer != null)
        {
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;

            if (heroSpriteRenderer != null)
            {
                particleRenderer.sortingLayerID = heroSpriteRenderer.sortingLayerID;
                particleRenderer.sortingOrder = heroSpriteRenderer.sortingOrder - 1;
            }

            ConfigureSparkMaterial(particleRenderer);
        }
    }

    private void ConfigureSparkMaterial(ParticleSystemRenderer particleRenderer)
    {
        Shader spriteShader = Shader.Find(
            "Universal Render Pipeline/2D/Sprite-Unlit-Default"
        );

        if (spriteShader == null)
            spriteShader = Shader.Find("Sprites/Default");

        if (spriteShader == null)
            return;

        particleMaterial = new Material(spriteShader)
        {
            name = "Transformation Spark (Runtime)"
        };

        if (sparkTexture != null)
            particleMaterial.mainTexture = sparkTexture;

        particleRenderer.sharedMaterial = particleMaterial;
    }

    private static Gradient CreateSparkGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.66f, 0.86f, 1f), 0f),
                new GradientColorKey(Color.white, 0.5f),
                new GradientColorKey(new Color(0.58f, 0.78f, 0.94f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.9f, 0.18f),
                new GradientAlphaKey(0.65f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        return gradient;
    }

    private void OnDestroy()
    {
        if (lineMaterial != null)
            Destroy(lineMaterial);

        if (particleMaterial != null)
            Destroy(particleMaterial);
    }
}
