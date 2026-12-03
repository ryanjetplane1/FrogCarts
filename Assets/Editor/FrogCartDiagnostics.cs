using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Read-only scene inspection for development when a remote Editor connection is unavailable.
[InitializeOnLoad]
public static class FrogCartDiagnostics
{
    private static double nextCheck;
    static FrogCartDiagnostics() { EditorApplication.update += CheckRequest; }
    static void CheckRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 1;
        if (File.Exists("Library/FrogCartRefresh.request") && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating)
        {
            File.Delete("Library/FrogCartRefresh.request");
            AssetDatabase.Refresh();
            return;
        }
        if (File.Exists("Library/FrogCartScene.request") && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating)
        {
            File.Delete("Library/FrogCartScene.request");
            FrogCartSceneTools.PrepareScene();
            return;
        }
        const string path = "Library/FrogCartInspect.request";
        const string topDown = "Library/FrogCartTopDown.request";
        if (!EditorApplication.isCompiling && !EditorApplication.isUpdating &&
            !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(topDown))
        {
            File.Delete(topDown);
            CaptureTopDown();
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(path)) return;
        File.Delete(path);
        Inspect();
    }

    [MenuItem("Frog Cart/Capture Compact Store Top View")]
    public static void CaptureTopDown()
    {
        System.Collections.Generic.List<Renderer> overhead = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (renderer.name.Contains("ceiling") || renderer.name == "Ceiling beam" ||
                renderer.name == "Ceiling Light Diffuser") overhead.Add(renderer);
        Renderer[] roofRenderers = overhead.ToArray();
        bool[] rendererStates = new bool[roofRenderers.Length];
        for (int i = 0; i < roofRenderers.Length; i++)
        {
            rendererStates[i] = roofRenderers[i].enabled;
            roofRenderers[i].enabled = false;
        }
        GameObject cameraObject = new GameObject("Temporary Compact Market Top View") { hideFlags = HideFlags.HideAndDontSave };
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(new Vector3(0f, 75f, 0f), Quaternion.Euler(90f, 0f, 0f));
        camera.orthographic = true;
        camera.orthographicSize = 33.5f;
        camera.aspect = 1024f / 1450f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 120f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.26f, 0.31f, 0.32f);
        RenderTexture active = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(1024, 1450, 24, RenderTextureFormat.ARGB32);
        Texture2D image = new Texture2D(1024, 1450, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1024, 1450), 0, 0);
            image.Apply();
            File.WriteAllBytes("Logs/frog-cart-top-down.png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(cameraObject);
            for (int i = 0; i < roofRenderers.Length; i++) roofRenderers[i].enabled = rendererStates[i];
        }
    }

    [MenuItem("Frog Cart/Capture Scene Diagnostics")]
    public static void Inspect()
    {
        StringBuilder report = new StringBuilder("Playing: " + EditorApplication.isPlaying + "\nScene dirty: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty + "\n");
        FrogController frog = Object.FindFirstObjectByType<FrogController>();
        CartCamera camera = Object.FindFirstObjectByType<CartCamera>();
        if (frog != null)
        {
            report.AppendLine("Frog root: " + frog.transform.position + " mode=" + frog.Mode);
            report.AppendLine("Frog visual: " + frog.visual.position + " scale=" + frog.visual.lossyScale);
            foreach (Renderer renderer in frog.GetComponentsInChildren<Renderer>(true))
            {
                report.AppendLine("Renderer " + renderer.name + " enabled=" + renderer.enabled +
                    " active=" + renderer.gameObject.activeInHierarchy + " bounds=" + renderer.bounds +
                    " scale=" + renderer.transform.lossyScale + " pos=" + renderer.transform.position);
                if (renderer is SkinnedMeshRenderer skin)
                {
                    Mesh baked = new Mesh();
                    skin.BakeMesh(baked, true);
                    baked.RecalculateBounds();
                    report.AppendLine("Actual posed center=" + baked.bounds.center.ToString("F6") + " size=" + baked.bounds.size.ToString("F6") + " vertices=" + baked.vertexCount);
                    Object.DestroyImmediate(baked);
                    report.AppendLine("Skin bounds=" + skin.localBounds + " rootBone=" + skin.rootBone +
                        " mesh=" + skin.sharedMesh + " mesh bounds=" + skin.sharedMesh.bounds);
                }
            }
            FrogHandleHang ragdoll = frog.GetComponent<FrogHandleHang>();
            if (ragdoll != null) report.AppendLine("Scripted hang=" + ragdoll.IsActive + " grips=" + ragdoll.GripCount +
                " wrist error=" + ragdoll.HandAnchorError + " handle=" + ragdoll.handleCenter);
            if (ragdoll != null && ragdoll.IsActive)
                foreach (ConfigurableJoint joint in Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None))
                    report.AppendLine("Grip " + joint.name + " wrist=" + joint.transform.TransformPoint(joint.anchor) +
                        " anchor=" + joint.connectedBody.transform.TransformPoint(joint.connectedAnchor));
            Animation rig = frog.GetComponent<FrogRigAnimation>().rig;
            report.AppendLine("Animation=" + rig + " playing=" + (rig != null && rig.isPlaying));
            if (rig != null) foreach (AnimationState state in rig)
            {
                report.AppendLine("Clip " + state.name + " legacy=" + state.clip.legacy + " length=" + state.length +
                    " enabled=" + state.enabled + " time=" + state.time + " weight=" + state.weight);
                EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(state.clip);
                int missing = 0;
                foreach (EditorCurveBinding binding in bindings)
                    if (!string.IsNullOrEmpty(binding.path) && rig.transform.Find(binding.path) == null) missing++;
                report.AppendLine("Bindings=" + bindings.Length + " missing targets=" + missing);
                if (bindings.Length > 0) report.AppendLine("First curve=" + bindings[0].path + " / " + bindings[0].propertyName);
            }
        }
        else report.AppendLine("No frog found.");
        if (camera != null)
        {
            report.AppendLine("Camera=" + camera.transform.position + " rotation=" + camera.transform.eulerAngles +
                " target=" + camera.target + " near=" + camera.GetComponent<Camera>().nearClipPlane);
            if (frog != null) report.AppendLine("Frog viewport=" + camera.GetComponent<Camera>().WorldToViewportPoint(frog.transform.position));
        }
        GeometryTiler tiledFloor = Object.FindFirstObjectByType<GeometryTiler>();
        if (tiledFloor != null)
        {
            report.AppendLine("Floor transform=" + tiledFloor.transform.position + " scale=" + tiledFloor.transform.lossyScale);
            foreach (Collider collider in tiledFloor.GetComponents<Collider>())
                report.AppendLine("Floor collider " + collider.GetType().Name + " enabled=" + collider.enabled +
                    " trigger=" + collider.isTrigger + " bounds=" + collider.bounds);
            RaycastHit[] floorHits = Physics.RaycastAll(new Vector3(0f, 10f, -26.7f), Vector3.down, 20f,
                ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in floorHits)
                report.AppendLine("Spawn ray " + hit.collider.name + " " + hit.collider.GetType().Name +
                    " at " + hit.point + " layer=" + hit.collider.gameObject.layer);
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/frog-cart-diagnostics.txt", report.ToString());
        if (camera != null) Capture(camera.GetComponent<Camera>());
    }

    static void Capture(Camera camera)
    {
        RenderTexture previous = camera.targetTexture;
        RenderTexture active = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(1280, 720, 24);
        Texture2D image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes("Logs/frog-cart-camera.png", image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previous;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);
        }
    }
}
