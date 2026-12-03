using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class FrogCartLevelUpgrade
{
    const string Kit = "Assets/kenneys/kenny-market-kit/Models/FBX format/";
    public static void Apply(FrogCartSceneSetup setup)
    {
        Transform level = setup.trip.transform;
        Wall(level, "Back wall", new Vector3(0, 2, 31), new Vector3(62, 4, 0.3f));
        Wall(level, "Front wall", new Vector3(0, 2, -31), new Vector3(62, 4, 0.3f));
        Wall(level, "West wall", new Vector3(-31, 2, 0), new Vector3(0.3f, 4, 62));
        Wall(level, "East wall", new Vector3(31, 2, 0), new Vector3(0.3f, 4, 62));
        GeometryTiler floor = Object.FindFirstObjectByType<GeometryTiler>();
        if (floor != null && (floor.tilesX != 16 || floor.transform.localScale.x != 4f))
        {
            int previous = floor.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            Undo.RecordObject(floor, "Optimize supermarket floor");
            Undo.RecordObject(floor.transform, "Expand supermarket floor");
            floor.tilesX = floor.tilesZ = 16;
            floor.tileSpacing = new Vector3(1, 0, 1);
            floor.transform.localScale = new Vector3(4, 1, 4);
            floor.generateOnStart = false;
            BoxCollider collider = floor.GetComponent<BoxCollider>();
            if (collider != null)
            {
                Undo.RecordObject(collider, "Resize supermarket floor collider");
                collider.size = new Vector3(16, 0.025f, 16);
            }
            floor.Generate();
            Debug.Log("Frog Cart floor vertices: " + previous + " -> " + floor.GetComponent<MeshFilter>().sharedMesh.vertexCount + "; baked, no startup generation.");
        }
        if (level.Find("Market Expansion") == null)
        {
            Transform expansion = new GameObject("Market Expansion").transform;
            expansion.SetParent(level, false);
            Undo.RegisterCreatedObjectUndo(expansion.gameObject, "Expand market");
            GameObject fence = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "fence.fbx");
            GameObject bags = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "shelf-bags.fbx");
            GameObject freezer = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "freezers-standing.fbx");
            for (int side = -1; side <= 1; side += 2)
            {
                for (int section = 0; section < 5; section++)
                {
                    setup.PlaceModel(bags, new Vector3(side * 20f, 0.02f, 2 + section * 3f),
                        new Vector3(3, 3.5f, 3), Quaternion.identity, expansion);
                    setup.PlaceModel(fence, new Vector3(-18 + (side + 1) * 3f, 0.02f, -25 + section * 1.5f),
                        Vector3.one * 3, Quaternion.Euler(0, 90, 0), expansion);
                }
                for (int section = 0; section < 4; section++)
                    setup.PlaceModel(freezer, new Vector3(side * (9 + section * 3.5f), 0.02f, 25),
                        Vector3.one * 3, Quaternion.Euler(0, 180, 0), expansion);
            }
            foreach (Renderer renderer in expansion.GetComponentsInChildren<Renderer>())
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
        }
        setup.marketMaterial.enableInstancing = true;
        setup.foodMaterial.enableInstancing = true;
        setup.cart.maxSpeed = 18f;
        if (Mathf.Approximately(setup.cart.speedLimit, 10f)) setup.cart.speedLimit = 12f;
        setup.cart.speedLimit = Mathf.Clamp(setup.cart.speedLimit, 3f, 18f);
        FrogPauseMenu pause = level.GetComponent<FrogPauseMenu>();
        if (pause == null) pause = Undo.AddComponent<FrogPauseMenu>(level.gameObject);
        pause.trip = setup.trip;
        pause.art = level.GetComponent<ShoppingHUD>();
        WebPerformanceSettings performance = level.GetComponent<WebPerformanceSettings>();
        if (performance == null) performance = Undo.AddComponent<WebPerformanceSettings>(level.gameObject);
        performance.webPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        MarketBounds bounds = level.GetComponent<MarketBounds>();
        if (bounds == null) bounds = Undo.AddComponent<MarketBounds>(level.gameObject);
        bounds.trip = setup.trip;
        setup.trip.bounds = bounds;
        Effects(setup);
    }

    static void Wall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        Transform wall = parent.Find(name);
        if (wall == null) return;
        Undo.RecordObject(wall, "Expand market walls");
        wall.position = position;
        wall.localScale = size;
    }

    static Material EffectMaterial(string name, Color color)
    {
        string path = "Assets/Materials/FrogCart/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void Effects(FrogCartSceneSetup setup)
    {
        CartEffects effects = setup.cart.GetComponent<CartEffects>();
        if (effects == null) effects = Undo.AddComponent<CartEffects>(setup.cart.gameObject);
        effects.followCamera = setup.followCamera;
        Material skid = EffectMaterial("Skid Marks", new Color(0.14f, 0.12f, 0.09f, 0.55f));
        if (effects.leftSkid == null) effects.leftSkid = Trail(setup.cart.transform, "Left skid", -0.22f, skid);
        if (effects.rightSkid == null) effects.rightSkid = Trail(setup.cart.transform, "Right skid", 0.22f, skid);
        if (effects.dust == null)
        {
            GameObject dust = new GameObject("Cart dust and impacts");
            dust.transform.SetParent(setup.cart.transform, false);
            dust.transform.localPosition = new Vector3(0, 0.06f, -0.32f);
            dust.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            ParticleSystem particles = dust.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.maxParticles = 96;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new Color(0.75f, 0.67f, 0.43f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 30f;
            shape.radius = 0.15f;
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EffectMaterial("Cart Dust", Color.white);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            effects.dust = particles;
        }
        EditorUtility.SetDirty(effects);
    }

    static TrailRenderer Trail(Transform parent, string name, float side, Material material)
    {
        GameObject mark = new GameObject(name);
        mark.transform.SetParent(parent, false);
        mark.transform.localPosition = new Vector3(side, -0.02f, -0.1f);
        TrailRenderer trail = mark.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = 3f;
        trail.startWidth = 0.045f;
        trail.endWidth = 0.01f;
        trail.minVertexDistance = 0.12f;
        trail.emitting = false;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.startColor = Color.white;
        trail.endColor = new Color(1, 1, 1, 0);
        return trail;
    }
}
