using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Configure the supplied non-humanoid rig before its first import, preserving its own clips.
public class FrogCartModelImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (assetPath != "Assets/Resources/Frog/Frog.fbx") return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
    }
}

[InitializeOnLoad]
public static class FrogCartSceneTools
{
    public const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string Kit = "Assets/kenneys/kenny-market-kit/Models/FBX format/";

    static FrogCartSceneTools()
    {
        EditorApplication.delayCall += PrepareWhenReady;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += PrepareWhenReady;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) PrepareLoadedScene(false);
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += PrepareWhenReady;
        };
    }

    static void PrepareWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += PrepareWhenReady;
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty) return;
        PrepareLoadedScene(true);
    }

    [MenuItem("Frog Cart/Prepare Scene")]
    public static void PrepareScene()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before preparing the scene.");
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        PrepareLoadedScene(true);
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.isDirty)
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(activeScene);
        }
    }

    static void PrepareLoadedScene(bool save)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;
        FrogCartSceneSetup setup = UnityEngine.Object.FindFirstObjectByType<FrogCartSceneSetup>();
        if (setup == null) return;
        if (setup.trip != null)
        {
            if (setup.sceneRevision < 18)
            {
                Undo.RecordObject(setup, "Upgrade Frog Cart scene");
                Undo.RegisterFullObjectHierarchyUndo(setup.trip.gameObject, "Upgrade Frog Cart scene");
                if (setup.sceneRevision < 12)
                {
                    FrogRigAnimation animation = setup.trip.frog.GetComponent<FrogRigAnimation>();
                    FrogHandleHang hang = setup.trip.frog.GetComponent<FrogHandleHang>();
                    if (hang == null) hang = Undo.AddComponent<FrogHandleHang>(setup.trip.frog.gameObject);
                    animation.handleHang = hang;
                    Animation rig = animation.rig;
                    if (rig != null)
                    {
                        rig.playAutomatically = false;
                        foreach (AnimationState state in rig)
                        {
                            string name = state.name.ToLowerInvariant();
                            if (name.EndsWith("idle") && !name.EndsWith("jump_idle"))
                            {
                                state.clip.SampleAnimation(rig.gameObject, 0f);
                                break;
                            }
                        }
                    }
                    CapsuleCollider capsule = setup.trip.frog.GetComponent<CapsuleCollider>();
                    capsule.height = 0.26f; capsule.radius = 0.085f; capsule.center = new Vector3(0, 0.13f, 0);
                    FrogCartSceneSetup.FitFrogVisual(setup.trip.frog);
                    setup.followCamera.mouseSensitivity = 0.1f;
                }
                FrogCartPackAssets.ApplyToScene(setup);
                FrogCartLevelUpgrade.Apply(setup);
                FrogCartCompactMarket.Apply(setup, true);
                FrogCartShopperSetup.Apply(setup);
                FrogCartCompactMarket.PlaceShoppers(setup.trip.transform);
                FrogCartInteractionSetup.Apply(setup);
                FrogCartPhysicsSetup.Apply(setup);
                FrogCartCanvasUI.Build(setup.trip);
                AssetDatabase.SaveAssets();
                setup.sceneRevision = 18;
                MarkStaticEnvironment(scene);
                RecordPrefabOverrides(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                if (save) EditorSceneManager.SaveScene(scene);
                Debug.Log("Frog Cart: upgraded the compact stocked supermarket, Canvas/TMP interface, shoppers, scripted hang, interactions and camera; sensitivity remains 0.1.");
                EditorApplication.delayCall += () =>
                {
                    FrogCartDiagnostics.Inspect();
                    File.WriteAllText("Library/FrogCartSmokeTest.request", "Validate the corrected frog and round.\n");
                };
            }
            else
            {
                ShoppingHUD hud = setup.trip.GetComponent<ShoppingHUD>();
                FrogCartActionBar actionBar = hud != null && hud.canvas != null
                    ? hud.canvas.GetComponentInChildren<FrogCartActionBar>(true) : null;
                if (hud != null && actionBar == null)
                {
                    FrogCartCanvasUI.Build(setup.trip);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (save) EditorSceneManager.SaveScene(scene);
                    Debug.Log("Frog Cart: restored the authored Canvas action bar in the saved scene.");
                }
                else if (actionBar != null && !actionBar.gameObject.activeSelf)
                {
                    actionBar.gameObject.SetActive(true);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (save) EditorSceneManager.SaveScene(scene);
                    Debug.Log("Frog Cart: restored visible click actions in the saved scene.");
                }
            }
            return;
        }
        // Reimport also handles an FBX that the user imported before this postprocessor existed.
        ModelImporter frog = AssetImporter.GetAtPath("Assets/Resources/Frog/Frog.fbx") as ModelImporter;
        if (frog == null) throw new InvalidOperationException("Frog FBX was not imported.");
        if (frog.animationType != ModelImporterAnimationType.Legacy || frog.importCameras || frog.importLights)
        {
            frog.animationType = ModelImporterAnimationType.Legacy;
            frog.importAnimation = true;
            frog.importCameras = false;
            frog.importLights = false;
            frog.SaveAndReimport();
        }
        AssignAssets(setup);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Set up Frog Cart shopping trip");
        // Snapshot existing objects; generated hierarchy is separately registered for undo.
        Undo.RegisterFullObjectHierarchyUndo(setup.gameObject, "Set up Frog Cart");
        setup.Build();
        FrogCartPackAssets.ApplyToScene(setup);
        FrogCartLevelUpgrade.Apply(setup);
        FrogCartCompactMarket.Apply(setup);
        FrogCartShopperSetup.Apply(setup);
        FrogCartCompactMarket.PlaceShoppers(setup.trip.transform);
        FrogCartInteractionSetup.Apply(setup);
        FrogCartPhysicsSetup.Apply(setup);
        FrogCartCanvasUI.Build(setup.trip);
        setup.sceneRevision = 15;
        Undo.RegisterCreatedObjectUndo(setup.trip.gameObject, "Create shopping trip");
        MarkStaticEnvironment(scene);
        RecordPrefabOverrides(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (save) EditorSceneManager.SaveScene(scene);
        Debug.Log("Frog Cart: connected the frog rig, cart, market, groceries, checkout and HUD in SampleScene.");
    }

    static void MarkStaticEnvironment(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponentInParent<Rigidbody>() != null || renderer.GetComponent<TextMesh>() != null) continue;
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) |
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
                if (renderer.sharedMaterial == null || renderer.sharedMaterial.renderQueue < 3000)
                    flags |= StaticEditorFlags.OccluderStatic;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
            }
    }

    static void RecordPrefabOverrides(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    if (component is Transform) PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
                }
            }
        }
    }

    public static void AssignAssets(FrogCartSceneSetup setup)
    {
        setup.shelfModel = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "shelf-boxes.fbx");
        setup.fruitDisplayModel = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "display-fruit.fbx");
        setup.breadDisplayModel = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "display-bread.fbx");
        setup.checkoutModel = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "cash-register.fbx");
        setup.marketMaterial = AssetDatabase.LoadAssetAtPath<Material>(Kit + "floor.mat");
        FrogCartPackAssets.BindFood(setup);
        EditorUtility.SetDirty(setup);
    }

    [MenuItem("Frog Cart/Validate Scene")]
    public static void ValidateScene()
    {
        PrepareScene();
        FrogCartSceneSetup setup = UnityEngine.Object.FindFirstObjectByType<FrogCartSceneSetup>();
        Require(setup != null && setup.trip != null, "Scene setup was not baked.");
        ShoppingTrip trip = setup.trip;
        Require(trip.cart != null && trip.frog != null && trip.checkout != null && trip.inventory != null && trip.bounds != null,
            "Missing gameplay reference.");
        Require(trip.frog.cart == trip.cart && trip.frog.trip == trip, "Frog references do not match the round.");
        Require(trip.frog.followCamera == setup.followCamera, "Camera is disconnected.");
        Require(trip.cart.GetComponent<CartCrash>().frog == trip.frog, "Crash reactions are disconnected.");
        Require(trip.frog.GetComponent<FrogRigAnimation>().rig != null, "Frog has no legacy skeletal animation.");
        Require(trip.frog.GetComponent<FrogHandleHang>() != null, "Scripted handle hang is missing.");
        ShoppingHUD hud = trip.GetComponent<ShoppingHUD>();
        Require(hud != null && hud.panelTexture != null && hud.cursorTexture != null && hud.interactCursorTexture != null,
            "New interface/cursor assets are disconnected.");
        Require(setup.appleModel != null && setup.loafModel != null && setup.milkModel != null && setup.foodMaterial != null,
            "New food assets are disconnected.");
        Require(trip.checkout.GetComponent<Collider>().isTrigger, "Checkout collider must be a trigger.");
        Require(trip.cart.GetComponent<Rigidbody>().constraints == RigidbodyConstraints.None, "Cart rotation is frozen.");
        Require(trip.cart.GetComponentInChildren<MeshCollider>() != null &&
            trip.cart.GetComponentInChildren<MeshCollider>().convex, "Cart needs a convex mesh collider.");
        foreach (string layer in FrogCartLayers.Names)
            Require(LayerMask.NameToLayer(layer) >= 0, "Missing collision layer " + layer);
        Require(trip.GetComponent<FrogPauseMenu>() != null && trip.frog.GetComponent<FrogInteraction>() != null,
            "Pause or interaction system missing.");
        Require(trip.transform.Find("Compact Supermarket") != null && trip.transform.Find("Giant Shoppers") != null,
            "Compact supermarket or human shopper setup missing.");
        ShoppingHUD sceneHud = trip.GetComponent<ShoppingHUD>();
        Require(sceneHud != null && sceneHud.canvas != null && sceneHud.goalLabels.Length >= trip.shoppingList.Length &&
            sceneHud.finishPanel != null && trip.GetComponent<FrogPauseMenu>().pausePanel != null,
            "Screen-space Canvas UI is missing.");
        FrogCartActionBar actions = sceneHud.canvas.GetComponentInChildren<FrogCartActionBar>(true);
        Require(actions != null && actions.gameObject.activeInHierarchy && actions.interactButton != null && actions.rideButton != null &&
            actions.dropButton != null && actions.jumpDriftButton != null && actions.brakeButton != null,
            "Clickable action controls are missing.");
        FrogCartAudio audio = trip.GetComponent<FrogCartAudio>();
        Require(audio != null && audio.pickup != null && audio.loadCart != null && audio.checkout != null &&
            audio.cartCrash != null && audio.footstep != null && audio.cartRattle != null && audio.click != null,
            "Imported store sound effects are disconnected.");
        Transform placedRooms = trip.transform.Find("Compact Supermarket/Hand Placed Departments");
        Require(placedRooms != null && placedRooms.Find("Finished Stockroom/Stockroom ceiling") != null &&
            placedRooms.Find("Bakery Prep Room/Bakery prep ceiling") != null,
            "Finished stockroom or bakery room is missing from the saved scene.");
        GeometryTiler floor = UnityEngine.Object.FindFirstObjectByType<GeometryTiler>();
        Require(floor != null && !floor.generateOnStart && floor.tilesX == 16 && floor.tilesZ == 16,
            "Floor must be baked and optimized.");
        Require(floor.GetComponent<BoxCollider>().size.x >= floor.GetComponent<MeshFilter>().sharedMesh.bounds.size.x &&
            floor.GetComponent<BoxCollider>().center.y < 0f,
            "Floor collision does not match geometry.");
        Require(UnityEngine.Object.FindObjectsByType<ShopperPatrol>(FindObjectsSortMode.None).Length >= 10,
            "Giant shoppers are missing.");
        Require(trip.frog.GetComponentsInChildren<Joint>().Length == 0, "Physics ragdoll joints remain on the frog.");
        Require(trip.cart.transform.parent != trip.frog.transform.parent, "Cart and frog must move independently.");
        Require(trip.groceries != null && trip.groceries.Length >= 6, "Too few groceries.");
        foreach (ShoppingTrip.ShoppingGoal goal in trip.shoppingList)
        {
            int count = 0;
            foreach (GroceryItem item in trip.groceries)
            {
                Require(item != null && item.GetComponent<Rigidbody>() != null, "Grocery reference or physics body missing.");
                if (item.itemName == goal.itemName) count++;
            }
            Require(count >= goal.required, "Not enough " + goal.itemName + " to finish the shopping list.");
        }
        int missing = 0;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
        Require(missing == 0, "Scene contains missing scripts.");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/frog-cart-scene-validation.txt", "PASS: scene references, frog animation, cart physics setup, groceries and checkout.\n");
        Debug.Log("Frog Cart scene validation PASS. Gameplay and physics still require Play-mode validation.");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Frog Cart validation: " + message);
    }

    // Can be invoked by Unity -executeMethod FrogCartSceneTools.ValidateBatch -quit.
    public static void ValidateBatch()
    {
        EditorSceneManager.OpenScene(ScenePath);
        ValidateScene();
    }
}

// Ensure builds also contain the baked scene; no Editor APIs are needed in a player.
public class FrogCartBuildScene : IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            FrogCartSceneSetup setup = root.GetComponentInChildren<FrogCartSceneSetup>();
            if (setup == null || setup.trip != null) continue;
            FrogCartSceneTools.AssignAssets(setup);
            setup.Build();
        }
    }
}
