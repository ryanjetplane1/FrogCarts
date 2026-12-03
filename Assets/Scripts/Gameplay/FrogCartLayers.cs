using UnityEngine;

public static class FrogCartLayers
{
    public const string World = "World";
    public const string Cart = "Cart";
    public const string Frog = "Frog";
    public const string Grocery = "Grocery";
    public const string Carried = "CarriedGrocery";
    public const string Ragdoll = "FrogRagdoll";
    public const string Interaction = "Interaction";
    public static readonly string[] Names = { World, Cart, Frog, Grocery, Carried, Ragdoll, Interaction };

    public static void Assign(GameObject target, string layerName, bool children = true)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer < 0) return;
        target.layer = layer;
        if (!children) return;
        foreach (Transform child in target.transform) Assign(child.gameObject, layerName, true);
    }

    public static void ConfigureCollisionMatrix()
    {
        int carried = LayerMask.NameToLayer(Carried);
        if (carried < 0) return;
        for (int layer = 0; layer < 32; layer++) Physics.IgnoreLayerCollision(carried, layer, true);
        Ignore(Ragdoll, Cart);
        Ignore(Ragdoll, Frog);
        Ignore(Ragdoll, Grocery);
        Ignore(Ragdoll, Ragdoll);
        Ignore(Ragdoll, Interaction);
    }

    static void Ignore(string first, string second)
    {
        int a = LayerMask.NameToLayer(first), b = LayerMask.NameToLayer(second);
        if (a >= 0 && b >= 0) Physics.IgnoreLayerCollision(a, b, true);
    }
}
