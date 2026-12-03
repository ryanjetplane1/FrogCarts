using UnityEditor;
using UnityEngine;

// Connect the user's installed packs without moving, duplicating, or changing their model assets.
public static class FrogCartPackAssets
{
    const string Food = "Assets/kenneys/kenney_food-pack/";
    const string LargeUI = "Assets/kenneys/kenney-ui-pixel-pack-adventure/Tiles/Large tiles/Thick outline/";
    const string SmallUI = "Assets/kenneys/kenney-ui-pixel-pack-adventure/Tiles/Small tiles/Thick outline/";
    const string Cursors = "Assets/kenneys/kenney_cursor-pixel-pack/Tiles/";

    public static void BindFood(FrogCartSceneSetup setup)
    {
        setup.appleModel = AssetDatabase.LoadAssetAtPath<GameObject>(Food + "Models/FBX format/apple.fbx");
        setup.loafModel = AssetDatabase.LoadAssetAtPath<GameObject>(Food + "Models/FBX format/loaf.fbx");
        setup.milkModel = AssetDatabase.LoadAssetAtPath<GameObject>(Food + "Models/FBX format/carton.fbx");
        Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>(Food + "Models/FBX format/Textures/colormap.png");
        if (palette == null) return;
        const string materialPath = "Assets/Materials/FrogCart/Food Palette.mat";
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/FrogCart")) AssetDatabase.CreateFolder("Assets/Materials", "FrogCart");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Food Palette" };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_BaseMap", palette);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.18f);
        EditorUtility.SetDirty(material);
        setup.foodMaterial = material;
        EditorUtility.SetDirty(setup);
    }

    public static void ApplyToScene(FrogCartSceneSetup setup)
    {
        BindFood(setup);
        setup.UpgradeFoodVisuals();
        ShoppingHUD hud = setup.trip.GetComponent<ShoppingHUD>();
        hud.panelTexture = Texture(LargeUI + "tile_0006.png");
        hud.buttonTexture = Texture(LargeUI + "tile_0000.png");
        hud.buttonHoverTexture = Texture(LargeUI + "tile_0001.png");
        hud.staminaTexture = Texture(SmallUI + "tile_0075.png");
        hud.conditionIcon = Texture(SmallUI + "tile_0101.png");
        hud.cursorTexture = Texture(Cursors + "tile_0026.png", true);
        hud.interactCursorTexture = Texture(Cursors + "tile_0134.png", true);
        hud.groceryIcons = new[] {
            Texture(Food + "Previews/apple.png", false, false),
            Texture(Food + "Previews/loaf.png", false, false),
            Texture(Food + "Previews/carton.png", false, false)
        };
        EditorUtility.SetDirty(hud);
    }

    static Texture2D Texture(string path, bool cursor = false, bool pixel = true)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        TextureImporterType type = cursor ? TextureImporterType.Cursor : TextureImporterType.Default;
        FilterMode filter = pixel ? FilterMode.Point : FilterMode.Bilinear;
        if (importer.textureType != type || importer.filterMode != filter || importer.mipmapEnabled ||
            importer.textureCompression != TextureImporterCompression.Uncompressed ||
            (cursor && !importer.isReadable) || !importer.alphaIsTransparency)
        {
            importer.textureType = type;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (cursor) importer.isReadable = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
