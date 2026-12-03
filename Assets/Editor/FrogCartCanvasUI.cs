using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Authors the persistent, screen-space UGUI and TMP screens into SampleScene.</summary>
public static class FrogCartCanvasUI
{
    const string SpriteFolder = "Assets/Materials/FrogCart/UI Sprites";
    static readonly Color Ink = new Color(0.16f, 0.19f, 0.15f);
    static readonly Color Cream = new Color(0.97f, 0.93f, 0.78f);
    static readonly Color Green = new Color(0.29f, 0.65f, 0.34f);

    public static void Build(ShoppingTrip trip)
    {
        if (trip == null) return;
        ShoppingHUD hud = trip.GetComponent<ShoppingHUD>();
        FrogPauseMenu pause = trip.GetComponent<FrogPauseMenu>();
        if (hud == null || pause == null) throw new System.InvalidOperationException("HUD and pause systems must exist before the Canvas is built.");
        ConvertLegacyTextMeshes();

        Transform previous = trip.transform.Find("Frog Cart UI");
        if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
        EnsureSpriteFolder();
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventObject = new GameObject("UI Event System");
            eventObject.transform.SetParent(trip.transform, false);
            eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<StandaloneInputModule>();
            Undo.RegisterCreatedObjectUndo(eventObject, "Add Canvas input system");
        }

        GameObject canvasObject = new GameObject("Frog Cart UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(trip.transform, false);
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Frog Cart Canvas UI");
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        GameObject left = Panel("Shopping List Panel", canvas.transform, hud.panelTexture, new Vector2(0, 1),
            new Vector2(16, -16), new Vector2(302, 330));
        GameObject right = Panel("Store Status Panel", canvas.transform, hud.panelTexture, new Vector2(1, 1),
            new Vector2(-16, -16), new Vector2(290, 190));
        GameObject bottom = Panel("Controls and Stamina Panel", canvas.transform, hud.panelTexture, new Vector2(0, 0),
            new Vector2(16, 16), new Vector2(300, 105));
        GameObject actions = Panel("Click Actions", canvas.transform, hud.panelTexture, new Vector2(1, 0),
            new Vector2(-16, 16), new Vector2(660, 78));

        TMPText("FROG CART", left.transform, new Vector2(26, -47), new Vector2(250, 30), 23, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
        TMPText("I'm just a little guy.", left.transform, new Vector2(26, -77), new Vector2(250, 20), 14, Ink, FontStyles.Italic, TextAlignmentOptions.Left);
        TMPText("SHOPPING LIST", left.transform, new Vector2(26, -108), new Vector2(250, 22), 15, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
        List<Image> icons = new List<Image>();
        List<TextMeshProUGUI> goals = new List<TextMeshProUGUI>();
        for (int i = 0; i < 3; i++)
        {
            GameObject row = NewRect("Goal Row " + (i + 1), left.transform);
            Anchored(row.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(27, -140 - i * 35), new Vector2(248, 30), new Vector2(0, 1));
            GameObject iconObject = NewRect("Goal Icon", row.transform);
            Image icon = iconObject.AddComponent<Image>();
            icon.sprite = SpriteAsset(hud.groceryIcons != null && i < hud.groceryIcons.Length ? hud.groceryIcons[i] : null);
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0, 0.5f); iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f); iconRect.anchoredPosition = Vector2.zero; iconRect.sizeDelta = new Vector2(26, 26);
            TextMeshProUGUI goal = TMPText("Goal Text", row.transform, new Vector2(35, 0), new Vector2(210, 30), 17, Ink, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            goal.rectTransform.anchorMin = new Vector2(0, 0.5f); goal.rectTransform.anchorMax = new Vector2(0, 0.5f); goal.rectTransform.pivot = new Vector2(0, 0.5f);
            icons.Add(icon); goals.Add(goal);
        }
        TextMeshProUGUI cargo = TMPText("Cargo Weight", left.transform, new Vector2(26, -267), new Vector2(252, 22), 16, Ink, FontStyles.Normal, TextAlignmentOptions.Left);
        TextMeshProUGUI score = TMPText("Shopping Score", left.transform, new Vector2(26, -291), new Vector2(252, 22), 16, Ink, FontStyles.Bold, TextAlignmentOptions.Left);

        TextMeshProUGUI timer = TMPText("Round Timer", right.transform, new Vector2(26, -45), new Vector2(250, 28), 19, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
        TextMeshProUGUI condition = TMPText("Store Condition", right.transform, new Vector2(26, -80), new Vector2(250, 24), 16, Ink, FontStyles.Normal, TextAlignmentOptions.Left);
        TextMeshProUGUI cartStatus = TMPText("Cart Status", right.transform, new Vector2(26, -110), new Vector2(250, 26), 15, Ink, FontStyles.Normal, TextAlignmentOptions.Left);
        Button pauseButton = ButtonControl("Pause Button", right.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "II", new Vector2(1, 1), new Vector2(-23, -148), new Vector2(44, 32), 18, Ink);
        pauseButton.onClick.AddListener(pause.TogglePause);
        TMPText("PAUSE", right.transform, new Vector2(-77, -148), new Vector2(52, 28), 14, Ink, FontStyles.Bold, TextAlignmentOptions.Right,
            new Vector2(1, 1), new Vector2(1, 1));

        TextMeshProUGUI staminaLabel = TMPText("Stamina Label", bottom.transform, new Vector2(24, -16), new Vector2(255, 22), 15, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
        GameObject meterBack = NewRect("Stamina Meter Background", bottom.transform);
        Anchored(meterBack.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(24, -46), new Vector2(252, 10), new Vector2(0, 1));
        meterBack.AddComponent<Image>().color = new Color(0.14f, 0.22f, 0.15f, 0.8f);
        GameObject meter = NewRect("Stamina Meter Fill", meterBack.transform);
        RectTransform meterRect = meter.GetComponent<RectTransform>();
        meterRect.anchorMin = Vector2.zero; meterRect.anchorMax = Vector2.one; meterRect.offsetMin = Vector2.zero; meterRect.offsetMax = Vector2.zero;
        Image staminaFill = meter.AddComponent<Image>();
        staminaFill.color = Green; staminaFill.type = Image.Type.Filled; staminaFill.fillMethod = Image.FillMethod.Horizontal;
        TextMeshProUGUI controls = TMPText("Controls Hint", bottom.transform, new Vector2(24, -64), new Vector2(252, 19), 11, Ink, FontStyles.Normal, TextAlignmentOptions.Left);

        Button interact = ButtonControl("Interact Button", actions.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "INTERACT", new Vector2(0, 0.5f), new Vector2(15, 0), new Vector2(118, 48), 15, Ink);
        Button ride = ButtonControl("Ride Button", actions.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "RIDE", new Vector2(0, 0.5f), new Vector2(142, 0), new Vector2(118, 48), 15, Ink);
        Button drop = ButtonControl("Drop Button", actions.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "DROP", new Vector2(0, 0.5f), new Vector2(269, 0), new Vector2(118, 48), 15, Ink);
        Button jumpDrift = ButtonControl("Jump or Drift Button", actions.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "JUMP", new Vector2(0, 0.5f), new Vector2(396, 0), new Vector2(118, 48), 13, Ink);
        Button brake = ButtonControl("Cardboard Brake Button", actions.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "HOLD BRAKE", new Vector2(0, 0.5f), new Vector2(523, 0), new Vector2(118, 48), 13, Ink);
        FrogCartActionBar actionBar = actions.AddComponent<FrogCartActionBar>();
        actionBar.trip = trip;
        actionBar.interactButton = interact; actionBar.rideButton = ride; actionBar.dropButton = drop;
        actionBar.jumpDriftButton = jumpDrift; actionBar.brakeButton = brake;
        actionBar.interactLabel = interact.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        actionBar.rideLabel = ride.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        actionBar.dropLabel = drop.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        actionBar.jumpDriftLabel = jumpDrift.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        FrogCartHoldButton driftHold = jumpDrift.gameObject.AddComponent<FrogCartHoldButton>(); driftHold.cart = trip.cart;
        FrogCartHoldButton brakeHold = brake.gameObject.AddComponent<FrogCartHoldButton>(); brakeHold.cart = trip.cart; brakeHold.brake = true;

        GameObject prompt = Panel("Interaction Prompt", canvas.transform, hud.panelTexture, new Vector2(0.5f, 0),
            new Vector2(0, 113), new Vector2(500, 44));
        TextMeshProUGUI promptText = TMPText("Prompt Text", prompt.transform, new Vector2(12, 0), new Vector2(476, 40), 16, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
        promptText.rectTransform.anchorMin = new Vector2(0, 0.5f); promptText.rectTransform.anchorMax = new Vector2(1, 0.5f);
        promptText.rectTransform.offsetMin = new Vector2(10, -19); promptText.rectTransform.offsetMax = new Vector2(-10, 19);

        GameObject finish = Overlay("Round Complete Overlay", canvas.transform, new Color(0.05f, 0.09f, 0.08f, 0.78f));
        GameObject finishCard = Panel("Round Complete Card", finish.transform, hud.panelTexture, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(590, 312));
        TMPText("Round Complete Title", finishCard.transform, new Vector2(28, -28), new Vector2(534, 64), 26, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
        TMPText("Round Complete Message", finishCard.transform, new Vector2(30, -102), new Vector2(530, 70), 18, Ink, FontStyles.Normal, TextAlignmentOptions.Center);
        TMPText("Final Score", finishCard.transform, new Vector2(30, -186), new Vector2(530, 35), 19, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
        Button restart = ButtonControl("Shop Again Button", finishCard.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "SHOP AGAIN", new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(260, 52), 19, Ink);

        GameObject pauseOverlay = Overlay("Pause Overlay", canvas.transform, new Color(0.035f, 0.065f, 0.06f, 0.78f));
        GameObject pauseCard = Panel("Pause Card", pauseOverlay.transform, hud.panelTexture, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500, 420));
        TMPText("Pause Heading", pauseCard.transform, new Vector2(30, -29), new Vector2(440, 48), 28, Ink, FontStyles.Bold, TextAlignmentOptions.Center).text = "SHOPPING BREAK";
        TextMeshProUGUI speedLabel = TMPText("Cart Speed Label", pauseCard.transform, new Vector2(40, -104), new Vector2(420, 30), 18, Ink, FontStyles.Bold, TextAlignmentOptions.Left);
        Slider speed = SliderControl("Cart Speed Limit Slider", pauseCard.transform, new Vector2(0, -157), new Vector2(380, 24), hud.staminaTexture);
        TMPText("Pause Help", pauseCard.transform, new Vector2(40, -198), new Vector2(420, 62), 16, Ink, FontStyles.Normal, TextAlignmentOptions.Center).text =
            "Click groceries and the action buttons.\nHold DRIFT or BRAKE while steering the cart.";
        Button resume = ButtonControl("Resume Shopping Button", pauseCard.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "KEEP SHOPPING", new Vector2(0.5f, 0), new Vector2(0, 114), new Vector2(390, 50), 19, Ink);
        Button pauseRestart = ButtonControl("Restart Shopping Button", pauseCard.transform, hud.buttonTexture, hud.buttonHoverTexture,
            "RESTART SHOPPING TRIP", new Vector2(0.5f, 0), new Vector2(0, 52), new Vector2(390, 50), 19, Ink);
        TMPText("Pause Footer", pauseCard.transform, new Vector2(35, 12), new Vector2(430, 24), 14, Ink, FontStyles.Italic, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0)).text = "WASD move  •  mouse look with right button";

        hud.canvas = canvas;
        hud.pointerBlockingPanels = new[] { left.GetComponent<RectTransform>(), right.GetComponent<RectTransform>(), bottom.GetComponent<RectTransform>(), actions.GetComponent<RectTransform>(), prompt.GetComponent<RectTransform>() };
        hud.goalIcons = icons.ToArray(); hud.goalLabels = goals.ToArray(); hud.cargoLabel = cargo; hud.scoreLabel = score;
        hud.timerLabel = timer; hud.conditionLabel = condition; hud.cartLabel = cartStatus;
        hud.staminaLabel = staminaLabel; hud.staminaFill = staminaFill;
        hud.controlsLabel = controls;
        hud.promptPanel = prompt; hud.promptLabel = promptText;
        hud.finishPanel = finish; hud.finishTitle = finishCard.transform.Find("Round Complete Title").GetComponent<TextMeshProUGUI>();
        hud.finishMessage = finishCard.transform.Find("Round Complete Message").GetComponent<TextMeshProUGUI>();
        hud.finishScore = finishCard.transform.Find("Final Score").GetComponent<TextMeshProUGUI>(); hud.restartButton = restart;
        pause.trip = trip; pause.art = hud; pause.pausePanel = pauseOverlay; pause.speedLimitSlider = speed; pause.speedLimitLabel = speedLabel;
        pause.resumeButton = resume; pause.restartButton = pauseRestart;
        finish.SetActive(false); pauseOverlay.SetActive(false);
        EditorUtility.SetDirty(hud); EditorUtility.SetDirty(pause);
        AssetDatabase.SaveAssets();
    }

    static GameObject Panel(string name, Transform parent, Texture2D texture, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject panel = NewRect(name, parent);
        Anchored(panel.GetComponent<RectTransform>(), anchor, position, size, new Vector2(anchor.x, anchor.y));
        Image image = panel.AddComponent<Image>();
        image.sprite = SpriteAsset(texture, true); image.type = Image.Type.Sliced;
        image.color = Color.white;
        return panel;
    }

    static GameObject Overlay(string name, Transform parent, Color tint)
    {
        GameObject overlay = NewRect(name, parent);
        RectTransform rect = overlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        Image image = overlay.AddComponent<Image>(); image.color = tint; image.raycastTarget = true;
        return overlay;
    }

    static GameObject NewRect(string name, Transform parent)
    {
        GameObject result = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        result.transform.SetParent(parent, false);
        return result;
    }

    static TextMeshProUGUI TMPText(string name, Transform parent, Vector2 position, Vector2 size, float fontSize,
        Color color, FontStyles style, TextAlignmentOptions alignment, Vector2? anchor = null, Vector2? pivot = null)
    {
        GameObject textObject = NewRect(name, parent);
        Vector2 a = anchor ?? new Vector2(0, 1);
        Anchored(textObject.GetComponent<RectTransform>(), a, position, size, pivot ?? new Vector2(a.x, a.y));
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize; text.color = color; text.fontStyle = style;
        text.alignment = alignment; text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        text.margin = new Vector4(2, 1, 2, 1);
        text.text = name;
        return text;
    }

    static Button ButtonControl(string name, Transform parent, Texture2D normal, Texture2D hover, string label,
        Vector2 anchor, Vector2 position, Vector2 size, float fontSize, Color ink)
    {
        GameObject buttonObject = NewRect(name, parent);
        Anchored(buttonObject.GetComponent<RectTransform>(), anchor, position, size, anchor);
        Image image = buttonObject.AddComponent<Image>(); image.sprite = SpriteAsset(normal, true); image.type = Image.Type.Sliced;
        Button button = buttonObject.AddComponent<Button>(); button.targetGraphic = image;
        Sprite hoverSprite = SpriteAsset(hover, true);
        button.spriteState = new SpriteState { highlightedSprite = hoverSprite, selectedSprite = hoverSprite, pressedSprite = hoverSprite };
        button.transition = Selectable.Transition.SpriteSwap;
        TMPText("Label", buttonObject.transform, Vector2.zero, size, fontSize, ink, FontStyles.Bold, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f)).text = label;
        return button;
    }

    static Slider SliderControl(string name, Transform parent, Vector2 position, Vector2 size, Texture2D fillTexture)
    {
        GameObject root = NewRect(name, parent);
        Anchored(root.GetComponent<RectTransform>(), new Vector2(0.5f, 1), position, size, new Vector2(0.5f, 1));
        Slider slider = root.AddComponent<Slider>();
        GameObject back = NewRect("Track", root.transform);
        RectTransform backRect = back.GetComponent<RectTransform>(); backRect.anchorMin = Vector2.zero; backRect.anchorMax = Vector2.one; backRect.offsetMin = new Vector2(3, 5); backRect.offsetMax = new Vector2(-3, -5);
        Image backImage = back.AddComponent<Image>(); backImage.color = new Color(0.16f, 0.24f, 0.16f);
        GameObject fillArea = NewRect("Fill Area", root.transform);
        RectTransform areaRect = fillArea.GetComponent<RectTransform>(); areaRect.anchorMin = Vector2.zero; areaRect.anchorMax = Vector2.one; areaRect.offsetMin = new Vector2(4, 5); areaRect.offsetMax = new Vector2(-4, -5);
        GameObject fill = NewRect("Fill", fillArea.transform);
        RectTransform fillRect = fill.GetComponent<RectTransform>(); fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        Image fillImage = fill.AddComponent<Image>(); fillImage.sprite = SpriteAsset(fillTexture); fillImage.color = Green;
        GameObject handle = NewRect("Handle", root.transform);
        RectTransform handleRect = handle.GetComponent<RectTransform>(); handleRect.sizeDelta = new Vector2(23, 32);
        Image handleImage = handle.AddComponent<Image>(); handleImage.sprite = SpriteAsset(fillTexture); handleImage.color = Cream;
        slider.fillRect = fillRect; slider.handleRect = handleRect; slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight; slider.minValue = 3f; slider.maxValue = 18f;
        return slider;
    }

    static Sprite SpriteAsset(Texture2D texture, bool sliced = false)
    {
        if (texture == null) return null;
        string path = SpriteFolder + "/" + texture.name.Replace('/', '_').Replace(' ', '_') +
            (sliced ? "_9slice" : string.Empty) + ".asset";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;
        float inset = sliced ? Mathf.Min(texture.width, texture.height) * 0.25f : 0f;
        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(inset, inset, inset, inset));
        sprite.name = texture.name + " UI Sprite";
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }

    static void ConvertLegacyTextMeshes()
    {
        TextMesh[] legacyLabels = UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TextMesh legacy in legacyLabels)
        {
            GameObject target = legacy.gameObject;
            Undo.RecordObject(target, "Convert legacy label to TextMesh Pro");
            string value = legacy.text;
            float size = Mathf.Max(1f, legacy.fontSize * legacy.characterSize);
            Color color = legacy.color;
            FontStyle style = legacy.fontStyle;
            TextAnchor anchor = legacy.anchor;
            Undo.DestroyObjectImmediate(legacy);
            TextMeshPro label = Undo.AddComponent<TextMeshPro>(target);
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style == FontStyle.Bold ? FontStyles.Bold :
                style == FontStyle.Italic ? FontStyles.Italic :
                style == FontStyle.BoldAndItalic ? FontStyles.Bold | FontStyles.Italic : FontStyles.Normal;
            label.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.LowerLeft
                ? TextAlignmentOptions.MidlineLeft :
                anchor == TextAnchor.UpperRight || anchor == TextAnchor.MiddleRight || anchor == TextAnchor.LowerRight
                    ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Center;
            label.richText = true;
            EditorUtility.SetDirty(label);
        }
    }

    static void Anchored(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
    {
        rect.anchorMin = anchor; rect.anchorMax = anchor; rect.pivot = pivot;
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }

    static void EnsureSpriteFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/FrogCart")) AssetDatabase.CreateFolder("Assets/Materials", "FrogCart");
        if (!AssetDatabase.IsValidFolder(SpriteFolder)) AssetDatabase.CreateFolder("Assets/Materials/FrogCart", "UI Sprites");
    }
}
