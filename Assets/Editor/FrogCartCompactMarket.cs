using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Builds a compact, stocked supermarket from the Kenney packs already in Assets.</summary>
[InitializeOnLoad]
public static class FrogCartCompactMarket
{
    const string Market = "Assets/kenneys/kenny-market-kit/Models/FBX format/";
    const string Food = "Assets/kenneys/kenney_food-pack/Models/FBX format/";
    const string Furniture = "Assets/kenneys/kenney_funiture-kit/Models/FBX format/";
    const string Factory = "Assets/kenneys/kenney_factory-kit/Models/FBX format/";
    const string Prototype = "Assets/kenneys/kenney_prototype-kit/Models/FBX format/";
    const string City = "Assets/kenneys/kenney_city-kit-indust/Models/FBX format/";
    const string Road = "Assets/kenneys/kenney_city-road-kit/Models/FBX format/";
    const string Modular = "Assets/kenneys/kenney_modular-buildings/Models/FBX format/";
    const string Car = "Assets/kenneys/kenney_car-kit/Models/FBX format/";
    const string Building = "Assets/kenneys/kenney_building-kit/Models/FBX format/";
    const string RootName = "Compact Supermarket";
    const float HalfWidth = 22.25f;
    const float HalfDepth = 32.25f;

    static FrogCartCompactMarket()
    {
        EditorApplication.update += PollAuditRequest;
    }

    static void PollAuditRequest()
    {
        const string request = "Library/FrogCartMarketAudit.request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(request)) return;
        File.Delete(request);
        InspectInstalledAssets();
    }

    [MenuItem("Frog Cart/Inspect Market Assets")]
    public static void InspectInstalledAssets()
    {
        string[] paths = {
            Market + "shelf-boxes.fbx", Market + "shelf-bags.fbx", Market + "shelf-end.fbx",
            Market + "display-fruit.fbx", Market + "display-bread.fbx", Market + "freezer.fbx",
            Market + "freezers-standing.fbx", Market + "cash-register.fbx", Market + "shopping-cart.fbx",
            Market + "wall.fbx", Market + "wall-window.fbx", Market + "fence.fbx", Market + "wall-door-rotate.fbx",
            Food + "apple.fbx", Food + "banana.fbx", Food + "carrot.fbx", Food + "loaf.fbx",
            Food + "can.fbx", Food + "carton.fbx", Food + "bottle-oil.fbx", Food + "broccoli.fbx",
            Food + "cheese.fbx", Food + "bacon.fbx", Food + "Textures/colormap.png",
            Furniture + "cardboardBoxClosed.fbx", Furniture + "bookcaseOpen.fbx",
            Factory + "box-small.fbx", Factory + "box-large.fbx", Factory + "conveyor.fbx",
            Prototype + "door-sliding-double.fbx", City + "shipping-container-a.fbx",
            City + "building-a.fbx", Building + "wall-window-square.fbx", Building + "door-rotate-square-a.fbx",
            Road + "dumpster.fbx", Modular + "building-sample-house-a.fbx",
            Modular + "building-sample-tower-a.fbx", Car + "delivery.fbx"
        };
        List<string> report = new List<string> { "Frog Cart imported asset inspection", "Unity Editor: " + Application.unityVersion, "" };
        foreach (string path in paths)
        {
            if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                report.Add(texture == null ? "MISSING: " + path : "OK: " + path + " | texture=" + texture.width + " x " + texture.height);
                continue;
            }
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                report.Add("MISSING / not imported: " + path);
                continue;
            }
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = default;
            bool hasBounds = false;
            foreach (Renderer renderer in renderers)
            {
                Bounds local = renderer.localBounds;
                Vector3[] corners = BoundsCorners(local);
                for (int i = 0; i < corners.Length; i++)
                {
                    Vector3 point = renderer.transform.InverseTransformPoint(renderer.transform.TransformPoint(corners[i]));
                    point = model.transform.InverseTransformPoint(renderer.transform.TransformPoint(corners[i]));
                    if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                    else bounds.Encapsulate(point);
                }
            }
            int meshColliders = model.GetComponentsInChildren<MeshCollider>(true).Length;
            int boxColliders = model.GetComponentsInChildren<BoxCollider>(true).Length;
            report.Add("OK: " + path + " | renderers=" + renderers.Length +
                " | local bounds=" + (hasBounds ? bounds.ToString("F2") : "none") +
                " | mesh/box colliders=" + meshColliders + "/" + boxColliders);
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/frog-cart-market-assets.txt", report);
        Debug.Log("Frog Cart Kenney asset inspection saved to Logs/frog-cart-market-assets.txt");
    }

    public static void Apply(FrogCartSceneSetup setup, bool forceRebuild = false)
    {
        if (setup == null || setup.trip == null) return;
        GeometryTiler floor = UnityEngine.Object.FindFirstObjectByType<GeometryTiler>();
        if (floor == null || setup.trip.bounds == null)
            throw new InvalidOperationException("Compact Market requires the existing tiled floor and market bounds.");
        if (forceRebuild)
        {
            Transform old = setup.trip.transform.Find(RootName);
            if (old != null)
            {
                PreserveGameplayObjects(setup.trip, old);
                Undo.DestroyObjectImmediate(old.gameObject);
            }
        }
        if (setup.trip.transform.Find(RootName) != null) return;

        RequireModel(Market + "shelf-boxes.fbx");
        RequireModel(Market + "shelf-bags.fbx");
        RequireModel(Market + "freezers-standing.fbx");
        RequireModel(Market + "cash-register.fbx");
        RequireModel(Market + "shopping-cart.fbx");
        RequireModel(Market + "display-fruit.fbx");
        RequireModel(Market + "display-bread.fbx");
        foreach (string path in new[] { "apple", "banana", "carrot", "loaf", "can", "carton", "broccoli", "cheese", "bacon" })
            RequireModel(Food + path + ".fbx");

        RetireEarlierGeneratedWorld(setup.trip);
        ConfigureFloor(floor);
        setup.trip.bounds.halfSize = new Vector2(22.0f, 31.95f);
        setup.trip.bounds.maximumHeight = 8f;
        EditorUtility.SetDirty(setup.trip.bounds);

        GameObject rootObject = new GameObject(RootName);
        rootObject.transform.SetParent(setup.trip.transform, false);
        Undo.RegisterCreatedObjectUndo(rootObject, "Build compact supermarket");
        Transform root = rootObject.transform;
        Transform structure = Group("Structure", root);
        Transform entrance = Group("Entrance and Carts", root);
        Transform checkout = Group("Checkout", root);
        Transform aisles = Group("Grocery Aisles", root);
        Transform produce = Group("Produce and Bakery", root);
        Transform refrigeration = Group("Refrigeration", root);
        Transform household = Group("Household and Side Displays", root);
        Transform storage = Group("Storage and Staff Only", root);
        Transform promotions = Group("Promotional Displays", root);
        Transform decorations = Group("Signs and Details", root);
        Transform gameplay = Group("Gameplay Objects", root);

        Material wall = Solid("Compact Market Walls", new Color(0.72f, 0.76f, 0.70f));
        Material trim = Solid("Compact Market Deep Green Trim", new Color(0.13f, 0.29f, 0.22f));
        Material glass = Glass();
        Material floorMark = Solid("Aisle Marking", new Color(0.78f, 0.73f, 0.54f));
        Material checkoutGreen = Solid("Checkout Delivery Marker", new Color(0.18f, 0.56f, 0.32f));
        Material fruitMaterial = setup.foodMaterial;
        if (fruitMaterial == null) throw new InvalidOperationException("Food Palette is missing.");

        BuildShell(structure, wall, trim, glass);
        BuildEntrance(entrance, trim, wall, decorations);
        BuildCheckouts(setup, checkout, checkoutGreen, gameplay);
        BuildAisles(setup, aisles, decorations, floorMark, fruitMaterial);
        BuildProduce(setup, produce, fruitMaterial);
        BuildFreezers(setup, refrigeration, fruitMaterial);
        BuildHousehold(setup, household, fruitMaterial);
        BuildStorage(storage, trim, wall, decorations);
        BuildPromotions(setup, promotions, fruitMaterial);
        PlaceGameplayObjects(setup, gameplay);
        BuildLighting(structure);
        SmallExterior(structure, wall);
        ConfigureRendering();
        EditorUtility.SetDirty(setup);
        Debug.Log("Frog Cart: rebuilt the interior as a stocked 45 x 65m market with five clear aisles, produce, cold cases, checkout, carts, stockroom, staff entrance and a protected perimeter.");
    }

    // Kept only for older development snapshots; the finished level is now
    // saved directly in SampleScene and is not regenerated during Play.
    public static void RebuildCurrentScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before rebuilding the market.");
        if (SceneManager.GetActiveScene().path != FrogCartSceneTools.ScenePath)
            EditorSceneManager.OpenScene(FrogCartSceneTools.ScenePath);
        FrogCartSceneSetup setup = UnityEngine.Object.FindFirstObjectByType<FrogCartSceneSetup>();
        if (setup == null || setup.trip == null)
        {
            FrogCartSceneTools.PrepareScene();
            setup = UnityEngine.Object.FindFirstObjectByType<FrogCartSceneSetup>();
        }
        Apply(setup, true);
        PlaceShoppers(setup.trip.transform);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    static void ConfigureFloor(GeometryTiler floor)
    {
        Undo.RecordObject(floor, "Fit floor to compact supermarket");
        Undo.RecordObject(floor.transform, "Fit floor to compact supermarket");
        floor.tilesX = floor.tilesZ = 16;
        floor.tileSpacing = Vector3.one;
        floor.generateOnStart = false;
        floor.fitBoxCollider = true;
        floor.transform.localScale = new Vector3(2.8f, 1f, 4f);
        floor.Generate();
        // The tiled source plane is visually flat, but a paper-thin collider can
        // let the heavy cart tunnel through during its first physics steps.
        BoxCollider floorCollider = floor.GetComponent<BoxCollider>();
        if (floorCollider == null) floorCollider = Undo.AddComponent<BoxCollider>(floor.gameObject);
        MeshCollider importedFloorCollider = floor.GetComponent<MeshCollider>();
        if (importedFloorCollider != null) importedFloorCollider.enabled = false;
        floorCollider.center = new Vector3(0f, -0.125f, 0f);
        floorCollider.size = new Vector3(16f, 0.25f, 16f);
        floorCollider.isTrigger = false;
        EditorUtility.SetDirty(floorCollider);
        if (importedFloorCollider != null) EditorUtility.SetDirty(importedFloorCollider);
        EditorUtility.SetDirty(floor);
    }

    static void RetireEarlierGeneratedWorld(ShoppingTrip trip)
    {
        foreach (string name in new[] { "Store Shell and Exterior", "Market Expansion" })
        {
            Transform legacy = trip.transform.Find(name);
            if (legacy != null) Undo.DestroyObjectImmediate(legacy.gameObject);
        }
        Transform shoppers = trip.transform.Find("Giant Shoppers");
        if (shoppers != null) Undo.DestroyObjectImmediate(shoppers.gameObject);
        string[] oldFixtureNames = { "shelf-boxes", "shelf-bags", "display-fruit", "display-bread", "cash-register" };
        foreach (Transform child in trip.transform)
        {
            if (child.name == "Back wall" || child.name == "Front wall" || child.name == "West wall" || child.name == "East wall")
            {
                child.gameObject.SetActive(false);
                continue;
            }
            if (child.GetComponent<TextMesh>() != null)
            {
                child.gameObject.SetActive(false);
                continue;
            }
            if (child.GetComponent<GroceryItem>() != null || child.GetComponent<CheckoutZone>() != null ||
                child.GetComponent<SlipperyFloor>() != null) continue;
            if (Array.IndexOf(oldFixtureNames, child.name) >= 0 || child.name == "Checkout painted zone" ||
                child.name.StartsWith("FROG CART") || child.name.StartsWith("01  ") ||
                child.name.StartsWith("02  ") || child.name.StartsWith("03  ") || child.name == "CHECKOUT STOP IN THE GREEN ZONE")
                child.gameObject.SetActive(false);
        }
        foreach (Transform child in trip.transform)
        {
            GroceryItem item = child.GetComponent<GroceryItem>();
            if (item != null) item.transform.position = Vector3.zero;
        }
    }

    static void PreserveGameplayObjects(ShoppingTrip trip, Transform generatedRoot)
    {
        if (trip.checkout != null) trip.checkout.transform.SetParent(trip.transform, true);
        if (trip.groceries != null)
            foreach (GroceryItem item in trip.groceries)
                if (item != null) item.transform.SetParent(trip.transform, true);
        Transform gameplay = generatedRoot.Find("Gameplay Objects");
        if (gameplay == null) return;
        while (gameplay.childCount > 0) gameplay.GetChild(0).SetParent(trip.transform, true);
    }

    static void BuildShell(Transform parent, Material wall, Material trim, Material glass)
    {
        Transform walls = Group("Perimeter and Windows", parent);
        // Open, full-width entrance with tall clear panels flanking the doors.
        WallRun(walls, "South Front", true, -HalfDepth, -HalfWidth, HalfWidth, -3.25f, 3.25f, wall, trim, glass, true);
        WallRun(walls, "North Rear", true, HalfDepth, -HalfWidth, HalfWidth, 0f, 0f, wall, trim, glass, false);
        WallRun(walls, "West Side", false, -HalfWidth, -HalfDepth, HalfDepth, 0f, 0f, wall, trim, glass, false);
        WallRun(walls, "East Side", false, HalfWidth, -HalfDepth, HalfDepth, 0f, 0f, wall, trim, glass, false);
        Box("Roof and ceiling", new Vector3(0, 7.95f, 0), new Vector3(45f, 0.3f, 65f), wall, walls, false);
        for (int x = -2; x <= 2; x++)
            Box("Ceiling beam", new Vector3(x * 8.5f, 7.7f, 0), new Vector3(0.14f, 0.22f, 64.5f), trim, walls, false);
    }

    static void WallRun(Transform parent, string name, bool horizontal, float edge, float from, float to,
        float doorFrom, float doorTo, Material wall, Material trim, Material glass, bool front)
    {
        Transform run = Group(name, parent);
        float length = to - from;
        int sections = Mathf.CeilToInt(length / 6.4f);
        for (int i = 0; i < sections; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)sections);
            float b = Mathf.Lerp(from, to, (i + 1) / (float)sections);
            float center = (a + b) * 0.5f;
            float span = b - a - 0.12f;
            bool doorway = front && center > doorFrom - 3.2f && center < doorTo + 3.2f;
            Vector3 postPos = horizontal ? new Vector3(center, 3.85f, edge) : new Vector3(edge, 3.85f, center);
            Vector3 postSize = horizontal ? new Vector3(span, 7.6f, 0.35f) : new Vector3(0.35f, 7.6f, span);
            if (doorway)
            {
                if (!front || Mathf.Abs(center) > 3.25f)
                    Box("Entrance glazing", postPos, horizontal ? new Vector3(span, 5.7f, 0.08f) : new Vector3(0.08f, 5.7f, span), glass, run);
                Box("Entrance header", horizontal ? new Vector3(center, 6.8f, edge) : new Vector3(edge, 6.8f, center),
                    horizontal ? new Vector3(span, 1.65f, 0.35f) : new Vector3(0.35f, 1.65f, span), wall, run);
                if (!front || Mathf.Abs(center) > 3.25f)
                    Box("Low window sill", horizontal ? new Vector3(center, 0.42f, edge) : new Vector3(edge, 0.42f, center),
                        horizontal ? new Vector3(span, 0.84f, 0.35f) : new Vector3(0.35f, 0.84f, span), wall, run);
            }
            else if (!horizontal)
            {
                Box("Side window sill", new Vector3(edge, 0.38f, center), new Vector3(0.35f, 0.76f, span), wall, run);
                Box("Side window lintel", new Vector3(edge, 7.15f, center), new Vector3(0.35f, 0.9f, span), wall, run);
                GameObject window = Box("Collidable storefront window", new Vector3(edge, 3.9f, center),
                    new Vector3(0.07f, 5.3f, span), glass, run);
                window.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                window.GetComponent<Renderer>().receiveShadows = false;
            }
            else
            {
                Box("Store wall section", postPos, postSize, wall, run);
            }
            if (i > 0)
            {
                Vector3 p = horizontal ? new Vector3(a, 3.8f, edge) : new Vector3(edge, 3.8f, a);
                Box("Wall pier", p, horizontal ? new Vector3(0.22f, 7.6f, 0.42f) : new Vector3(0.42f, 7.6f, 0.22f), trim, run);
            }
        }
        if (front)
        {
            Vector3 position = horizontal ? new Vector3(0, 7.67f, edge) : new Vector3(edge, 7.67f, 0);
            Box("Entrance canopy fascia", position, horizontal ? new Vector3(6.5f, 0.34f, 0.65f) : new Vector3(0.65f, 0.34f, 6.5f), trim, run);
        }
        else if (!horizontal || Math.Abs(edge) < 0.01f)
        {
            // Store windows on both long sides and at the rear: glass is physically collidable.
            for (int pane = 0; pane < sections; pane++)
            {
                float center = Mathf.Lerp(from, to, (pane + 0.5f) / sections);
                Vector3 p = horizontal ? new Vector3(center, 3.4f, edge) : new Vector3(edge, 3.4f, center);
                Vector3 size = horizontal ? new Vector3(length / sections - 0.3f, 5.3f, 0.07f) : new Vector3(0.07f, 5.3f, length / sections - 0.3f);
                GameObject window = Box("Collidable storefront window", p, size, glass, run);
                Renderer renderer = window.GetComponent<Renderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }

    static void BuildEntrance(Transform parent, Material trim, Material wall, Transform signage)
    {
        GameObject cartPrefab = LoadModel(Market + "shopping-cart.fbx");
        for (int i = 0; i < 5; i++)
            FitModel(cartPrefab, new Vector3(-15f + i * 1.45f, 0.04f, -27.8f),
                new Vector3(1.0f, 1.0f, 1.45f), Quaternion.identity, parent, null, false, "Kenney Shopping Cart");
        Box("Cart corral side rail", new Vector3(-16.2f, 0.38f, -28.8f), new Vector3(0.12f, 0.75f, 4.2f), trim, parent);
        Box("Cart corral side rail", new Vector3(-7.6f, 0.38f, -28.8f), new Vector3(0.12f, 0.75f, 4.2f), trim, parent);
        Sign("FROG MART", new Vector3(0, 5.5f, -31.7f), 0.55f, trim, signage);
        Sign("ENTRANCE   -   CARTS", new Vector3(-11.5f, 2.2f, -31.7f), 0.2f, wall, signage);
        GameObject door = OptionalModel(Prototype + "door-sliding-double.fbx");
        if (door != null) FitModel(door, new Vector3(0, 0, -32.1f), new Vector3(6.0f, 2.45f, 0.22f),
            Quaternion.Euler(0f, 90f, 0f), parent, null, false, "Kenney Automatic Sliding Door");
    }

    static void BuildCheckouts(FrogCartSceneSetup setup, Transform parent, Material marker, Transform gameplay)
    {
        GameObject register = LoadModel(Market + "cash-register.fbx");
        GameObject conveyor = OptionalModel(Factory + "conveyor.fbx");
        for (int lane = 0; lane < 3; lane++)
        {
            float x = 9.0f + lane * 4.0f;
            FitModel(register, new Vector3(x, 0.02f, -25.8f), new Vector3(2.6f, 1.25f, 3.9f),
                Quaternion.Euler(0f, 180f, 0f), parent, null, true, "Kenney Checkout Register");
            if (conveyor != null)
                FitModel(conveyor, new Vector3(x, 0.02f, -22.5f), new Vector3(1.8f, 0.8f, 2.6f),
                    Quaternion.Euler(0f, 180f, 0f), parent, null, true, "Factory Conveyor Checkout Belt");
            Box("Checkout lane floor marking", new Vector3(x, 0.025f, -23.8f), new Vector3(2.8f, 0.025f, 9.2f), marker, parent, false);
        }
        Transform zone = setup.trip.checkout.transform;
        Undo.RecordObject(zone, "Move checkout delivery point into the entrance lane");
        zone.SetParent(gameplay, true);
        zone.position = new Vector3(14f, 0.8f, -18.2f);
        BoxCollider trigger = zone.GetComponent<BoxCollider>();
        trigger.center = Vector3.zero;
        trigger.size = new Vector3(7.4f, 2f, 5.2f);
        Sign("CHECKOUT   /   STOP HERE TO PAY", new Vector3(14f, 2.9f, -16.5f), 0.19f, marker, parent);
    }

    static void BuildAisles(FrogCartSceneSetup setup, Transform parent, Transform signage, Material marking, Material foodMaterial)
    {
        GameObject boxes = LoadModel(Market + "shelf-boxes.fbx");
        GameObject bags = LoadModel(Market + "shelf-bags.fbx");
        GameObject shelfEnd = OptionalModel(Market + "shelf-end.fbx");
        float[] centers = { -18.2f, -13.0f, -7.8f, -2.6f, 2.6f, 7.8f, 13.0f, 18.2f };
        float[] sections = { -13.0f, -10.7f, -8.4f, -6.1f, -3.8f, -1.5f, 0.8f, 3.1f, 5.4f, 7.7f, 10.0f, 12.3f, 14.6f };
        string[] themes = { "PRODUCE + PANTRY", "BAKERY + BREAKFAST", "SNACKS + DRINKS", "CANNED GOODS",
            "FROZEN MEALS", "HOUSEHOLD", "DRINKS + DAIRY", "TREATS" };
        string[] productSets = { "apple", "banana", "carrot", "broccoli", "loaf", "can", "carton", "bacon", "cheese" };
        int productIndex = 0;
        for (int row = 0; row < centers.Length; row++)
        {
            GameObject shelf = row % 2 == 0 ? boxes : bags;
            Sign("AISLE  " + (row + 1).ToString("00") + "   " + themes[row], new Vector3(centers[row], 3.35f, -15.1f), 0.22f, marking, signage);
            for (int section = 0; section < sections.Length; section++)
            {
                Vector3 position = new Vector3(centers[row], 0.015f, sections[section]);
                GameObject instance = setup.PlaceModel(shelf, position, Vector3.one * 2.7f,
                    Quaternion.Euler(0f, row % 2 == 0 ? 0f : 180f, 0f), parent);
                instance.name = themes[row].Split('+')[0].Trim() + " Stocked Shelf " + (section + 1).ToString("00");
                if (shelfEnd != null && (section == 0 || section == sections.Length - 1))
                    FitModel(shelfEnd, position + new Vector3(0f, 0f, section == 0 ? -1.8f : 1.8f),
                        new Vector3(1.6f, 2.1f, 1.2f), Quaternion.identity, parent, null, true, "Aisle End Display");
                // The market shelf models are already stocked. Kenney food models add varied, real produce and packages.
                string foodName = productSets[productIndex++ % productSets.Length];
                GameObject food = OptionalModel(Food + foodName + ".fbx");
                if (food != null)
                {
                    Vector3 itemPosition = new Vector3(centers[row] - 0.32f, 0.79f + (section % 2) * 0.38f, sections[section] - 0.66f);
                    PlaceFood(food, itemPosition, parent, foodMaterial, 0.36f + (section % 3) * 0.025f,
                        Quaternion.Euler(0f, ((section * 47 + row * 31) % 41) - 20f, 0f));
                    GameObject secondFood = OptionalModel(Food + productSets[productIndex++ % productSets.Length] + ".fbx");
                    if (secondFood != null)
                        PlaceFood(secondFood, itemPosition + new Vector3(0.54f, 0f, 0.1f), parent, foodMaterial,
                            0.31f, Quaternion.Euler(0f, (row * 67 + section * 19) % 360, 0f));
                }
            }
        }
        // The spill remains a hazard in a broad crossing instead of blocking a shelf or narrow lane.
        SlipperyFloor spill = UnityEngine.Object.FindFirstObjectByType<SlipperyFloor>();
        if (spill != null)
        {
            Undo.RecordObject(spill.transform, "Place caution spill at aisle intersection");
            spill.transform.position = new Vector3(4.8f, 0.04f, 21.0f);
            Transform sign = spill.transform.Find("Caution Sign");
            if (sign != null) sign.position = new Vector3(4.8f, 1.2f, 23.7f);
        }
    }

    static void BuildProduce(FrogCartSceneSetup setup, Transform parent, Material material)
    {
        GameObject fruit = LoadModel(Market + "display-fruit.fbx");
        GameObject bread = LoadModel(Market + "display-bread.fbx");
        FitModel(fruit, new Vector3(-10.6f, 0.02f, 25f), new Vector3(4.0f, 1.45f, 2.7f), Quaternion.identity, parent, null, true, "Kenney Produce Bin - Orchard Fruit");
        FitModel(fruit, new Vector3(-6.3f, 0.02f, 25f), new Vector3(4.0f, 1.45f, 2.7f), Quaternion.identity, parent, null, true, "Kenney Produce Bin - Vegetables");
        FitModel(bread, new Vector3(-2.0f, 0.02f, 25f), new Vector3(3.8f, 1.6f, 2.7f), Quaternion.identity, parent, null, true, "Kenney Bakery Display");
        string[] produce = { "apple", "banana", "carrot", "broccoli", "cheese", "loaf" };
        for (int i = 0; i < produce.Length; i++)
        {
            GameObject model = OptionalModel(Food + produce[i] + ".fbx");
            if (model == null) continue;
            float x = -11.3f + (i % 3) * 1.1f;
            float z = 23.8f + (i / 3) * 1.4f;
            PlaceFood(model, new Vector3(x, 0.85f, z), parent, material, 0.52f, Quaternion.Euler(0, i * 37f, 0));
        }
        Sign("FRESH PRODUCE", new Vector3(-8.5f, 3.0f, 29.0f), 0.28f, Solid("Produce Sign", new Color(0.3f, 0.65f, 0.25f)), parent);
        Sign("BAKERY", new Vector3(-2.0f, 3.0f, 29.0f), 0.25f, Solid("Bakery Sign", new Color(0.78f, 0.48f, 0.16f)), parent);
    }

    static void BuildFreezers(FrogCartSceneSetup setup, Transform parent, Material foodMaterial)
    {
        GameObject freezer = LoadModel(Market + "freezers-standing.fbx");
        GameObject caseModel = OptionalModel(Market + "freezer.fbx");
        for (int i = 0; i < 6; i++)
        {
            float x = -1.8f + i * 3.8f;
            FitModel(freezer, new Vector3(x, 0.02f, 28.5f), new Vector3(3.35f, 2.5f, 2.15f),
                Quaternion.Euler(0f, 180f, 0f), parent, null, true, "Kenney Frozen Food Case");
        }
        if (caseModel != null)
        {
            FitModel(caseModel, new Vector3(20.8f, 0.02f, -5f), new Vector3(2.3f, 2.8f, 3.1f), Quaternion.Euler(0, -90, 0), parent, null, true, "Wall Refrigerated Drinks");
            FitModel(caseModel, new Vector3(20.8f, 0.02f, 1f), new Vector3(2.3f, 2.8f, 3.1f), Quaternion.Euler(0, -90, 0), parent, null, true, "Wall Refrigerated Dairy");
            FitModel(caseModel, new Vector3(20.8f, 0.02f, 7f), new Vector3(2.3f, 2.8f, 3.1f), Quaternion.Euler(0, -90, 0), parent, null, true, "Wall Refrigerated Food");
        }
        string[] chilled = { "carton", "can", "cheese", "bacon", "bottle-oil", "banana" };
        for (int i = 0; i < chilled.Length; i++)
        {
            GameObject model = OptionalModel(Food + chilled[i] + ".fbx");
            if (model == null) continue;
            PlaceFood(model, new Vector3(19.7f, 1.25f + (i % 2) * 0.55f, -6.0f + (i / 2) * 5.2f), parent,
                foodMaterial, 0.4f, Quaternion.Euler(0, i * 41f, 0));
        }
        Sign("FROZEN  /  DAIRY  /  DRINKS", new Vector3(10.4f, 3.25f, 30.6f), 0.2f,
            Solid("Cold Section Sign", new Color(0.22f, 0.59f, 0.78f)), parent);
    }

    static void BuildHousehold(FrogCartSceneSetup setup, Transform parent, Material material)
    {
        GameObject shelf = LoadModel(Market + "shelf-bags.fbx");
        for (int i = 0; i < 4; i++)
        {
            float z = -8f + i * 4.2f;
            GameObject instance = setup.PlaceModel(shelf, new Vector3(-20.8f, 0.02f, z), Vector3.one * 2.5f,
                Quaternion.Euler(0, 90, 0), parent);
            instance.name = "Household Side Shelf " + (i + 1);
            instance = setup.PlaceModel(shelf, new Vector3(20.8f, 0.02f, z), Vector3.one * 2.5f,
                Quaternion.Euler(0, -90, 0), parent);
            instance.name = "Drinks Side Shelf " + (i + 1);
        }
        string[] items = { "carrot", "bottle-oil", "can", "broccoli", "cheese", "banana" };
        for (int i = 0; i < items.Length; i++)
        {
            GameObject model = OptionalModel(Food + items[i] + ".fbx");
            if (model == null) continue;
            float z = -8f + i * 2.2f;
            PlaceFood(model, new Vector3(i % 2 == 0 ? -19.5f : 19.5f, 0.62f + (i % 3) * 0.38f, z), parent,
                material, 0.36f, Quaternion.Euler(0, i * 63f, 0));
        }
        Material yellow = Solid("Wet Floor Warning Yellow", new Color(0.95f, 0.72f, 0.13f));
        Sign("HOUSEHOLD", new Vector3(-19.6f, 3.1f, -10.3f), 0.2f, yellow, parent);
        Sign("COLD DRINKS", new Vector3(19.4f, 3.1f, -10.3f), 0.2f, yellow, parent);
    }

    static void BuildStorage(Transform parent, Material trim, Material wall, Transform signage)
    {
        Transform stockroom = Group("Staff Stockroom", parent);
        Box("Stockroom West Wall", new Vector3(-21.7f, 1.55f, 25.5f), new Vector3(0.22f, 3.1f, 12.6f), wall, stockroom);
        Box("Stockroom Back Wall", new Vector3(-17.15f, 1.55f, 31.7f), new Vector3(9.1f, 3.1f, 0.22f), wall, stockroom);
        Box("Stockroom East Jamb", new Vector3(-12.6f, 1.55f, 28.9f), new Vector3(0.22f, 3.1f, 5.5f), wall, stockroom);
        Box("Staff Door Header", new Vector3(-12.6f, 2.9f, 24.9f), new Vector3(0.22f, 0.4f, 2.2f), trim, stockroom);
        GameObject box = OptionalModel(Furniture + "cardboardBoxClosed.fbx");
        GameObject industrialBox = OptionalModel(Factory + "box-large.fbx");
        for (int i = 0; i < 16; i++)
        {
            GameObject model = i % 3 == 0 && industrialBox != null ? industrialBox : box;
            if (model == null) continue;
            Vector3 p = new Vector3(-20.4f + (i % 4) * 1.35f, 0.15f + (i / 8) * 1.15f,
                21.6f + ((i / 4) % 2) * 1.15f);
            FitModel(model, p, new Vector3(1.05f, 0.85f, 0.9f), Quaternion.Euler(0, (i % 4) * 90f, 0), stockroom, null, true, "Stacked Stock Box");
        }
        GameObject staffDoor = OptionalModel(Building + "door-rotate-square-a.fbx");
        if (staffDoor != null) FitModel(staffDoor, new Vector3(-12.45f, 0.05f, 26.1f), new Vector3(2.0f, 2.7f, 0.2f),
            Quaternion.Euler(0f, 90f, 0f), stockroom, null, false, "Kenney Staff Only Door");
        Sign("STAFF ONLY", new Vector3(-12.2f, 2.2f, 25.8f), 0.2f, trim, signage);
        Sign("BACK STOCK", new Vector3(-17.2f, 3.35f, 30.9f), 0.2f, wall, signage);
    }

    static void BuildPromotions(FrogCartSceneSetup setup, Transform parent, Material material)
    {
        GameObject fruit = LoadModel(Market + "display-fruit.fbx");
        GameObject bread = LoadModel(Market + "display-bread.fbx");
        FitModel(fruit, new Vector3(-18.6f, 0.02f, -17.6f), new Vector3(2.3f, 1.4f, 2.0f), Quaternion.Euler(0, 90, 0), parent, null, true, "Seasonal Produce Endcap");
        FitModel(bread, new Vector3(-5.6f, 0.02f, -17.5f), new Vector3(2.4f, 1.5f, 2.1f), Quaternion.identity, parent, null, true, "Bakery Endcap");
        GameObject[] models = { OptionalModel(Food + "can.fbx"), OptionalModel(Food + "loaf.fbx"), OptionalModel(Food + "banana.fbx"), OptionalModel(Food + "bottle-oil.fbx") };
        for (int i = 0; i < models.Length; i++)
            if (models[i] != null) PlaceFood(models[i], new Vector3(-18.7f + i * 0.45f, 1f + (i % 2) * 0.22f, -17.5f), parent,
                material, 0.42f, Quaternion.Euler(0, i * 58f, 0));
        Sign("WEEKLY SPECIALS", new Vector3(-5.5f, 2.5f, -16.1f), 0.18f, Solid("Promo Sign Red", new Color(0.75f, 0.16f, 0.1f)), parent);
    }

    static void PlaceGameplayObjects(FrogCartSceneSetup setup, Transform gameplay)
    {
        Transform checkout = setup.trip.checkout.transform;
        checkout.SetParent(gameplay, true);
        foreach (GroceryItem item in setup.trip.groceries)
        {
            item.transform.SetParent(gameplay, true);
            int index = Array.IndexOf(setup.trip.groceries, item);
            float x = index / 3 == 0 ? -15.6f : index / 3 == 1 ? 0.0f : 10.4f;
            int section = index % 3;
            float z = 1.0f + section * 4.8f;
            item.transform.position = new Vector3(x, 0.36f, z);
            item.transform.rotation = Quaternion.Euler(0f, (index * 47) % 360, 0f);
        }
        setup.cart.transform.position = new Vector3(0f, 0.12f, -26.7f);
        setup.trip.frog.transform.position = new Vector3(0.85f, 0.04f, -28.0f);
        Rigidbody cartBody = setup.cart.GetComponent<Rigidbody>();
        if (cartBody == null) throw new InvalidOperationException("The saved shopping cart has no Rigidbody.");
        cartBody.position = setup.cart.transform.position;
        cartBody.rotation = Quaternion.identity;
        cartBody.linearVelocity = cartBody.angularVelocity = Vector3.zero;
        setup.followCamera.transform.position = new Vector3(0f, 2f, -32f);

        foreach (Transform child in setup.trip.transform)
        {
            if (child.GetComponent<Rigidbody>() == null || child.GetComponent<GroceryItem>() != null) continue;
            if (child.name == "Loose cardboard box")
            {
                Rigidbody body = child.GetComponent<Rigidbody>();
                int index = child.GetSiblingIndex() % 4;
                child.position = new Vector3(-17.1f + index * 0.55f, 0.35f + (index % 2) * 0.5f, 22.7f + (index / 2) * 0.7f);
                child.SetParent(gameplay, true);
                body.linearVelocity = body.angularVelocity = Vector3.zero;
            }
        }
    }

    public static void PlaceShoppers(Transform trip)
    {
        Transform people = trip.Find("Giant Shoppers");
        if (people == null) return;
        ShopperPatrol[] shoppers = people.GetComponentsInChildren<ShopperPatrol>(true);
        Vector3[][] routes = {
            Route(-15.9f, -15.3f, -9.5f, 18f), Route(-15.9f, -15.3f, -9.5f, 18f),
            Route(-5.5f, -4.9f, -9.5f, 18f), Route(-5.5f, -4.9f, -9.5f, 18f),
            Route(4.9f, 5.5f, -9.5f, 18f), Route(4.9f, 5.5f, -9.5f, 18f),
            Route(15.3f, 15.9f, -9.5f, 18f), Route(15.3f, 15.9f, -9.5f, 18f),
            Route(-17.5f, 17.5f, 20.2f, 20.8f), Route(-17.5f, 17.5f, -17.5f, -16.9f)
        };
        int routeIndex = 0;
        for (int i = 0; i < shoppers.Length; i++)
        {
            ShopperPatrol shopper = shoppers[i];
            if (shopper.stationary)
            {
                Vector3 station = shopper.displayName == "Cashier" ? new Vector3(14f, 0.03f, -28.3f) : new Vector3(-5.5f, 0.03f, -29.0f);
                shopper.transform.position = station;
                Vector3 look = shopper.displayName == "Cashier" ? new Vector3(14f, 0f, -22f) : Vector3.forward;
                shopper.transform.rotation = Quaternion.LookRotation(look);
                continue;
            }
            Vector3[] route = routes[routeIndex % routes.Length];
            shopper.waypoints = route;
            shopper.transform.position = route[(routeIndex % 2) * 2];
            routeIndex++;
            EditorUtility.SetDirty(shopper);
        }
    }

    static Vector3[] Route(float left, float right, float front, float back)
    {
        return new[] { new Vector3(left, 0.03f, front), new Vector3(right, 0.03f, front),
            new Vector3(right, 0.03f, back), new Vector3(left, 0.03f, back) };
    }

    static void BuildLighting(Transform parent)
    {
        Transform group = Group("Soft Store Lighting", parent);
        Material stripMaterial = Solid("Supermarket Light Diffuser", new Color(0.94f, 0.94f, 0.83f));
        stripMaterial.EnableKeyword("_EMISSION");
        stripMaterial.SetColor("_EmissionColor", new Color(1.1f, 1.05f, 0.82f));
        EditorUtility.SetDirty(stripMaterial);
        int[] lightXs = { -14, 0, 14 };
        int[] lightZs = { -20, -6, 9, 23 };
        foreach (int x in lightXs)
        foreach (int z in lightZs)
        {
            Vector3 position = new Vector3(x, 7.63f, z);
            Box("Ceiling Light Diffuser", position, new Vector3(4.1f, 0.08f, 0.55f), stripMaterial, group, false);
            GameObject holder = new GameObject("Soft Store Light");
            holder.transform.SetParent(group, false);
            holder.transform.position = position - Vector3.up * 0.22f;
            Light light = holder.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.96f, 0.87f);
            light.intensity = 0.85f;
            light.range = 18f;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.83f);
        RenderSettings.ambientEquatorColor = new Color(0.67f, 0.68f, 0.63f);
        RenderSettings.ambientGroundColor = new Color(0.4f, 0.42f, 0.37f);
        RenderSettings.ambientIntensity = 1.15f;
        RenderSettings.fog = false;
    }

    static void SmallExterior(Transform parent, Material material)
    {
        Transform outside = Group("Visible Storefront and Loading Area", parent);
        GameObject container = OptionalModel(City + "shipping-container-a.fbx");
        if (container != null)
            FitModel(container, new Vector3(9f, 0.02f, 35f), new Vector3(7.0f, 3.0f, 2.8f), Quaternion.identity,
                outside, null, false, "Small Loading Container");
        GameObject dumpster = OptionalModel(Road + "dumpster.fbx");
        if (dumpster != null)
            FitModel(dumpster, new Vector3(14.0f, 0.02f, 35f), new Vector3(2.6f, 2.0f, 2.1f), Quaternion.identity,
                outside, null, false, "City Kit Loading Dumpster");
        Box("Entrance Threshold", new Vector3(0, 0.025f, -32.35f), new Vector3(6.5f, 0.05f, 0.75f), material, outside, false);
    }

    static void ConfigureRendering()
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.GetComponentInParent<Rigidbody>() != null) continue;
            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) |
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (renderer.sharedMaterial == null || renderer.sharedMaterial.renderQueue < 3000)
                flags |= StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
        }
    }

    static GameObject FitModel(GameObject prefab, Vector3 position, Vector3 targetSize, Quaternion rotation,
        Transform parent, Material overrideMaterial, bool collider, string instanceName)
    {
        if (prefab == null) return null;
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = instanceName;
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        instance.transform.localScale = prefab.transform.localScale;
        Bounds before = RendererBounds(instance);
        instance.transform.rotation = rotation;
        Vector3 right = rotation * Vector3.right;
        Vector3 forward = rotation * Vector3.forward;
        Vector3 targetLocal = new Vector3(
            Mathf.Abs(right.x) * targetSize.x + Mathf.Abs(right.z) * targetSize.z,
            targetSize.y,
            Mathf.Abs(forward.x) * targetSize.x + Mathf.Abs(forward.z) * targetSize.z);
        Vector3 ratio = new Vector3(targetLocal.x / Mathf.Max(0.001f, before.size.x),
            targetLocal.y / Mathf.Max(0.001f, before.size.y), targetLocal.z / Mathf.Max(0.001f, before.size.z));
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale, ratio);
        Bounds after = RendererBounds(instance);
        instance.transform.position += position - new Vector3(after.center.x, after.min.y, after.center.z);
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            if (overrideMaterial != null) renderer.sharedMaterial = overrideMaterial;
        if (collider) FitStaticCollider(instance, RendererBounds(instance));
        return instance;
    }

    static Vector3 RotatedDimensions(Quaternion rotation, Vector3 localSize)
    {
        Vector3 right = rotation * Vector3.right;
        Vector3 up = rotation * Vector3.up;
        Vector3 forward = rotation * Vector3.forward;
        return new Vector3(Mathf.Abs(right.x) * localSize.x + Mathf.Abs(forward.x) * localSize.z,
            Mathf.Abs(up.y) * localSize.y,
            Mathf.Abs(right.z) * localSize.x + Mathf.Abs(forward.z) * localSize.z);
    }

    static void FitStaticCollider(GameObject instance, Bounds bounds)
    {
        Collider[] colliders = instance.GetComponentsInChildren<Collider>(true);
        if (colliders.Length > 0) return;
        Transform collision = new GameObject("Fitted Display Collider").transform;
        collision.SetParent(instance.transform, false);
        BoxCollider box = collision.gameObject.AddComponent<BoxCollider>();
        box.center = collision.InverseTransformPoint(bounds.center);
        Vector3[] points = BoundsCorners(bounds);
        Bounds local = new Bounds(collision.InverseTransformPoint(points[0]), Vector3.zero);
        for (int i = 1; i < points.Length; i++) local.Encapsulate(collision.InverseTransformPoint(points[i]));
        box.center = local.center;
        box.size = Vector3.Max(local.size, Vector3.one * 0.02f);
        FrogCartLayers.Assign(instance, FrogCartLayers.World);
    }

    static GameObject PlaceFood(GameObject prefab, Vector3 position, Transform parent, Material material,
        float height, Quaternion rotation)
    {
        if (prefab == null) return null;
        GameObject food = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        food.name = prefab.name.Replace("(Clone)", "Kenney Food");
        food.transform.SetPositionAndRotation(position, rotation);
        food.transform.localScale = prefab.transform.localScale;
        foreach (Renderer renderer in food.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
        Bounds original = RendererBounds(food);
        float scale = height / Mathf.Max(0.001f, original.size.y);
        food.transform.localScale *= scale;
        Bounds scaled = RendererBounds(food);
        food.transform.position += position - new Vector3(scaled.center.x, scaled.min.y + height * 0.5f, scaled.center.z);
        foreach (Renderer renderer in food.GetComponentsInChildren<Renderer>(true))
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return food;
    }

    static Bounds RendererBounds(GameObject gameObject)
    {
        Renderer[] renderers = gameObject.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("Kenney model has no rendered geometry: " + gameObject.name);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static void Sign(string text, Vector3 position, float size, Material material, Transform parent)
    {
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Store Sign Board - " + text;
        board.transform.SetParent(parent, false);
        board.transform.position = position;
        board.transform.localScale = new Vector3(Mathf.Max(1.4f, text.Length * size * 0.65f), 0.42f, 0.08f);
        board.GetComponent<Renderer>().sharedMaterial = material;
        board.GetComponent<Collider>().enabled = false;
        GameObject textObject = new GameObject("Sign Text");
        textObject.transform.SetParent(board.transform, false);
        textObject.transform.localPosition = new Vector3(0, 0, -0.05f);
        textObject.transform.localRotation = Quaternion.identity;
        TextMeshPro label = textObject.AddComponent<TextMeshPro>();
        label.font = TMP_Settings.defaultFontAsset;
        label.text = text;
        label.fontSize = 4.2f;
        label.transform.localScale = Vector3.one * size * 0.8f;
        label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static GameObject Box(string name, Vector3 position, Vector3 size, Material material, Transform parent, bool collider = true)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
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
        material.SetFloat("_Smoothness", 0.1f);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material Glass()
    {
        Material material = Solid("Compact Market Window Glass", new Color(0.68f, 0.86f, 0.9f, 0.12f));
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

    static Transform Group(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    static GameObject LoadModel(string path)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null) throw new InvalidOperationException("Required Kenney model missing or not imported: " + path);
        if (model.GetComponentsInChildren<Renderer>(true).Length == 0)
            throw new InvalidOperationException("Model contains no renderable meshes: " + path);
        return model;
    }

    static GameObject OptionalModel(string path)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        return model != null && model.GetComponentsInChildren<Renderer>(true).Length > 0 ? model : null;
    }

    static void RequireModel(string path) { LoadModel(path); }
    static Vector3[] BoundsCorners(Bounds bounds)
    {
        Vector3[] points = new Vector3[8];
        for (int i = 0; i < points.Length; i++)
            points[i] = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        return points;
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/FrogCart")) AssetDatabase.CreateFolder("Assets/Materials", "FrogCart");
    }
}
