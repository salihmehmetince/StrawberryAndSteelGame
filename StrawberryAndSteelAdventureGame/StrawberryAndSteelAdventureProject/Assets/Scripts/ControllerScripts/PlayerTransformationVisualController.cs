using System.Collections.Generic;
using UnityEngine;

public class PlayerTransformationVisualController : MonoBehaviour
{
    private const int RingArcSegments = 36;
    private const float RingTiltDegrees = 58f;
    private const float RingPrecessionSpeed = 24f;
    private const float SwordOrbitSpeed = 1.35f;
    private const float SparkEmissionInterval = 0.14f;

    private static readonly int TransformationAmountId =
        Shader.PropertyToID("_TransformationAmount");

    private static readonly Vector2[] BladeOutline =
    {
        new Vector2(-0.085f, -0.08f),
        new Vector2(-0.06f, 0.48f),
        new Vector2(0f, 0.92f),
        new Vector2(0.06f, 0.48f),
        new Vector2(0.085f, -0.08f)
    };

    private static readonly Vector2[] PommelOutline =
    {
        new Vector2(0f, -0.44f),
        new Vector2(0.065f, -0.52f),
        new Vector2(0f, -0.60f),
        new Vector2(-0.065f, -0.52f)
    };

    [Header("References")]
    [SerializeField] private PlayerTransformationController transformationController;
    [SerializeField] private SpriteRenderer heroSpriteRenderer;
    [SerializeField] private Transform transformationEffectRoot;
    [SerializeField] private Texture2D sparkTexture;

    private readonly LineRenderer[] ringBackGlow = new LineRenderer[2];
    private readonly LineRenderer[] ringBackCore = new LineRenderer[2];
    private readonly LineRenderer[] ringFrontGlow = new LineRenderer[2];
    private readonly LineRenderer[] ringFrontCore = new LineRenderer[2];
    private readonly Transform[] swordTransforms = new Transform[2];
    private readonly MeshRenderer[] swordRenderers = new MeshRenderer[2];
    private readonly Quaternion[] ringOrientations = new Quaternion[2];

    private MaterialPropertyBlock heroPropertyBlock;
    private ParticleSystem transformationParticleSystem;
    private Material ringMaterial;
    private Material particleMaterial;
    private Material swordMaterial;
    private Mesh swordMesh;
    private Vector3 ringCenter;
    private float ringRadius;
    private float effectElapsedTime;
    private float sparkEmissionTimer;
    private bool isEffectActive;

    private void Awake()
    {
        if (transformationController == null)
            transformationController = GetComponent<PlayerTransformationController>();

        if (heroSpriteRenderer == null)
            heroSpriteRenderer = GetComponent<SpriteRenderer>();

        heroPropertyBlock = new MaterialPropertyBlock();
        CalculateOrbitBounds();

        if (transformationEffectRoot != null)
        {
            CreateMaterials();
            CreateRingLines();
            CreateSwordMeshes();
            CacheOrCreateParticleSystem();
        }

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

        effectElapsedTime += Time.deltaTime;
        UpdateOrbitingRings();
        UpdateOrbitingSwords();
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
        isEffectActive = active && transformationEffectRoot != null;

        if (heroSpriteRenderer != null)
        {
            heroSpriteRenderer.GetPropertyBlock(heroPropertyBlock);
            heroPropertyBlock.SetFloat(
                TransformationAmountId,
                active ? 1f : 0f
            );
            heroSpriteRenderer.SetPropertyBlock(heroPropertyBlock);
        }

        SetRingLinesEnabled(isEffectActive);

        for (int i = 0; i < swordRenderers.Length; i++)
        {
            if (swordRenderers[i] != null)
                swordRenderers[i].enabled = isEffectActive;
        }

        if (transformationParticleSystem == null)
            return;

        if (isEffectActive)
        {
            effectElapsedTime = 0f;
            sparkEmissionTimer = 0f;
            UpdateOrbitingRings();
            UpdateOrbitingSwords();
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

    private void CalculateOrbitBounds()
    {
        if (heroSpriteRenderer == null)
        {
            ringCenter = Vector3.zero;
            ringRadius = 3.4f;
            return;
        }

        Bounds localBounds = heroSpriteRenderer.localBounds;
        ringCenter = localBounds.center;
        ringRadius = Mathf.Max(
            1.5f,
            Mathf.Max(localBounds.extents.x, localBounds.extents.y) * 1.08f
        );
    }

    private void CreateMaterials()
    {
        Shader ringShader = Shader.Find(
            "StrawberryAndSteel/Transformation Beam Glow"
        );

        if (ringShader == null)
            ringShader = Shader.Find(
                "Universal Render Pipeline/2D/Sprite-Unlit-Default"
            );

        if (ringShader == null)
            ringShader = Shader.Find("Sprites/Default");

        Shader spriteShader = Shader.Find(
            "Universal Render Pipeline/2D/Sprite-Unlit-Default"
        );

        if (spriteShader == null)
            spriteShader = Shader.Find("Sprites/Default");

        if (ringShader != null)
        {
            ringMaterial = new Material(ringShader)
            {
                name = "Transformation Orbit Beams (Runtime)"
            };
            ringMaterial.mainTexture = Texture2D.whiteTexture;
        }

        if (spriteShader != null)
        {
            particleMaterial = new Material(spriteShader)
            {
                name = "Transformation Orbit Sparks (Runtime)"
            };

            if (sparkTexture != null)
                particleMaterial.mainTexture = sparkTexture;
        }

        Shader metalShader = Shader.Find(
            "StrawberryAndSteel/Transformation 3D Metal"
        );

        if (metalShader == null)
            metalShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (metalShader == null)
            metalShader = spriteShader;

        if (metalShader != null)
        {
            swordMaterial = new Material(metalShader)
            {
                name = "Transformation Orbit Sword (Runtime)",
                renderQueue = 3000
            };

            if (swordMaterial.HasProperty("_Color"))
                swordMaterial.SetColor("_Color", Color.white);
            if (swordMaterial.HasProperty("_EmissionColor"))
                swordMaterial.SetColor(
                    "_EmissionColor",
                    new Color(0.14f, 0.34f, 0.58f, 1f)
                );
        }
    }

    private void CreateRingLines()
    {
        for (int i = 0; i < 2; i++)
        {
            ringBackGlow[i] = CreateLineRenderer(
                "Orbit " + (i + 1) + " Back Glow",
                RingArcSegments + 1,
                0.19f,
                heroSpriteRenderer != null ? heroSpriteRenderer.sortingOrder - 3 : 4
            );
            ringBackCore[i] = CreateLineRenderer(
                "Orbit " + (i + 1) + " Back Core",
                RingArcSegments + 1,
                0.05f,
                heroSpriteRenderer != null ? heroSpriteRenderer.sortingOrder - 2 : 5
            );
            ringFrontGlow[i] = CreateLineRenderer(
                "Orbit " + (i + 1) + " Front Glow",
                RingArcSegments + 1,
                0.19f,
                heroSpriteRenderer != null ? heroSpriteRenderer.sortingOrder + 1 : 8
            );
            ringFrontCore[i] = CreateLineRenderer(
                "Orbit " + (i + 1) + " Front Core",
                RingArcSegments + 1,
                0.05f,
                heroSpriteRenderer != null ? heroSpriteRenderer.sortingOrder + 2 : 9
            );
        }

        SetRingLinesEnabled(false);
    }

    private LineRenderer CreateLineRenderer(
        string objectName,
        int positionCount,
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
                "PlayerTransformationVisualController: LineRenderer creation failed."
            );
            return null;
        }

        line.useWorldSpace = false;
        line.positionCount = positionCount;
        line.loop = false;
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
        line.sharedMaterial = ringMaterial;
        line.enabled = false;
        return line;
    }

    private void UpdateOrbitingRings()
    {
        for (int i = 0; i < 2; i++)
        {
            Vector3 diagonalAxis = i == 0
                ? new Vector3(1f, 1f, 0f).normalized
                : new Vector3(1f, -1f, 0f).normalized;
            float direction = i == 0 ? 1f : -1f;
            Quaternion tilt = Quaternion.AngleAxis(
                RingTiltDegrees,
                diagonalAxis
            );
            Quaternion spin = Quaternion.AngleAxis(
                effectElapsedTime * RingPrecessionSpeed * direction,
                Vector3.forward
            );
            Quaternion orientation = spin * tilt;
            ringOrientations[i] = orientation;

            Vector3 axisX = orientation * Vector3.right;
            Vector3 axisY = orientation * Vector3.up;
            float depthPhase = Mathf.Atan2(axisY.z, axisX.z);

            SetRingArc(
                ringBackGlow[i],
                orientation,
                depthPhase + Mathf.PI * 0.5f,
                Mathf.PI
            );
            SetRingArc(
                ringBackCore[i],
                orientation,
                depthPhase + Mathf.PI * 0.5f,
                Mathf.PI
            );
            SetRingArc(
                ringFrontGlow[i],
                orientation,
                depthPhase - Mathf.PI * 0.5f,
                Mathf.PI
            );
            SetRingArc(
                ringFrontCore[i],
                orientation,
                depthPhase - Mathf.PI * 0.5f,
                Mathf.PI
            );
        }
    }

    private void SetRingArc(
        LineRenderer line,
        Quaternion orientation,
        float startAngle,
        float arcLength)
    {
        if (line == null)
            return;

        for (int pointIndex = 0; pointIndex <= RingArcSegments; pointIndex++)
        {
            float normalized = (float)pointIndex / RingArcSegments;
            float angle = startAngle + arcLength * normalized;
            Vector3 pointInPlane = new Vector3(
                Mathf.Cos(angle) * ringRadius,
                Mathf.Sin(angle) * ringRadius,
                0f
            );
            Vector3 point = ringCenter + orientation * pointInPlane;
            line.SetPosition(pointIndex, point);
        }
    }

    private void CreateSwordMeshes()
    {
        swordMesh = BuildSwordMesh();

        for (int i = 0; i < 2; i++)
        {
            GameObject swordObject = new GameObject(
                "Transformation Orbit Sword " + (i + 1)
            );
            swordObject.layer = transformationEffectRoot.gameObject.layer;
            swordObject.transform.SetParent(transformationEffectRoot, false);

            MeshFilter meshFilter = swordObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = swordObject.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = swordMesh;
            meshRenderer.sharedMaterial = swordMaterial;
            meshRenderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.sortingLayerID = heroSpriteRenderer != null
                ? heroSpriteRenderer.sortingLayerID
                : 0;
            meshRenderer.sortingOrder = heroSpriteRenderer != null
                ? heroSpriteRenderer.sortingOrder + 1
                : 8;
            meshRenderer.enabled = false;

            swordTransforms[i] = swordObject.transform;
            swordRenderers[i] = meshRenderer;
        }
    }

    private static Mesh BuildSwordMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> triangles = new List<int>();

        AddExtrudedPolygon(
            vertices,
            colors,
            triangles,
            BladeOutline,
            0.04f,
            new Color(0.84f, 0.93f, 1f),
            new Color(0.38f, 0.54f, 0.7f),
            new Color(0.58f, 0.76f, 0.91f)
        );
        AddBox(
            vertices,
            colors,
            triangles,
            new Vector3(0f, -0.09f, 0f),
            new Vector3(0.43f, 0.085f, 0.09f),
            new Color(0.72f, 0.85f, 0.96f)
        );
        AddBox(
            vertices,
            colors,
            triangles,
            new Vector3(0f, -0.285f, 0f),
            new Vector3(0.09f, 0.34f, 0.075f),
            new Color(0.2f, 0.34f, 0.48f)
        );
        AddExtrudedPolygon(
            vertices,
            colors,
            triangles,
            PommelOutline,
            0.05f,
            new Color(0.56f, 0.85f, 1f),
            new Color(0.22f, 0.48f, 0.72f),
            new Color(0.42f, 0.72f, 0.92f)
        );
        AddBox(
            vertices,
            colors,
            triangles,
            new Vector3(0f, 0.28f, 0.044f),
            new Vector3(0.014f, 0.56f, 0.008f),
            Color.white
        );

        Mesh mesh = new Mesh
        {
            name = "Transformation Orbit Sword Mesh"
        };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddExtrudedPolygon(
        List<Vector3> vertices,
        List<Color> colors,
        List<int> triangles,
        Vector2[] outline,
        float halfDepth,
        Color frontColor,
        Color backColor,
        Color edgeColor)
    {
        Vector2 center = Vector2.zero;

        for (int i = 0; i < outline.Length; i++)
            center += outline[i];

        center /= outline.Length;

        int frontCenter = vertices.Count;
        vertices.Add(new Vector3(center.x, center.y, halfDepth));
        colors.Add(frontColor);

        int frontStart = vertices.Count;
        for (int i = 0; i < outline.Length; i++)
        {
            vertices.Add(new Vector3(outline[i].x, outline[i].y, halfDepth));
            colors.Add(frontColor);
        }

        for (int i = 0; i < outline.Length; i++)
        {
            triangles.Add(frontCenter);
            triangles.Add(frontStart + i);
            triangles.Add(frontStart + (i + 1) % outline.Length);
        }

        int backCenter = vertices.Count;
        vertices.Add(new Vector3(center.x, center.y, -halfDepth));
        colors.Add(backColor);

        int backStart = vertices.Count;
        for (int i = 0; i < outline.Length; i++)
        {
            vertices.Add(new Vector3(outline[i].x, outline[i].y, -halfDepth));
            colors.Add(backColor);
        }

        for (int i = 0; i < outline.Length; i++)
        {
            triangles.Add(backCenter);
            triangles.Add(backStart + (i + 1) % outline.Length);
            triangles.Add(backStart + i);

            int next = (i + 1) % outline.Length;
            AddQuad(
                vertices,
                colors,
                triangles,
                new Vector3(outline[i].x, outline[i].y, halfDepth),
                new Vector3(outline[i].x, outline[i].y, -halfDepth),
                new Vector3(outline[next].x, outline[next].y, -halfDepth),
                new Vector3(outline[next].x, outline[next].y, halfDepth),
                edgeColor
            );
        }
    }

    private static void AddBox(
        List<Vector3> vertices,
        List<Color> colors,
        List<int> triangles,
        Vector3 center,
        Vector3 size,
        Color color)
    {
        Vector3 half = size * 0.5f;
        Vector3 p000 = center + new Vector3(-half.x, -half.y, -half.z);
        Vector3 p001 = center + new Vector3(-half.x, -half.y, half.z);
        Vector3 p010 = center + new Vector3(-half.x, half.y, -half.z);
        Vector3 p011 = center + new Vector3(-half.x, half.y, half.z);
        Vector3 p100 = center + new Vector3(half.x, -half.y, -half.z);
        Vector3 p101 = center + new Vector3(half.x, -half.y, half.z);
        Vector3 p110 = center + new Vector3(half.x, half.y, -half.z);
        Vector3 p111 = center + new Vector3(half.x, half.y, half.z);

        AddQuad(vertices, colors, triangles, p001, p101, p111, p011, color);
        AddQuad(vertices, colors, triangles, p100, p000, p010, p110, color);
        AddQuad(vertices, colors, triangles, p000, p001, p011, p010, color);
        AddQuad(vertices, colors, triangles, p101, p100, p110, p111, color);
        AddQuad(vertices, colors, triangles, p010, p011, p111, p110, color);
        AddQuad(vertices, colors, triangles, p000, p100, p101, p001, color);
    }

    private static void AddQuad(
        List<Vector3> vertices,
        List<Color> colors,
        List<int> triangles,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        Color color)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 3);
    }

    private void UpdateOrbitingSwords()
    {
        for (int i = 0; i < 2; i++)
        {
            if (swordTransforms[i] == null)
                continue;

            float direction = i == 0 ? 1f : -1f;
            float angle = effectElapsedTime * SwordOrbitSpeed * direction +
                          i * Mathf.PI * 0.5f;
            Vector3 pointInPlane = new Vector3(
                Mathf.Cos(angle) * ringRadius,
                Mathf.Sin(angle) * ringRadius,
                0f
            );
            Vector3 localPosition = ringCenter +
                                    ringOrientations[i] * pointInPlane;
            Vector3 tangentInPlane = new Vector3(
                -Mathf.Sin(angle) * direction,
                Mathf.Cos(angle) * direction,
                0f
            );
            Vector3 tangent = ringOrientations[i] * tangentInPlane;
            Vector3 normal = ringOrientations[i] * Vector3.forward;

            swordTransforms[i].localPosition = localPosition;
            swordTransforms[i].localRotation = Quaternion.LookRotation(
                normal,
                tangent
            );

            if (swordRenderers[i] != null && heroSpriteRenderer != null)
            {
                swordRenderers[i].sortingOrder = localPosition.z >= 0f
                    ? heroSpriteRenderer.sortingOrder + 3
                    : heroSpriteRenderer.sortingOrder - 2;
            }
        }
    }

    private void UpdateEnergyPulse()
    {
        float pulse = (Mathf.Sin(effectElapsedTime * 4.7f) + 1f) * 0.5f;
        Color backGlow = new Color(0.2f, 0.62f, 1f, Mathf.Lerp(0.16f, 0.28f, pulse));
        Color backCore = new Color(0.68f, 0.84f, 1f, Mathf.Lerp(0.5f, 0.76f, pulse));
        Color frontGlow = new Color(0.25f, 0.72f, 1f, Mathf.Lerp(0.3f, 0.48f, pulse));
        Color frontCore = new Color(0.88f, 0.97f, 1f, Mathf.Lerp(0.8f, 1f, pulse));

        for (int i = 0; i < 2; i++)
        {
            SetLineColor(ringBackGlow[i], backGlow);
            SetLineColor(ringBackCore[i], backCore);
            SetLineColor(ringFrontGlow[i], frontGlow);
            SetLineColor(ringFrontCore[i], frontCore);
        }
    }

    private void EmitEnergySpark()
    {
        if (transformationParticleSystem == null)
            return;

        sparkEmissionTimer += Time.deltaTime;
        if (sparkEmissionTimer < SparkEmissionInterval)
            return;

        sparkEmissionTimer %= SparkEmissionInterval;

        int ringIndex = Random.Range(0, 2);
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float direction = Random.value < 0.5f ? -1f : 1f;
        Vector3 positionInPlane = new Vector3(
            Mathf.Cos(angle) * ringRadius,
            Mathf.Sin(angle) * ringRadius,
            0f
        );
        Vector3 tangentInPlane = new Vector3(
            -Mathf.Sin(angle) * direction,
            Mathf.Cos(angle) * direction,
            0f
        );

        ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
        {
            position = ringCenter + ringOrientations[ringIndex] * positionInPlane,
            velocity = ringOrientations[ringIndex] * tangentInPlane *
                       Random.Range(0.18f, 0.42f),
            startSize = Random.Range(0.08f, 0.14f),
            startLifetime = Random.Range(0.3f, 0.55f),
            startColor = Random.value < 0.5f
                ? new Color(0.55f, 0.82f, 1f, 1f)
                : Color.white
        };

        transformationParticleSystem.Emit(emit, 1);
    }

    private void CacheOrCreateParticleSystem()
    {
        transformationParticleSystem =
            transformationEffectRoot.GetComponent<ParticleSystem>();

        if (transformationParticleSystem == null)
        {
            transformationParticleSystem =
                transformationEffectRoot.gameObject.AddComponent<ParticleSystem>();
        }

        if (transformationParticleSystem == null)
        {
            Debug.LogError(
                "PlayerTransformationVisualController: ParticleSystem creation failed."
            );
            return;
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
        main.maxParticles = 18;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
        main.startColor = new Color(0.7f, 0.9f, 1f, 0.95f);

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

        if (particleRenderer == null)
            return;

        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;

        if (heroSpriteRenderer != null)
        {
            particleRenderer.sortingLayerID = heroSpriteRenderer.sortingLayerID;
            particleRenderer.sortingOrder = heroSpriteRenderer.sortingOrder + 1;
        }

        particleRenderer.sharedMaterial = particleMaterial;
    }

    private void SetRingLinesEnabled(bool enabled)
    {
        for (int i = 0; i < 2; i++)
        {
            SetLineEnabled(ringBackGlow[i], enabled);
            SetLineEnabled(ringBackCore[i], enabled);
            SetLineEnabled(ringFrontGlow[i], enabled);
            SetLineEnabled(ringFrontCore[i], enabled);
        }
    }

    private static void SetLineEnabled(LineRenderer line, bool enabled)
    {
        if (line != null)
            line.enabled = enabled;
    }

    private static void SetLineColor(LineRenderer line, Color color)
    {
        if (line == null)
            return;

        line.startColor = color;
        line.endColor = color;
    }

    private static Gradient CreateSparkGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.62f, 0.84f, 1f), 0f),
                new GradientColorKey(Color.white, 0.5f),
                new GradientColorKey(new Color(0.48f, 0.72f, 0.94f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.95f, 0.16f),
                new GradientAlphaKey(0.55f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        return gradient;
    }

    private void OnDestroy()
    {
        if (ringMaterial != null)
            Destroy(ringMaterial);
        if (particleMaterial != null)
            Destroy(particleMaterial);
        if (swordMaterial != null)
            Destroy(swordMaterial);
        if (swordMesh != null)
            Destroy(swordMesh);
    }
}
