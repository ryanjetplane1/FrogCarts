using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FrogCartPhysicsSetup
{
    public static void Apply(FrogCartSceneSetup setup)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        SerializedObject tags = new SerializedObject(assets[0]);
        SerializedProperty layers = tags.FindProperty("layers");
        foreach (string name in FrogCartLayers.Names)
        {
            if (LayerMask.NameToLayer(name) >= 0) continue;
            int free = -1;
            for (int i = 8; i < 32; i++)
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) { free = i; break; }
            if (free < 0) throw new InvalidOperationException("No free collision layer for " + name);
            layers.GetArrayElementAtIndex(free).stringValue = name;
            tags.ApplyModifiedProperties();
        }
        FrogCartLayers.ConfigureCollisionMatrix();
        // Physics API changes update the live manager; dirty it so Unity also persists project settings.
        UnityEngine.Object[] physicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
        if (physicsSettings.Length > 0) EditorUtility.SetDirty(physicsSettings[0]);

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = LayerMask.NameToLayer(FrogCartLayers.World);
        FrogCartLayers.Assign(setup.cart.gameObject, FrogCartLayers.Cart);
        FrogCartLayers.Assign(setup.trip.frog.gameObject, FrogCartLayers.Frog);
        foreach (GroceryItem item in setup.trip.groceries) FrogCartLayers.Assign(item.gameObject, FrogCartLayers.Grocery);
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
                if (collider.isTrigger) collider.gameObject.layer = LayerMask.NameToLayer(FrogCartLayers.Interaction);
        setup.followCamera.collisionLayers = LayerMask.GetMask(FrogCartLayers.World);

        Collider oldCollider = setup.cart.GetComponent<Collider>();
        PhysicsMaterial material = oldCollider != null ? oldCollider.sharedMaterial :
            setup.cart.GetComponentInChildren<Collider>().sharedMaterial;
        foreach (MeshFilter filter in setup.cart.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null) continue;
            MeshCollider mesh = filter.GetComponent<MeshCollider>();
            if (mesh == null) mesh = Undo.AddComponent<MeshCollider>(filter.gameObject);
            mesh.sharedMesh = filter.sharedMesh;
            mesh.convex = true;
            mesh.sharedMaterial = material;
        }
        // The imported mesh child follows its existing scale; no mesh copies or GUID changes are needed.
        if (oldCollider != null && !(oldCollider is MeshCollider)) Undo.DestroyObjectImmediate(oldCollider);
        FrogHandleHang ragdoll = setup.trip.frog.GetComponent<FrogHandleHang>();
        ragdoll.handleCenter = new Vector3(0f, 0.776000023f, -0.514999986f);
        ragdoll.handSpacing = 0.2f;
        EditorUtility.SetDirty(ragdoll);
    }
}
