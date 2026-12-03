using System;
using UnityEditor;
using UnityEngine;

// The installed models contain genuine six-bone rigs and 32 supplied animation clips.
public class FrogCartShopperImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/kenneys/kenney_mini-characters/Models/FBX format/character-", StringComparison.Ordinal)) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
    }
}

public static class FrogCartShopperSetup
{
    const string Pack = "Assets/kenneys/kenney_mini-characters/Models/FBX format/";

    public static void Apply(FrogCartSceneSetup setup)
    {
        if (setup == null || setup.trip == null || setup.trip.transform.Find("Giant Shoppers") != null) return;
        string[] variants = { "female-a", "male-b", "female-c", "male-d", "female-e", "male-f", "male-a", "female-b", "male-e", "female-f", "male-c", "female-d" };
        foreach (string variant in variants) ConfigureImporter(Pack + "character-" + variant + ".fbx");
        Material palette = Palette();
        Transform group = new GameObject("Giant Shoppers").transform;
        group.SetParent(setup.trip.transform, false);
        Undo.RegisterCreatedObjectUndo(group.gameObject, "Add giant human shoppers");
        Vector3[][] routes = {
            Route(-36, -30, -12, -4), Route(-38, -31, 0, 8), Route(-38, -32, 10, 18),
            Route(31, 37, -12, -4), Route(32, 39, 0, 8), Route(31, 38, 10, 18),
            Route(-14, -4, 34, 40), Route(4, 14, 34, 40), Route(-15, -13, 1, 8), Route(12, 15, 1, 9)
        };
        for (int i = 0; i < variants.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "character-" + variants[i] + ".fbx");
            if (prefab == null) throw new InvalidOperationException("Mini Characters model missing: " + variants[i]);
            GameObject person = new GameObject(i == routes.Length ? "Cashier - giant human" : i == routes.Length + 1 ? "Greeter - giant human" : "Shopper " + (i + 1) + " - giant human");
            person.transform.SetParent(group, false);
            person.transform.position = i < routes.Length ? routes[i][i % 4] : i == routes.Length ? new Vector3(14, 0.03f, -15) : new Vector3(-14, 0.03f, -27);
            float height = 1.85f + (i % 4) * 0.06f;
            Transform scaleParent = new GameObject("Human visual scale").transform;
            scaleParent.SetParent(person.transform, false);
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scaleParent);
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = prefab.transform.localRotation;
            rig.transform.localScale = prefab.transform.localScale;
            Animation clips = rig.GetComponentInChildren<Animation>();
            if (clips != null)
            {
                clips.playAutomatically = false;
                foreach (AnimationState clip in clips)
                    if (clip.name.ToLowerInvariant().Contains("|idle|") || clip.name.Equals("idle", StringComparison.OrdinalIgnoreCase))
                    { clip.clip.SampleAnimation(clips.gameObject, 0f); break; }
            }
            Bounds bounds = PosedBounds(rig);
            scaleParent.localScale = Vector3.one * (height / Mathf.Max(0.001f, bounds.size.y));
            bounds = PosedBounds(rig);
            scaleParent.position += person.transform.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            foreach (Renderer renderer in rig.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int material = 0; material < materials.Length; material++) materials[material] = palette;
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            CapsuleCollider capsule = person.AddComponent<CapsuleCollider>();
            capsule.height = height;
            capsule.radius = 0.27f;
            capsule.center = Vector3.up * (height * 0.5f);
            Rigidbody body = person.AddComponent<Rigidbody>();
            body.mass = 75f;
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            ShopperPatrol shopper = person.AddComponent<ShopperPatrol>();
            shopper.trip = setup.trip;
            shopper.displayName = i == routes.Length ? "Cashier" : i == routes.Length + 1 ? "Store greeter" : "Shopper " + (i + 1);
            shopper.animationRig = clips;
            shopper.visual = scaleParent;
            shopper.stationary = i >= routes.Length;
            shopper.waypoints = i < routes.Length ? RotateRoute(routes[i], i % 4) : Array.Empty<Vector3>();
            shopper.moveSpeed = 0.8f + (i % 3) * 0.08f;
            shopper.waitAtCorner = 1.5f + (i % 4) * 0.4f;
            FrogCartLayers.Assign(person, FrogCartLayers.World);
            if (i >= routes.Length)
            {
                Vector3 look = new Vector3(0, person.transform.position.y, -13) - person.transform.position;
                person.transform.rotation = Quaternion.LookRotation(look);
            }
            EditorUtility.SetDirty(shopper);
        }
        Debug.Log("Frog Cart: added twelve 1.85–2.03m human shoppers with supplied idle/walk/emote clips; ten patrol clear aisles.");
    }

    static Vector3[] Route(float left, float right, float front, float back)
    {
        return new[] { new Vector3(left, 0.03f, front), new Vector3(right, 0.03f, front),
            new Vector3(right, 0.03f, back), new Vector3(left, 0.03f, back) };
    }
    static Vector3[] RotateRoute(Vector3[] route, int start)
    {
        Vector3[] result = new Vector3[route.Length];
        for (int i = 0; i < result.Length; i++) result[i] = route[(i + start + 1) % route.Length];
        return result;
    }

    static void ConfigureImporter(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("Missing Mini Characters importer: " + path);
        if (importer.animationType == ModelImporterAnimationType.Legacy && importer.importAnimation && !importer.importCameras && !importer.importLights) return;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.SaveAndReimport();
    }

    static Material Palette()
    {
        const string path = "Assets/Materials/FrogCart/Human Shopper Palette.mat";
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/FrogCart")) AssetDatabase.CreateFolder("Assets/Materials", "FrogCart");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Human Shopper Palette" };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Pack + "Textures/colormap.png"));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.15f);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    // Imported animation envelopes may be much larger than the character. Size actual posed vertices.
    static Bounds PosedBounds(GameObject model)
    {
        Bounds result = new Bounds();
        bool first = true;
        foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh posed = new Mesh();
            skin.BakeMesh(posed, true);
            posed.RecalculateBounds();
            Bounds local = posed.bounds;
            // Keep locomotion culling useful; the import envelope also covers attack and wheelchair clips.
            skin.localBounds = new Bounds(local.center, local.size * 1.8f + Vector3.one * 0.005f);
            skin.updateWhenOffscreen = false;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = local.center + Vector3.Scale(local.extents, new Vector3(
                    (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                point = skin.transform.TransformPoint(point);
                if (first) { result = new Bounds(point, Vector3.zero); first = false; }
                else result.Encapsulate(point);
            }
            UnityEngine.Object.DestroyImmediate(posed);
        }
        if (!first) return result;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (first) { result = renderer.bounds; first = false; }
            else result.Encapsulate(renderer.bounds);
        }
        return result;
    }
}
