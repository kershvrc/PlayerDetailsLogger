using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using VRC.SDK3.Components;
using VRC.Udon;
using UdonSharpEditor;

public static class PlayerDetailsPrefabBuilder
{
    private const string PrefabFolder = "Assets/Prefabs";
    private const string PrefabPath = "Assets/Prefabs/PlayerDetailsPanel.prefab";

    [MenuItem("Tools/KershVRC/Build Player Details Prefab")]
    public static void BuildPrefab()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            Debug.LogWarning("[PlayerDetailsPrefabBuilder] Wait for Unity compilation/asset refresh to finish first.");
            return;
        }

        if (!Directory.Exists(PrefabFolder))
        {
            Directory.CreateDirectory(PrefabFolder);
        }

        GameObject root = new GameObject("PlayerDetailsPanel");
        root.transform.position = new Vector3(0f, 1.5f, 2f);
        root.transform.localScale = Vector3.one * 0.0025f;

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;

        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<VRCUiShape>();

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(680f, 540f);

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(root.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.02f, 0.02f, 0.02f, 0.94f);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        GameObject headerObj = new GameObject("HeaderText");
        headerObj.transform.SetParent(bgObj.transform, false);
        TextMeshProUGUI headerTmp = headerObj.AddComponent<TextMeshProUGUI>();
        headerTmp.text = "Player Details";
        headerTmp.fontSize = 44f;
        headerTmp.fontStyle = FontStyles.Bold;
        headerTmp.color = new Color(0.72f, 0.72f, 0.72f, 1f);
        headerTmp.alignment = TextAlignmentOptions.TopRight;
        headerTmp.enableWordWrapping = false;
        RectTransform headerRect = headerObj.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.85f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.offsetMin = new Vector2(24f, 8f);
        headerRect.offsetMax = new Vector2(-24f, -12f);

        CreateScrollSection(
            bgObj.transform,
            "DetailsScrollView",
            new Vector2(0.03f, 0.35f),
            new Vector2(0.97f, 0.84f),
            27f,
            new Color(0.85f, 0.85f, 0.85f, 1f),
            "00:00 (--:-- --) - PlayerName [master] (you)",
            out ScrollRect detailsScroll,
            out RectTransform detailsContent,
            out TextMeshProUGUI detailsTmp
        );

        GameObject dividerObj = new GameObject("Divider");
        dividerObj.transform.SetParent(bgObj.transform, false);
        Image divImg = dividerObj.AddComponent<Image>();
        divImg.color = new Color(0.22f, 0.22f, 0.22f, 1f);
        RectTransform divRect = dividerObj.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0.04f, 0.33f);
        divRect.anchorMax = new Vector2(0.96f, 0.334f);
        divRect.offsetMin = Vector2.zero;
        divRect.offsetMax = Vector2.zero;

        GameObject logLabelObj = new GameObject("EventLogHeader");
        logLabelObj.transform.SetParent(bgObj.transform, false);
        TextMeshProUGUI logLabelTmp = logLabelObj.AddComponent<TextMeshProUGUI>();
        logLabelTmp.text = "Join / Leave Log";
        logLabelTmp.fontSize = 20f;
        logLabelTmp.fontStyle = FontStyles.Bold;
        logLabelTmp.color = new Color(0.58f, 0.58f, 0.58f, 1f);
        logLabelTmp.alignment = TextAlignmentOptions.TopLeft;
        RectTransform logLabelRect = logLabelObj.GetComponent<RectTransform>();
        logLabelRect.anchorMin = new Vector2(0f, 0.26f);
        logLabelRect.anchorMax = new Vector2(1f, 0.32f);
        logLabelRect.offsetMin = new Vector2(24f, 0f);
        logLabelRect.offsetMax = new Vector2(-24f, -4f);

        CreateScrollSection(
            bgObj.transform,
            "EventLogScrollView",
            new Vector2(0.03f, 0.02f),
            new Vector2(0.97f, 0.255f),
            18f,
            new Color(0.75f, 0.75f, 0.75f, 1f),
            "Waiting for join/leave events...",
            out ScrollRect logScroll,
            out RectTransform logContent,
            out TextMeshProUGUI logTmp
        );

        PlayerDetailsLogger logger = root.AddComponent<PlayerDetailsLogger>();
        logger.detailsText = detailsTmp;
        logger.detailsContentRect = detailsContent;
        logger.detailsScrollRect = detailsScroll;
        logger.eventLogText = logTmp;
        logger.eventLogContentRect = logContent;
        logger.eventLogScrollRect = logScroll;

        UdonBehaviour udon = root.GetComponent<UdonBehaviour>();
        if (udon == null)
        {
            udon = root.AddComponent<UdonBehaviour>();
        }

        UdonSharpEditorUtility.CopyProxyToUdon(logger);
        EditorUtility.SetDirty(logger);
        EditorUtility.SetDirty(udon);
        EditorUtility.SetDirty(root);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UnityEngine.Object createdPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Selection.activeObject = createdPrefab;
        EditorGUIUtility.PingObject(createdPrefab);
        Debug.Log($"[PlayerDetailsPrefabBuilder] Created prefab at {PrefabPath}");
    }

    private static void CreateScrollSection(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float fontSize,
        Color textColor,
        string initialText,
        out ScrollRect scrollRect,
        out RectTransform contentRect,
        out TextMeshProUGUI tmpText)
    {
        GameObject scrollObj = new GameObject(name);
        scrollObj.transform.SetParent(parent, false);
        RectTransform scrollRectTransform = scrollObj.AddComponent<RectTransform>();
        scrollRectTransform.anchorMin = anchorMin;
        scrollRectTransform.anchorMax = anchorMax;
        scrollRectTransform.offsetMin = new Vector2(12f, 4f);
        scrollRectTransform.offsetMax = new Vector2(-12f, -4f);

        Image scrollBg = scrollObj.AddComponent<Image>();
        scrollBg.color = new Color(1f, 1f, 1f, 0.01f);

        scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.1f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 25f;

        GameObject viewportObj = new GameObject("Viewport");
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform viewportRect = viewportObj.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Image viewportImg = viewportObj.AddComponent<Image>();
        viewportImg.color = Color.white;
        Mask mask = viewportObj.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(viewportObj.transform, false);
        contentRect = contentObj.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 120f);

        // Height driven HERE in plain Unity layout code, NOT in Udon.
        // TMP preferredHeight is not exposed to Udon, and lines*lineHeight
        // under-counts wrapped lines. ContentSizeFitter reads TMP's real
        // preferred height (incl. word-wrap) natively, so Content grows
        // and the ScrollRect has something to scroll.
        VerticalLayoutGroup layoutGroup = contentObj.AddComponent<VerticalLayoutGroup>();
        layoutGroup.childAlignment = TextAnchor.UpperLeft;
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = true;
        layoutGroup.childForceExpandWidth = true;
        layoutGroup.childForceExpandHeight = false;
        layoutGroup.spacing = 0f;
        layoutGroup.padding = new RectOffset(8, 8, 4, 4);
        ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textObj = new GameObject("BodyText");
        textObj.transform.SetParent(contentObj.transform, false);
        tmpText = textObj.AddComponent<TextMeshProUGUI>();
        tmpText.text = initialText;
        tmpText.fontSize = fontSize;
        tmpText.color = textColor;
        tmpText.alignment = TextAlignmentOptions.TopLeft;
        tmpText.enableWordWrapping = true;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        // Layout-controlled by VerticalLayoutGroup + ContentSizeFitter.
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        GameObject scrollbarObj = new GameObject("Scrollbar Vertical");
        scrollbarObj.transform.SetParent(scrollObj.transform, false);
        RectTransform scrollbarRect = scrollbarObj.AddComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.sizeDelta = new Vector2(16f, 0f);
        scrollbarRect.anchoredPosition = Vector2.zero;
        Image scrollbarBg = scrollbarObj.AddComponent<Image>();
        scrollbarBg.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        Scrollbar scrollbar = scrollbarObj.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(scrollbarObj.transform, false);
        RectTransform handleRect = handleObj.AddComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = new Vector2(2f, 2f);
        handleRect.offsetMax = new Vector2(-2f, -2f);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = new Color(0.65f, 0.65f, 0.65f, 1f);
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImg;
        viewportRect.offsetMax = new Vector2(-18f, 0f);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalScrollbarSpacing = 0f;
    }
}