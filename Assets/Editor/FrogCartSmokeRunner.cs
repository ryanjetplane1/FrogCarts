using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FrogCartSmokeTests
{
    const string RequestKey = "FrogCart.RunSmokeTests";
    const string RequestFile = "Library/FrogCartSmokeTest.request";
    static double nextCheck;
    static FrogCartSmokeTests()
    {
        EditorApplication.update += RunRequestedValidation;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(RequestKey, false)) return;
            SessionState.SetBool(RequestKey, false);
            new GameObject("Frog Cart Smoke Tests").AddComponent<FrogCartSmokeRunner>();
        };
    }

    // A narrow file request lets local development tools ask this Editor to validate the scene.
    // It never interrupts an active Play session or unsaved scene edits.
    static void RunRequestedValidation()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 1;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || !File.Exists(RequestFile)) return;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != FrogCartSceneTools.ScenePath || scene.isDirty) return;
        File.Delete(RequestFile);
        try { Run(); }
        catch (Exception error)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/frog-cart-play-validation.txt", "FAIL before Play: " + error + "\n");
            Debug.LogException(error);
        }
    }

    [MenuItem("Frog Cart/Run Play Mode Smoke Test")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
        FrogCartSceneTools.ValidateScene();
        SessionState.SetBool(RequestKey, true);
        EditorApplication.isPlaying = true;
    }
}
