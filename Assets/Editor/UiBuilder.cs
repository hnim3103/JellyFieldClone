using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Rebuilds the MainMenu and Gameplay UI from scratch with consistent styling, and wires all references.
// Menu: Tools/Jelly/Rebuild UI. Batch: -executeMethod UiBuilder.BuildAll -quit
public static class UiBuilder {
    private const string UiDir = "Assets/UI";
    private const string Theme = "Assets/Violet Theme Ui/";
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Color DarkPill = new Color(0.14f, 0.04f, 0.3f, 0.85f);

    private static TMP_FontAsset font;
    private static Material titleMat;
    private static Sprite rounded, gradient;

    [MenuItem("Tools/Jelly/Rebuild UI")]
    public static void BuildAll() {
        Prepare();
        BuildMenu();
        BuildGameplay();
        AssetDatabase.SaveAssets();
        Debug.Log("[UiBuilder] done");
    }

    // ---------- shared assets ----------

    private static void Prepare() {
        Directory.CreateDirectory(UiDir);
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/DVN-LuckiestGuy-Regular/DVN-LuckiestGuy-Regular.asset");

        // Thick dark outline + soft drop shadow so text reads on any color
        string matPath = UiDir + "/TitleOutline.mat";
        titleMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (titleMat == null) {
            titleMat = new Material(font.material);
            AssetDatabase.CreateAsset(titleMat, matPath);
        }
        titleMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        titleMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
        titleMat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(48, 12, 86, 255));
        titleMat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        titleMat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.45f));
        titleMat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
        titleMat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
        EditorUtility.SetDirty(titleMat);

        // These icons are sliced into parts (speaker + waves); import whole so one Image shows the full icon
        foreach (string icon in new[] { "White Sound On", "White Sound Off" }) {
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath($"{Theme}White Icons/{icon}.png");
            if (ti.spriteImportMode != SpriteImportMode.Single) {
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.SaveAndReimport();
            }
        }

        const int size = 128, radius = 48;
        Texture2D r = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                // Distance to the corner-centre square gives an anti-aliased rounded edge
                float px = x + 0.5f, py = y + 0.5f;
                float d = Vector2.Distance(new Vector2(px, py),
                    new Vector2(Mathf.Clamp(px, radius, size - radius), Mathf.Clamp(py, radius, size - radius)));
                r.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f)));
            }
        }
        rounded = SaveSprite("RoundedRect.png", r, new Vector4(radius, radius, radius, radius));

        Texture2D g = new Texture2D(4, 256, TextureFormat.RGBA32, false);
        Color top = new Color(0.58f, 0.27f, 0.98f), mid = new Color(0.36f, 0.1f, 0.74f), bottom = new Color(0.17f, 0.04f, 0.4f);
        for (int y = 0; y < 256; y++) {
            float t = y / 255f; // 0 = bottom
            Color c = t > 0.5f ? Color.Lerp(mid, top, (t - 0.5f) * 2f) : Color.Lerp(bottom, mid, t * 2f);
            for (int x = 0; x < 4; x++) g.SetPixel(x, y, c);
        }
        gradient = SaveSprite("Gradient.png", g, Vector4.zero);

        BuildBoardMaterials();
    }

    // Rounded, softly rimmed board tiles + translucent spawn pads instead of default grey
    private static void BuildBoardMaterials() {
        const int size = 128, radius = 26, inset = 6; // inset leaves a gap between neighbouring tiles
        Texture2D tile = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float px = x + 0.5f, py = y + 0.5f;
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(
                    Mathf.Clamp(px, inset + radius, size - inset - radius), Mathf.Clamp(py, inset + radius, size - inset - radius)));
                float rim = 1f - Mathf.Clamp01((radius - d - 3f) / 8f); // lighter band along the edge
                float shade = 0.8f + 0.2f * rim;
                tile.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(radius - d + 0.5f)));
            }
        }
        string tilePath = UiDir + "/CellTile.png";
        File.WriteAllBytes(tilePath, tile.EncodeToPNG());
        AssetDatabase.ImportAsset(tilePath);
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(tilePath);
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();

        Material cell = LitMaterial("CellTile.mat", new Color(0.46f, 0.25f, 0.8f), AssetDatabase.LoadAssetAtPath<Texture2D>(tilePath), transparent: false);
        Material pad = LitMaterial("SpawnPad.mat", new Color(1f, 1f, 1f, 0.16f), null, transparent: true);

        GameObject cellRoot = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Cells/Cell.prefab");
        foreach (MeshRenderer r in cellRoot.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = cell;
        PrefabUtility.SaveAsPrefabAsset(cellRoot, "Assets/Prefabs/Cells/Cell.prefab");
        PrefabUtility.UnloadPrefabContents(cellRoot);
        padMaterial = pad;
    }

    private static Material padMaterial;

    private static Material LitMaterial(string file, Color color, Texture2D map, bool transparent) {
        string path = $"{UiDir}/{file}";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", map);
        m.SetFloat("_Smoothness", 0.35f);
        if (map != null) {
            // Cut the rounded corners out of the quad
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        if (transparent) {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Sprite SaveSprite(string file, Texture2D tex, Vector4 border) {
        string path = $"{UiDir}/{file}";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spriteBorder = border;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite S(string path) {
        // Some theme textures are sliced; the main graphic is the largest slice
        Sprite s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderByDescending(sp => sp.rect.width * sp.rect.height).FirstOrDefault();
        if (s == null) Debug.LogError($"[UiBuilder] missing sprite {path}");
        return s;
    }

    // ---------- node helpers ----------

    private static RectTransform Node(string name, Transform parent) {
        GameObject go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size) {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = Center;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform Stretch(RectTransform rt, float inset = 0f) {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    private static Image Img(RectTransform rt, Sprite sprite, Color color, bool sliced = false) {
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sliced) img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI Label(Transform parent, string text, float size, Vector2 anchor, Vector2 pos, Vector2 box) {
        RectTransform rt = Place(Node("Label", parent), anchor, pos, box);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSharedMaterial = titleMat;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button MakeButton(Transform parent, string name, Sprite bg, Vector2 anchor, Vector2 pos, Vector2 size,
                                     UnityAction action, string label = null, Sprite icon = null) {
        RectTransform rt = Place(Node(name, parent), anchor, pos, size);
        Image img = Img(rt, bg, Color.white);
        img.raycastTarget = true;
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; // ButtonFx does the press feedback
        if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
        rt.gameObject.AddComponent<ButtonFx>();

        // Theme buttons have a darker lip at the bottom, so content sits slightly above centre
        if (label != null) Label(rt, label, size.y * 0.42f, Center, new Vector2(0f, size.y * 0.05f), size);
        if (icon != null) {
            float s = Mathf.Min(size.x, size.y) * 0.55f;
            Img(Place(Node("Icon", rt), Center, new Vector2(0f, size.y * 0.04f), new Vector2(s, s)), icon, Color.white).preserveAspect = true;
        }
        return b;
    }

    private static void SoundButton(Transform parent, Vector2 anchor, Vector2 pos) {
        Sprite on = S(Theme + "White Icons/White Sound On.png");
        Button b = MakeButton(parent, "SoundButton", S(Theme + "Buttons/Misc/Small Square Button Purple.png"),
            anchor, pos, new Vector2(124f, 134f), null, icon: on);
        SoundToggle toggle = b.gameObject.AddComponent<SoundToggle>();
        Set(toggle, "icon", b.transform.Find("Icon").GetComponent<Image>());
        Set(toggle, "onSprite", on);
        Set(toggle, "offSprite", S(Theme + "White Icons/White Sound Off.png"));
    }

    private static RectTransform Pill(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size) {
        RectTransform rt = Place(Node(name, parent), anchor, pos, size);
        Img(rt, rounded, DarkPill, sliced: true);
        return rt;
    }

    private static void Set(Object target, string field, Object value) {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(Object target, string field, float value) {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureScaler(Canvas canvas) {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        // Portrait reference; the old 1920x1080 made everything ~1.8x too small on phones
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private static void Clear(Transform t, params GameObject[] keep) {
        for (int i = t.childCount - 1; i >= 0; i--) {
            GameObject child = t.GetChild(i).gameObject;
            if (!keep.Contains(child)) Object.DestroyImmediate(child);
        }
    }

    // ---------- main menu ----------

    private static void BuildMenu() {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        MainMenuManager mgr = Object.FindAnyObjectByType<MainMenuManager>();
        ConfigureScaler(canvas);
        Transform root = canvas.transform;
        Clear(root);

        Img(Stretch(Node("Background", root)), gradient, Color.white);

        // Floating jelly blocks for depth
        Color[] jelly = {
            new Color(0.12f, 0.88f, 0.75f), new Color(0.95f, 0.26f, 0.28f), new Color(1f, 0.76f, 0.08f),
            new Color(0.22f, 0.58f, 0.95f), new Color(0.15f, 0.82f, 0.4f), new Color(1f, 0.4f, 0.85f),
        };
        Vector2[] spots = { new(-390, 700), new(410, 640), new(-430, -160), new(440, -60), new(-330, -760), new(370, -700) };
        float[] sizes = { 150, 120, 110, 160, 130, 150 };
        for (int i = 0; i < spots.Length; i++) {
            RectTransform deco = Place(Node($"Jelly{i}", root), Center, spots[i], Vector2.one * sizes[i]);
            deco.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * (8f + i * 3f));
            Img(deco, rounded, new Color(jelly[i].r, jelly[i].g, jelly[i].b, 0.45f), sliced: true).pixelsPerUnitMultiplier = 1.6f;
            Img(Place(Node("Gloss", deco), new Vector2(0.5f, 1f), new Vector2(0f, -sizes[i] * 0.18f), new Vector2(sizes[i] * 0.55f, sizes[i] * 0.15f)),
                rounded, new Color(1f, 1f, 1f, 0.35f), sliced: true).pixelsPerUnitMultiplier = 4f;
            deco.gameObject.AddComponent<UiMotion>().Configure(UiMotion.Mode.Bob, 22f, 1.1f + i * 0.17f);
        }

        RectTransform logo = Place(Node("Logo", root), Center, new Vector2(0f, 330f), new Vector2(780f, 780f));
        Img(logo, S("Assets/Images/logo.png"), Color.white).preserveAspect = true;
        logo.gameObject.AddComponent<UiMotion>().Configure(UiMotion.Mode.Bob, 18f, 1.6f);

        RectTransform pill = Pill(root, "LevelPill", Center, new Vector2(0f, -150f), new Vector2(420f, 110f));
        TextMeshProUGUI levelText = Label(pill, "Level 1", 60f, Center, new Vector2(0f, 2f), pill.sizeDelta);

        // Pulse lives on a wrapper so it doesn't fight ButtonFx's press scale
        RectTransform play = Place(Node("PlayButton", root), Center, new Vector2(0f, -430f), new Vector2(560f, 216f));
        play.gameObject.AddComponent<UiMotion>().Configure(UiMotion.Mode.Pulse, 0.05f, 3f);
        MakeButton(play, "Button", S(Theme + "Buttons/Button Green.png"), Center, Vector2.zero, play.sizeDelta,
            mgr.OnStartButtonClicked, "PLAY");

        RectTransform track = Place(Node("LoadingBar", root), new Vector2(0.5f, 0f), new Vector2(0f, 260f), new Vector2(760f, 84f));
        Img(track, S(Theme + "Progress Bars/Progress Bar Background.png"), Color.white);
        Image fill = Img(Stretch(Node("Fill", track), 10f), S(Theme + "Progress Bars/Progress Bar Green.png"), Color.white);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0f;
        Label(track, "Loading...", 46f, new Vector2(0.5f, 1f), new Vector2(0f, 50f), new Vector2(600f, 70f));

        SoundButton(root, new Vector2(1f, 1f), new Vector2(-110f, -110f));

        Set(mgr, "loadingBar", fill);
        Set(mgr, "startButton", play.gameObject);
        Set(mgr, "levelText", levelText);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------- gameplay ----------

    private static void BuildGameplay() {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
        Canvas canvas = GameObject.Find("UICanvas").GetComponent<Canvas>();
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        UIManager ui = Object.FindAnyObjectByType<UIManager>();
        GoalDisplay goals = Object.FindAnyObjectByType<GoalDisplay>();
        Camera cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        // Background stays behind the 3D board; HUD and popups move to an overlay so 3D never covers them
        GameObject oldBg = GameObject.Find("BackgroundCanvas");
        if (oldBg != null) Object.DestroyImmediate(oldBg);
        GameObject bgGo = new GameObject("BackgroundCanvas", typeof(RectTransform), typeof(Canvas)) { layer = 5 };
        Canvas bgCanvas = bgGo.GetComponent<Canvas>();
        bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        bgCanvas.worldCamera = cam;
        bgCanvas.planeDistance = 100f;
        ConfigureScaler(bgCanvas);
        Img(Stretch(Node("Background", bgGo.transform)), gradient, Color.white);

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        ConfigureScaler(canvas);
        Transform root = canvas.transform;
        Clear(root, goals.gameObject, ui.gameObject);

        foreach (string pad in new[] { "SpawnA", "SpawnB" }) {
            GameObject p = GameObject.Find(pad);
            if (p != null && p.TryGetComponent(out MeshRenderer mr)) mr.sharedMaterial = padMaterial;
        }

        // Top bar
        Sprite square = S(Theme + "Buttons/Misc/Small Square Button Purple.png");
        MakeButton(root, "HomeButton", S(Theme + "Buttons/Misc/Small Square Button Pink.png"), new Vector2(0f, 1f),
            new Vector2(110f, -110f), new Vector2(124f, 134f), gm.GoToMenu, icon: S(Theme + "White Icons/White Home 2.png"));
        MakeButton(root, "RetryButton", square, new Vector2(0f, 1f), new Vector2(250f, -110f), new Vector2(124f, 134f),
            gm.RetryLevel, icon: S(Theme + "White Icons/White Return.png"));
        SoundButton(root, new Vector2(1f, 1f), new Vector2(-110f, -110f));
        RectTransform titlePill = Pill(root, "LevelTitle", new Vector2(0.5f, 1f), new Vector2(60f, -110f), new Vector2(420f, 104f));
        TextMeshProUGUI title = Label(titlePill, "Level 1", 58f, Center, new Vector2(0f, 2f), titlePill.sizeDelta);

        // Goals strip (GoalDisplay fills it at runtime and sizes itself)
        RectTransform goalsRt = (RectTransform)goals.transform;
        goalsRt.anchorMin = goalsRt.anchorMax = goalsRt.pivot = new Vector2(0.5f, 1f);
        goalsRt.anchoredPosition = new Vector2(0f, -200f);
        Image goalsBg = goals.GetComponent<Image>();
        goalsBg.sprite = rounded;
        goalsBg.type = Image.Type.Sliced;
        goalsBg.color = new Color(0.08f, 0.02f, 0.2f, 0.45f);
        goalsBg.raycastTarget = false;
        Set(goals, "roundedSprite", rounded);
        Set(goals, "checkSprite", S(Theme + "Colored Icons/Check.png"));
        Set(goals, "fontAsset", font);
        SetFloat(goals, "cardWidth", 132f);
        SetFloat(goals, "cardHeight", 168f);
        SetFloat(goals, "blockSize", 84f);
        SetFloat(goals, "spacing", 18f);
        SetFloat(goals, "countFontSize", 44f);

        GameObject win = BuildPopup(root, gm, true);
        GameObject lose = BuildPopup(root, gm, false);
        ui.transform.SetAsLastSibling();

        Set(ui, "winPanel", win);
        Set(ui, "losePanel", lose);
        Set(gm, "levelTitleText", title);
        // Camera now reserves the HUD band itself, so less extra padding is needed
        CameraController camCtrl = Object.FindAnyObjectByType<CameraController>();
        SetFloat(camCtrl, "padding", 0.2f);
        Set(camCtrl, "hudCanvas", canvas);
        EditorSceneManager.SaveScene(scene);
    }

    private static GameObject BuildPopup(Transform root, GameManager gm, bool win) {
        RectTransform panel = Stretch(Node(win ? "WinPanel" : "LosePanel", root));
        Img(panel, null, new Color(0.05f, 0f, 0.12f, 0.75f)).raycastTarget = true; // dim + block board input

        RectTransform card = Place(Node("Card", panel), Center, new Vector2(0f, 40f), new Vector2(900f, 720f));
        Img(card, S(Theme + $"NEW Panels/Design 2 Ribbon 1 {(win ? "GREEN" : "RED")}.png"), Color.white).preserveAspect = true;
        card.gameObject.AddComponent<UiMotion>().Configure(UiMotion.Mode.PopIn, 0f, 0.45f, 0.05f);

        Label(card, win ? "LEVEL CLEAR!" : "OUT OF SPACE!", 72f, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(760f, 110f));

        if (win) {
            Sprite star = S(Theme + "Colored Icons/Star.png");
            (Vector2 pos, float size, float rot, float delay)[] stars = {
                (new Vector2(-230f, 70f), 170f, 14f, 0.35f), (new Vector2(0f, 110f), 220f, 0f, 0.5f), (new Vector2(230f, 70f), 170f, -14f, 0.65f),
            };
            foreach (var s in stars) {
                RectTransform rt = Place(Node("Star", card), Center, s.pos, Vector2.one * s.size);
                rt.localRotation = Quaternion.Euler(0f, 0f, s.rot);
                Img(rt, star, Color.white).preserveAspect = true;
                rt.gameObject.AddComponent<UiMotion>().Configure(UiMotion.Mode.PopIn, 0f, 0.35f, s.delay);
            }
        }
        else {
            RectTransform sad = Place(Node("SadIcon", card), Center, new Vector2(0f, 90f), new Vector2(200f, 200f));
            Img(sad, S(Theme + "White Icons/White Sad 1.png"), new Color(1f, 0.85f, 1f)).preserveAspect = true;
            sad.gameObject.AddComponent<UiMotion>().Configure(UiMotion.Mode.PopIn, 0f, 0.35f, 0.35f);
        }

        Label(card, win ? "Sweet job!" : "The board is full", 50f, Center, new Vector2(0f, -70f), new Vector2(760f, 80f));

        MakeButton(card, "HomeButton", S(Theme + "Buttons/Misc/Small Square Button Pink.png"), Center,
            new Vector2(-250f, -230f), new Vector2(140f, 150f), gm.GoToMenu, icon: S(Theme + "White Icons/White Home 2.png"));
        if (win) {
            MakeButton(card, "NextButton", S(Theme + "Buttons/Button Green.png"), Center, new Vector2(70f, -230f),
                new Vector2(400f, 155f), gm.LoadNextLevel, "NEXT");
        }
        else {
            MakeButton(card, "RetryButton", S(Theme + "Buttons/Button Yellow.png"), Center, new Vector2(70f, -230f),
                new Vector2(400f, 155f), gm.RetryLevel, "RETRY");
        }

        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }
}
