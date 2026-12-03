using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Scene authoring only: keep the original playable objects while adding a large, windowed store.
public static class FrogCartWorldUpgrade
{
    const string Market = "Assets/kenneys/kenny-market-kit/Models/FBX format/";
    const string Modular = "Assets/kenneys/kenney_modular-buildings/Models/FBX format/";
    const string Building = "Assets/kenneys/kenney_building-kit/Models/FBX format/";
    const string GroupName = "Store Shell and Exterior";

    public static void Apply(FrogCartSceneSetup setup)
    {
        if (setup == null || setup.trip == null) return;
        ExpandExistingFloor(setup);
        foreach (string name in new[] { "Back wall", "Front wall", "West wall", "East wall" })
        {
            Transform original = setup.trip.transform.Find(name);
            if (original == null) continue;
            Undo.RecordObject(original.gameObject, "Use windowed store walls");
            original.gameObject.SetActive(false);
        }
        ConfigureAmbient();
        if (setup.trip.transform.Find(GroupName) != null) return;
        Transform group = new GameObject(GroupName).transform;
        group.SetParent(setup.trip.transform, false);
        Undo.RegisterCreatedObjectUndo(group.gameObject, "Build large windowed supermarket");

        Material wall = Solid("Store Cream Walls", new Color(0.73f, 0.76f, 0.68f));
        Material trim = Solid("Store Green Trim", new Color(0.12f, 0.29f, 0.22f));
        Material ceiling = Solid("Store Ceiling", new Color(0.72f, 0.75f, 0.72f));
        Material glass = Glass();
        Transform shell = Child("Windowed Store Shell", group);
        BuildWindowWall(shell, false, -50f, wall, trim, glass);
        BuildWindowWall(shell, false, 50f, wall, trim, glass);
        BuildWindowWall(shell, true, -50f, wall, trim, glass);
        BuildWindowWall(shell, true, 50f, wall, trim, glass);
        Box("Supermarket Roof", new Vector3(0, 8.22f, 0), new Vector3(101, 0.35f, 101), ceiling, shell);
        for (int i = -1; i <= 1; i++)
            Box("Ceiling support beam", new Vector3(i * 28f, 7.87f, 0), new Vector3(0.28f, 0.35f, 100), trim, shell);
        Lighting(group);
        StockAisles(setup, group);
        Outside(group);
        foreach (Renderer renderer in group.GetComponentsInChildren<Renderer>())
        {
            StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (renderer.sharedMaterial == null || renderer.sharedMaterial.renderQueue < 3000)
                flags |= StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
            if (renderer.sharedMaterial != null) renderer.sharedMaterial.enableInstancing = true;
        }
        Debug.Log("Frog Cart: expanded the store to 100m, added collidable windows, roof, nine ceiling lights, stocked aisles and exterior buildings.");
    }

    static void ExpandExistingFloor(FrogCartSceneSetup setup)
    {
        GeometryTiler floor = Object.FindFirstObjectByType<GeometryTiler>();
        if (floor != null)
        {
            bool changed = floor.tilesX != 16 || floor.tilesZ != 16 ||
                !Mathf.Approximately(floor.transform.localScale.x, 6.5f);
            Undo.RecordObject(floor, "Expand giant supermarket floor");
            Undo.RecordObject(floor.transform, "Expand giant supermarket floor");
            floor.tilesX = floor.tilesZ = 16;
            floor.tileSpacing = new Vector3(1, 0, 1);
            floor.transform.localScale = new Vector3(6.5f, 1, 6.5f);
            floor.generateOnStart = false;
            if (changed) floor.Generate();
            EditorUtility.SetDirty(floor);
        }
        if (setup.trip.bounds != null)
        {
            Undo.RecordObject(setup.trip.bounds, "Expand supermarket safety bounds");
            setup.trip.bounds.halfSize = new Vector2(49.55f, 49.55f);
            setup.trip.bounds.maximumHeight = 8f;
            EditorUtility.SetDirty(setup.trip.bounds);
        }
    }

    // Glass remains a physical barrier. The opaque wall is genuinely absent at each opening.
    static void BuildWindowWall(Transform parent, bool eastWest, float edge, Material wall, Material trim, Material glass)
    {
        Transform side = Child((eastWest ? "Side " : "End ") + edge, parent);
        Vector3 sillSize = eastWest ? new Vector3(0.3f, 0.45f, 100) : new Vector3(100, 0.45f, 0.3f);
        Vector3 sillPosition = eastWest ? new Vector3(edge, 0.225f, 0) : new Vector3(0, 0.225f, edge);
        Box("Low window sill", sillPosition, sillSize, wall, side);
        Vector3 topPosition = eastWest ? new Vector3(edge, 7.15f, 0) : new Vector3(0, 7.15f, edge);
        Vector3 topSize = eastWest ? new Vector3(0.3f, 1.7f, 100) : new Vector3(100, 1.7f, 0.3f);
        Box("Upper window lintel", topPosition, topSize, wall, side);
        for (int column = 0; column <= 10; column++)
        {
            float along = -50 + column * 10f;
            Vector3 position = eastWest ? new Vector3(edge, 3.4f, along) : new Vector3(along, 3.4f, edge);
            Vector3 size = eastWest ? new Vector3(0.4f, 5.9f, 0.45f) : new Vector3(0.45f, 5.9f, 0.4f);
            Box("Window column", position, size, trim, side);
        }
        for (int window = 0; window < 10; window++)
        {
            float along = -45 + window * 10f;
            Vector3 position = eastWest ? new Vector3(edge, 3.375f, along) : new Vector3(along, 3.375f, edge);
            Vector3 size = eastWest ? new Vector3(0.08f, 5.85f, 9.55f) : new Vector3(9.55f, 5.85f, 0.08f);
            GameObject pane = Box("Collidable clear window", position, size, glass, side);
            Renderer renderer = pane.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Vector3 railPosition = position + Vector3.up * 0.05f;
            Vector3 railSize = eastWest ? new Vector3(0.12f, 0.055f, 9.55f) : new Vector3(9.55f, 0.055f, 0.12f);
            Box("Window crossbar", railPosition, railSize, trim, side);
        }
    }

    static void Lighting(Transform parent)
    {
        Transform lighting = Child("Interior Lights", parent);
        Material fixture = Solid("Ceiling Fixture", new Color(0.85f, 0.89f, 0.82f));
        fixture.EnableKeyword("_EMISSION");
        fixture.SetColor("_EmissionColor", new Color(1.3f, 1.35f, 1.15f));
        EditorUtility.SetDirty(fixture);
        for (int x = -1; x <= 1; x++)
        for (int z = -1; z <= 1; z++)
        {
            Vector3 position = new Vector3(x * 32, 7.55f, z * 32);
            GameObject strip = Box("Fluorescent ceiling strip", position, new Vector3(5.5f, 0.1f, 0.7f), fixture, lighting, false);
            GameObject lamp = new GameObject("Soft supermarket light");
            lamp.transform.SetParent(strip.transform, true);
            lamp.transform.position = position - Vector3.up * 0.15f;
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.96f, 0.85f);
            light.intensity = 1.35f;
            light.range = 31f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
        }
    }

    static void ConfigureAmbient()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.7f, 0.75f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.58f, 0.61f, 0.58f);
        RenderSettings.ambientGroundColor = new Color(0.4f, 0.42f, 0.36f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.78f);
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 190f;
    }

    static void StockAisles(FrogCartSceneSetup setup, Transform parent)
    {
        Transform stock = Child("Outer Stocked Aisles", parent);
        GameObject boxes = AssetDatabase.LoadAssetAtPath<GameObject>(Market + "shelf-boxes.fbx");
        GameObject bags = AssetDatabase.LoadAssetAtPath<GameObject>(Market + "shelf-bags.fbx");
        GameObject fruit = AssetDatabase.LoadAssetAtPath<GameObject>(Market + "display-fruit.fbx");
        GameObject bread = AssetDatabase.LoadAssetAtPath<GameObject>(Market + "display-bread.fbx");
        // Keep the tested x=4.5 corridor and human patrol corridors at x=30..38 clear.
        float[] aisles = { -42f, -26f, 14f, 26f, 42f };
        for (int aisle = 0; aisle < aisles.Length; aisle++)
        {
            for (int section = 0; section < 5; section++)
                setup.PlaceModel(aisle % 2 == 0 ? boxes : bags,
                    new Vector3(aisles[aisle], 0.02f, -34 + section * 3.2f),
                    new Vector3(3, 3.7f, 3), Quaternion.identity, stock);
            for (int section = 0; section < 3; section++)
                setup.PlaceModel(aisle % 2 == 0 ? bags : boxes,
                    new Vector3(aisles[aisle], 0.02f, 20 + section * 3.2f),
                    new Vector3(3, 3.7f, 3), Quaternion.identity, stock);
        }
        GameObject freezer = AssetDatabase.LoadAssetAtPath<GameObject>(Market + "freezers-standing.fbx");
        for (int cabinet = 0; cabinet < 13; cabinet++)
            setup.PlaceModel(freezer, new Vector3(-42 + cabinet * 7f, 0.02f, 44),
                Vector3.one * 3.4f, Quaternion.Euler(0, 180, 0), stock);
        foreach (float x in new[] { -42f, -26f, 26f, 42f })
        {
            setup.PlaceModel(fruit, new Vector3(x, 0.02f, -40), Vector3.one * 4, Quaternion.identity, stock);
            setup.PlaceModel(bread, new Vector3(x, 0.02f, 31), Vector3.one * 4, Quaternion.Euler(0, 180, 0), stock);
        }
    }

    static void Outside(Transform parent)
    {
        Transform outside = Child("Outside Neighborhood", parent);
        Material ground = Solid("Outside Pavement", new Color(0.31f, 0.34f, 0.32f));
        Material grass = Solid("Outside Grass", new Color(0.24f, 0.43f, 0.2f));
        Material road = Solid("Outside Road", new Color(0.15f, 0.18f, 0.18f));
        Box("Exterior ground", new Vector3(0, -0.22f, 0), new Vector3(210, 0.25f, 210), ground, outside, false);
        Box("East street", new Vector3(60, -0.08f, 0), new Vector3(8, 0.04f, 180), road, outside, false);
        Box("West street", new Vector3(-60, -0.08f, 0), new Vector3(8, 0.04f, 180), road, outside, false);
        Box("Front street", new Vector3(0, -0.08f, -60), new Vector3(180, 0.04f, 8), road, outside, false);
        Box("Rear green strip", new Vector3(0, -0.07f, 57), new Vector3(102, 0.05f, 8), grass, outside, false);
        Material modular = Palette("Neighborhood Modular Palette", Modular + "Textures/colormap.png");
        Material building = Palette("Neighborhood Building Palette", Building + "Textures/colormap.png");
        string[] houses = { "building-sample-house-a", "building-sample-house-b", "building-sample-house-c" };
        for (int side = -1; side <= 1; side += 2)
        for (int house = 0; house < 5; house++)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Modular + houses[house % houses.Length] + ".fbx");
            FittedModel(model, new Vector3(side * 77f, 0, -42 + house * 21f),
                new Vector3(13, 9 + house % 2 * 3, 14), Quaternion.Euler(0, side < 0 ? 90 : -90, 0), modular, outside);
        }
        GameObject tower = AssetDatabase.LoadAssetAtPath<GameObject>(Modular + "building-sample-tower-a.fbx");
        FittedModel(tower, new Vector3(-33, 0, 78), new Vector3(17, 24, 17), Quaternion.identity, modular, outside);
        FittedModel(tower, new Vector3(33, 0, 78), new Vector3(16, 19, 16), Quaternion.identity, modular, outside);
        // The second building pack supplies actual facade/roof/floor modules for nearby shops.
        foreach (float x in new[] { -30f, 0f, 30f }) BuildPavilion(new Vector3(x, 0, -77), building, outside);
    }

    static void BuildPavilion(Vector3 center, Material palette, Transform parent)
    {
        Transform shop = Child("Building Kit roadside shop", parent);
        GameObject wall = AssetDatabase.LoadAssetAtPath<GameObject>(Building + "wall-window-wide-square-detailed.fbx");
        GameObject roof = AssetDatabase.LoadAssetAtPath<GameObject>(Building + "roof-flat-center.fbx");
        GameObject floor = AssetDatabase.LoadAssetAtPath<GameObject>(Building + "floor.fbx");
        FittedModel(wall, center + new Vector3(0, 0, 5), new Vector3(14, 6, 0.35f), Quaternion.identity, palette, shop);
        FittedModel(wall, center + new Vector3(-7, 0, 0), new Vector3(0.35f, 6, 10), Quaternion.Euler(0, 90, 0), palette, shop);
        FittedModel(wall, center + new Vector3(7, 0, 0), new Vector3(0.35f, 6, 10), Quaternion.Euler(0, 90, 0), palette, shop);
        FittedModel(roof, center + Vector3.up * 6, new Vector3(15, 0.35f, 11), Quaternion.identity, palette, shop);
        FittedModel(floor, center, new Vector3(14, 0.15f, 10), Quaternion.identity, palette, shop);
    }

    static void FittedModel(GameObject prefab, Vector3 bottom, Vector3 size, Quaternion rotation, Material material, Transform parent)
    {
        if (prefab == null) return;
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.transform.SetPositionAndRotation(bottom, rotation);
        Bounds bounds = BoundsOf(instance);
        Vector3 ratio = new Vector3(size.x / Mathf.Max(0.001f, bounds.size.x),
            size.y / Mathf.Max(0.001f, bounds.size.y), size.z / Mathf.Max(0.001f, bounds.size.z));
        Vector3 right = Abs(instance.transform.right), up = Abs(instance.transform.up), forward = Abs(instance.transform.forward);
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale,
            new Vector3(Vector3.Dot(right, ratio), Vector3.Dot(up, ratio), Vector3.Dot(forward, ratio)));
        bounds = BoundsOf(instance);
        instance.transform.position += bottom - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
    }

    static Bounds BoundsOf(GameObject instance)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(instance.transform.position, Vector3.one);
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
    static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    static Transform Child(string name, Transform parent)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }
    static GameObject Box(string name, Vector3 position, Vector3 size, Material material, Transform parent, bool collider = true)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }
    static Material Solid(string name, Color color)
    {
        EnsureFolder();
        string path = "Assets/Materials/FrogCart/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.15f);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }
    static Material Palette(string name, string texturePath)
    {
        Material material = Solid(name, Color.white);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        EditorUtility.SetDirty(material);
        return material;
    }
    static Material Glass()
    {
        Material material = Solid("Store Window Glass", new Color(0.65f, 0.85f, 0.91f, 0.09f));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetShaderPassEnabled("ShadowCaster", false);
        material.renderQueue = 3000;
        EditorUtility.SetDirty(material);
        return material;
    }
    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/FrogCart")) AssetDatabase.CreateFolder("Assets/Materials", "FrogCart");
    }
}
