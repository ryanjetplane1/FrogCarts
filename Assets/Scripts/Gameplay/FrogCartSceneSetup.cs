using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Owns scene construction only. Gameplay lives in the connected, focused components.
// The Editor tool bakes it; Awake also allows Play before baking without duplicating objects.
[DefaultExecutionOrder(-1000)]
public class FrogCartSceneSetup : MonoBehaviour
{
    public PlayerCart cart;
    public CartCamera followCamera;
    public GameObject shelfModel, fruitDisplayModel, breadDisplayModel, checkoutModel;
    public Material marketMaterial;
    [Header("Food pack")]
    public GameObject appleModel, loafModel, milkModel;
    public Material foodMaterial;
    public ShoppingTrip trip;
    [HideInInspector] public int sceneRevision;
    private PhysicsMaterial runtimeCartMaterial;
    private readonly List<Material> runtimeMaterials = new List<Material>();

    void Awake()
    {
        FrogCartLayers.ConfigureCollisionMatrix();
        if (trip == null) Build();
    }

    public void Build()
    {
        if (trip != null) return;
        if (cart == null || followCamera == null || shelfModel == null || checkoutModel == null || marketMaterial == null)
            throw new System.InvalidOperationException("Missing Frog Cart references. Use Frog Cart > Prepare Scene.");
        GameObject frogModel = Resources.Load<GameObject>("Frog/Frog");
        if (frogModel == null) throw new System.InvalidOperationException("Missing Assets/Resources/Frog/Frog.fbx.");

        cart.transform.SetParent(null, true);
        followCamera.transform.SetParent(null, true);
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        cart.transform.SetPositionAndRotation(new Vector3(0, 0.12f, -12), Quaternion.identity);
        cart.centerOfMassHeight = 0.08f;
        cart.steeringSpeed = 125f;
        cart.rollingResistance = 0.5f;
        cart.lateralFriction = 5.5f;
        cart.driftFriction = 0.65f;
        cart.playerControlled = false;
        cart.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.None;
        Collider cartCollider = cart.GetComponentInChildren<Collider>();
        if (cartCollider != null) cartCollider.sharedMaterial = CartPhysicsMaterial();
        foreach (Renderer renderer in cart.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = marketMaterial;
        followCamera.distance = 3f;
        followCamera.height = 0.8f;
        followCamera.targetHeight = 0.55f;
        followCamera.normalFOV = 65f;
        followCamera.mouseSensitivity = 0.1f;
        followCamera.speedZoom = 2f;
        followCamera.transform.position = new Vector3(0, 2, -16);

        Transform level = new GameObject("Shopping Trip").transform;
        level.SetParent(transform, false);
        trip = level.gameObject.AddComponent<ShoppingTrip>();
        trip.cart = cart;
        CartInventory inventory = cart.GetComponent<CartInventory>();
        if (inventory == null) inventory = cart.gameObject.AddComponent<CartInventory>();
        trip.inventory = inventory;
        trip.frog = CreateFrog(frogModel, level);
        trip.frog.cart = cart;
        trip.frog.trip = trip;
        trip.frog.followCamera = followCamera;
        followCamera.target = trip.frog.transform;
        followCamera.targetRigidbody = trip.frog.GetComponent<Rigidbody>();
        CartCrash crash = cart.GetComponent<CartCrash>();
        if (crash == null) crash = cart.gameObject.AddComponent<CartCrash>();
        crash.frog = trip.frog;
        level.gameObject.AddComponent<ShoppingHUD>().trip = trip;

        Material wall = MaterialFor("Market Walls", new Color(0.7f, 0.78f, 0.77f));
        Material green = MaterialFor("Checkout Green", new Color(0.16f, 0.6f, 0.28f));
        Material cardboard = MaterialFor("Cardboard", new Color(0.57f, 0.36f, 0.16f));
        Material blue = MaterialFor("Spill Blue", new Color(0.25f, 0.65f, 0.85f));
        Box("Back wall", new Vector3(0, 2, 19), new Vector3(38, 4, 0.3f), wall, level);
        Box("Front wall", new Vector3(0, 2, -19), new Vector3(38, 4, 0.3f), wall, level);
        Box("West wall", new Vector3(-19, 2, 0), new Vector3(0.3f, 4, 38), wall, level);
        Box("East wall", new Vector3(19, 2, 0), new Vector3(0.3f, 4, 38), wall, level);
        for (int aisle = 0; aisle < 3; aisle++)
        {
            float x = (aisle - 1) * 9f;
            for (int section = 0; section < 4; section++)
                PlaceModel(shelfModel, new Vector3(x, 0.02f, section * 3.1f - 3),
                    new Vector3(2.2f, 3.1f, 2.2f), Quaternion.identity, level);
            Sign(aisle == 0 ? "01  PRODUCE" : aisle == 1 ? "02  BAKERY" : "03  DAIRY", new Vector3(x, 4f, -5), level);
        }
        PlaceModel(fruitDisplayModel, new Vector3(-14, 0.02f, 13), Vector3.one * 3, Quaternion.identity, level);
        PlaceModel(breadDisplayModel, new Vector3(14, 0.02f, 13), Vector3.one * 3, Quaternion.identity, level);
        PlaceModel(checkoutModel, new Vector3(12, 0.02f, -14), Vector3.one * 3, Quaternion.Euler(0, 180, 0), level);
        GameObject zone = Box("Checkout painted zone", new Vector3(9, 0.04f, -13), new Vector3(4.5f, 0.05f, 5), green, level);
        RemoveCollider(zone);
        GameObject trigger = new GameObject("Checkout - stop here to deliver");
        trigger.transform.SetParent(level, false);
        trigger.transform.position = new Vector3(9, 1, -13);
        BoxCollider checkoutCollider = trigger.AddComponent<BoxCollider>();
        checkoutCollider.size = new Vector3(4.5f, 2, 5);
        checkoutCollider.isTrigger = true;
        trip.checkout = trigger.AddComponent<CheckoutZone>();
        trip.checkout.trip = trip;
        Sign("CHECKOUT\nSTOP IN THE GREEN ZONE", new Vector3(9, 3, -16), level);
        Sign("FROG CART\nA big shop for a little guy", new Vector3(0, 4.5f, 18.7f), level);
        for (int i = 0; i < 4; i++)
        {
            GameObject box = Box("Loose cardboard box", new Vector3(-14 + i * 0.8f, 0.4f, -7 + i),
                Vector3.one * 0.7f, cardboard, level);
            Rigidbody body = box.AddComponent<Rigidbody>();
            body.mass = 2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }
        GameObject spill = Box("Slippery spill", new Vector3(4.5f, 0.04f, 3), new Vector3(3, 0.04f, 4), blue, level);
        BoxCollider spillCollider = spill.GetComponent<BoxCollider>();
        spillCollider.isTrigger = true;
        spillCollider.size = new Vector3(1, 15, 1);
        spill.AddComponent<SlipperyFloor>();
        Sign("CAUTION\nWET FLOOR", new Vector3(4.5f, 1.2f, 6), level);
        trip.groceries = CreateGroceries(level);
        sceneRevision = 3;
    }

    FrogController CreateFrog(GameObject prefab, Transform parent)
    {
        GameObject frog = new GameObject("Frog");
        frog.transform.SetParent(parent, false);
        frog.transform.position = new Vector3(0.9f, 0.04f, -13);
        CapsuleCollider capsule = frog.AddComponent<CapsuleCollider>();
        capsule.height = 0.26f;
        capsule.radius = 0.085f;
        capsule.center = new Vector3(0, 0.13f, 0);
        Rigidbody body = frog.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.constraints = RigidbodyConstraints.FreezeRotation;
        FrogController controller = frog.AddComponent<FrogController>();
        Transform visual = new GameObject("Frog Visual Spring").transform;
        visual.SetParent(frog.transform, false);
        controller.visual = visual;
        GameObject rig = InstantiateModel(prefab, visual);
        rig.name = "Quaternius Frog Rig";
        rig.transform.localPosition = Vector3.zero;
        rig.transform.localRotation = prefab.transform.localRotation;
        rig.transform.localScale = prefab.transform.localScale;
        Animation clips = rig.GetComponentInChildren<Animation>();
        if (clips != null) clips.playAutomatically = false;
        FitFrogVisual(controller);
        foreach (Renderer renderer in rig.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = materials[i];
                Color color = source != null && source.HasProperty("_Color") ? source.GetColor("_Color") : new Color(0.35f, 0.7f, 0.15f);
                materials[i] = MaterialFor("Frog " + (source != null ? source.name : "Green"), color);
            }
            renderer.sharedMaterials = materials;
        }
        FrogRigAnimation animation = frog.AddComponent<FrogRigAnimation>();
        animation.frog = controller;
        animation.rig = rig.GetComponentInChildren<Animation>();
        animation.handleHang = frog.AddComponent<FrogHandleHang>();
        return controller;
    }

    public static void FitFrogVisual(FrogController frog)
    {
        if (frog == null || frog.visual == null) return;
        Transform scaleParent = frog.visual.Find("Frog Model Scale");
        if (scaleParent == null)
        {
            if (frog.visual.childCount == 0) return;
            Transform rig = frog.visual.GetChild(0);
            scaleParent = new GameObject("Frog Model Scale").transform;
            scaleParent.SetParent(frog.visual, false);
            rig.SetParent(scaleParent, false);
        }
        if (scaleParent.childCount == 0) return;
        Transform model = scaleParent.GetChild(0);
        GameObject source = Resources.Load<GameObject>("Frog/Frog");
        scaleParent.localPosition = Vector3.zero;
        scaleParent.localRotation = Quaternion.identity;
        scaleParent.localScale = Vector3.one;
        model.localPosition = Vector3.zero;
        model.localRotation = source != null ? source.transform.localRotation : Quaternion.identity;
        model.localScale = source != null ? source.transform.localScale : Vector3.one;
        foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            skin.updateWhenOffscreen = true;
        Bounds bounds = PosedBounds(model.gameObject);
        scaleParent.localScale = Vector3.one * (0.22f / Mathf.Max(0.0001f, bounds.size.y));
        bounds = PosedBounds(model.gameObject);
        scaleParent.position += frog.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    // Imported skin bounds may cover every animation and be far larger than the actual frog.
    static Bounds PosedBounds(GameObject model)
    {
        Bounds combined = new Bounds();
        bool initialized = false;
        foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh posed = new Mesh();
            skin.BakeMesh(posed, true);
            posed.RecalculateBounds();
            Bounds local = posed.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = local.center + Vector3.Scale(local.extents,
                    new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                point = skin.transform.TransformPoint(point);
                if (!initialized) { combined = new Bounds(point, Vector3.zero); initialized = true; }
                else combined.Encapsulate(point);
            }
            if (Application.isPlaying) Destroy(posed); else DestroyImmediate(posed);
        }
        return initialized ? combined : RendererBounds(model);
    }

    GroceryItem[] CreateGroceries(Transform parent)
    {
        List<GroceryItem> items = new List<GroceryItem>();
        Material[] materials = {
            MaterialFor("Apple Red", new Color(0.85f, 0.13f, 0.08f)),
            MaterialFor("Bread Gold", new Color(0.78f, 0.49f, 0.18f)),
            MaterialFor("Milk White", new Color(0.92f, 0.96f, 1f))
        };
        string[] names = { "Apples", "Bread", "Milk" };
        for (int aisle = 0; aisle < 3; aisle++)
        {
            float x = (aisle - 1) * 9f - 2f;
            for (int i = 0; i < 3; i++)
            {
                GameObject item = new GameObject(names[aisle] + " " + (i + 1));
                item.transform.SetParent(parent, false);
                item.transform.position = new Vector3(x, 0.35f, -3 + i * 4f);
                GameObject packedFood = FoodModel(names[aisle]);
                if (packedFood != null && foodMaterial != null)
                {
                    Bounds foodBounds = CreateFoodVisual(item, packedFood, aisle);
                    item.AddComponent<BoxCollider>().size = foodBounds.size;
                }
                else
                {
                MeshFilter source = aisle == 1 ? FindMesh(breadDisplayModel, "bread") :
                    aisle == 2 ? FindMesh(shelfModel, "carton") : null;
                GameObject visual;
                if (source != null)
                {
                    visual = new GameObject("Kenney grocery mesh");
                    visual.transform.SetParent(item.transform, false);
                    visual.transform.rotation = source.transform.rotation;
                    visual.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    visual.AddComponent<MeshRenderer>().sharedMaterial = marketMaterial;
                    Bounds initial = RendererBounds(visual);
                    float height = aisle == 1 ? 0.22f : 0.36f;
                    visual.transform.localScale = Vector3.one * (height / Mathf.Max(0.001f, initial.size.y));
                    Bounds scaled = RendererBounds(visual);
                    visual.transform.position += item.transform.position - scaled.center;
                }
                else
                {
                    // Fruit is merged into the display mesh; a separate simple apple is needed for pickup physics.
                    visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    visual.transform.SetParent(item.transform, false);
                    visual.transform.localScale = Vector3.one * 0.27f;
                    visual.GetComponent<Renderer>().sharedMaterial = materials[aisle];
                    RemoveCollider(visual);
                }
                item.AddComponent<BoxCollider>().size = RendererBounds(visual).size;
                }
                Rigidbody body = item.AddComponent<Rigidbody>();
                body.mass = aisle == 2 ? 3f : aisle == 1 ? 1f : 2f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                GroceryItem grocery = item.AddComponent<GroceryItem>();
                grocery.itemName = names[aisle];
                grocery.weight = body.mass;
                grocery.points = 100;
                items.Add(grocery);
            }
            Sign(names[aisle].ToUpperInvariant() + "\nE TO PICK UP", new Vector3(x, 1.5f, -4.5f), parent);
        }
        return items.ToArray();
    }

    GameObject FoodModel(string name)
    {
        return name == "Apples" ? appleModel : name == "Bread" ? loafModel : name == "Milk" ? milkModel : null;
    }

    Bounds CreateFoodVisual(GameObject item, GameObject prefab, int kind)
    {
        GameObject visual = InstantiateModel(prefab, item.transform);
        visual.name = "Food visual";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = prefab.transform.localRotation;
        visual.transform.localScale = prefab.transform.localScale;
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = foodMaterial;
        Bounds original = RendererBounds(visual);
        float desiredHeight = kind == 0 ? 0.27f : kind == 1 ? 0.22f : 0.36f;
        visual.transform.localScale *= desiredHeight / Mathf.Max(0.001f, original.size.y);
        Bounds bounds = RendererBounds(visual);
        visual.transform.position += item.transform.position - bounds.center;
        return RendererBounds(visual);
    }

    // Replace only the generated visual children; the existing grocery objects and references survive.
    public void UpgradeFoodVisuals()
    {
        if (trip == null || foodMaterial == null) return;
        foreach (GroceryItem item in trip.groceries)
        {
            GameObject prefab = FoodModel(item.itemName);
            if (prefab == null) continue;
            for (int i = item.transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = item.transform.GetChild(i).gameObject;
                if (child.name != "Sphere" && child.name != "Kenney grocery mesh" && child.name != "Food visual") continue;
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.DestroyObjectImmediate(child);
                else Destroy(child);
#else
                Destroy(child);
#endif
            }
            int kind = item.itemName == "Apples" ? 0 : item.itemName == "Bread" ? 1 : 2;
            Bounds bounds = CreateFoodVisual(item.gameObject, prefab, kind);
            BoxCollider collider = item.GetComponent<BoxCollider>();
            if (collider != null)
            {
                collider.center = item.transform.InverseTransformPoint(bounds.center);
                collider.size = bounds.size;
            }
        }
    }

    static MeshFilter FindMesh(GameObject model, string name)
    {
        if (model == null) return null;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            if (filter.name == name || filter.sharedMesh.name == name) return filter;
        return null;
    }

    public GameObject PlaceModel(GameObject prefab, Vector3 position, Vector3 scale, Quaternion rotation, Transform parent)
    {
        if (prefab == null) return null;
        GameObject model = InstantiateModel(prefab, parent);
        model.transform.SetPositionAndRotation(position, rotation);
        model.transform.localScale = scale;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = marketMaterial;
        Bounds bounds = RendererBounds(model);
        GameObject collision = new GameObject("Shelf collision");
        collision.transform.SetParent(model.transform, false);
        BoxCollider box = collision.AddComponent<BoxCollider>();
        Bounds localBounds = new Bounds(collision.transform.InverseTransformPoint(bounds.center), Vector3.zero);
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
            localBounds.Encapsulate(collision.transform.InverseTransformPoint(point));
        }
        box.center = localBounds.center;
        box.size = Vector3.Max(localBounds.size, Vector3.one * 0.02f);
        return model;
    }

    static GameObject InstantiateModel(GameObject prefab, Transform parent)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying) return (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
#endif
        return Instantiate(prefab, parent);
    }

    static Bounds RendererBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers.Length == 0 ? new Bounds(model.transform.position, Vector3.one) : renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static GameObject Box(string name, Vector3 position, Vector3 size, Material material, Transform parent)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    static void RemoveCollider(GameObject obj)
    {
        Collider collider = obj.GetComponent<Collider>();
        collider.enabled = false;
        if (Application.isPlaying) Destroy(collider);
        else DestroyImmediate(collider);
    }

    static void Sign(string message, Vector3 position, Transform parent)
    {
        GameObject sign = new GameObject(message.Replace('\n', ' '));
        sign.transform.SetParent(parent, false);
        sign.transform.position = position;
        sign.transform.rotation = Quaternion.identity;
        TextMeshPro text = sign.AddComponent<TextMeshPro>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 3.5f;
        text.text = message;
        text.alignment = TextAlignmentOptions.Center;
        text.transform.localScale = Vector3.one * 0.085f;
        text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.color = new Color(0.12f, 0.24f, 0.2f);
    }

#if UNITY_EDITOR
    static void EnsureMaterialFolder()
    {
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Materials"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "Materials");
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Materials/FrogCart"))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Materials", "FrogCart");
    }
#endif

    PhysicsMaterial CartPhysicsMaterial()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            const string path = "Assets/Materials/FrogCart/Cart Wheels.physicMaterial";
            PhysicsMaterial saved = UnityEditor.AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (saved != null) return saved;
            EnsureMaterialFolder();
            PhysicsMaterial created = NewCartPhysicsMaterial();
            UnityEditor.AssetDatabase.CreateAsset(created, path);
            return created;
        }
#endif
        runtimeCartMaterial = NewCartPhysicsMaterial();
        return runtimeCartMaterial;
    }

    static PhysicsMaterial NewCartPhysicsMaterial()
    {
        return new PhysicsMaterial("Cart Wheels") {
            dynamicFriction = 0.025f, staticFriction = 0.035f,
            frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f
        };
    }

    Material MaterialFor(string name, Color color)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            string path = "Assets/Materials/FrogCart/" + name.Replace('/', '_') + ".mat";
            Material saved = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved != null) return saved;
            Material created = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            EnsureMaterialFolder();
            UnityEditor.AssetDatabase.CreateAsset(created, path);
            return created;
        }
#endif
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        runtimeMaterials.Add(material);
        return material;
    }

    void OnDestroy()
    {
        foreach (Material material in runtimeMaterials) if (material != null) Destroy(material);
        if (runtimeCartMaterial != null) Destroy(runtimeCartMaterial);
    }
}
