using UnityEditor;
using UnityEngine;

public static class FrogCartInteractionSetup
{
    public static void Apply(FrogCartSceneSetup setup)
    {
        FrogInteraction interaction = setup.trip.frog.GetComponent<FrogInteraction>();
        if (interaction == null) interaction = Undo.AddComponent<FrogInteraction>(setup.trip.frog.gameObject);
        interaction.trip = setup.trip;
        interaction.followCamera = setup.followCamera;
        interaction.hud = setup.trip.GetComponent<ShoppingHUD>();
        interaction.hud.interaction = interaction;
        CartCamera camera = setup.followCamera;
        camera.mouseSensitivity = 0.1f;
        camera.walkingDistance = 1.8f;
        camera.walkingHeight = 0.45f;
        camera.walkingTargetHeight = 0.2f;
        camera.collisionRadius = 0.15f;
        camera.maximumPanYaw = 25f;
        camera.maximumPanPitch = 9f;
        camera.GetComponent<Camera>().nearClipPlane = 0.05f;
        camera.GetComponent<Camera>().farClipPlane = 220f;
        EditorUtility.SetDirty(interaction);
        EditorUtility.SetDirty(interaction.hud);
        EditorUtility.SetDirty(camera);
    }
}
