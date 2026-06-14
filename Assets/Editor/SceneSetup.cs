using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class SceneSetup
{
    // ── Sprite paths ──────────────────────────────────────────
    const string SP_TITLE_BG   = "Assets/Sprites/UI_Prodovzhyty.png";
    const string SP_BASE_BG    = "Assets/Sprites/BG_Nebo.png";
    const string SP_BTN_NORM   = "Assets/Sprites/MapElement/Btn_panel_norm.png";
    const string SP_BTN_HIGH   = "Assets/Sprites/MapElement/Btn_panel_high.png";
    const string SP_MAP_ELEM   = "Assets/Sprites/MapElement/MapElem.png";
    const string SP_RUNWAY     = "Assets/Sprites/MapElement/Zlitnia_smyga.png";
    const string SP_ANGAR      = "Assets/Sprites/MapElement/Angar.png";
    const string SP_FIELD      = "Assets/Sprites/MapElement/Osnovne_pole.png";
    const string SP_F16        = "Assets/Sprites/f16/IMG_20260602_220518_122(1).png";
    const string SP_BPLA       = "Assets/Sprites/BPLA/BLA.png";

    [MenuItem("SkyWar/Setup SplashScreen")]
    public static void SetupSplashScreenMenu() { SetupSplashScreen(); AssetDatabase.SaveAssets(); }

    // Підключає скрипти до вже готової SplashScreen сцени (не перезаписує об'єкти)
    [MenuItem("SkyWar/Wire SplashScreen Scripts")]
    public static void WireSplashScreenScripts()
    {
        // Камера — виправляємо чорний фон
        var camGo = GameObject.Find("Main Camera");
        if (camGo != null)
        {
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGo.transform.position = new Vector3(0, 0, -10);
        }

        // Canvas — додаємо CanvasGroup + SplashScreen
        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null) { Debug.LogError("Canvas не знайдено!"); return; }

        var cg = canvasGo.GetComponent<CanvasGroup>() ?? canvasGo.AddComponent<CanvasGroup>();

        var ss = canvasGo.GetComponent<SplashScreen>() ?? canvasGo.AddComponent<SplashScreen>();
        ss.fadeGroup    = cg;
        ss.fadeDuration = 0.6f;

        // Шукаємо кнопки за можливими назвами
        var startBtn = GameObject.Find("start") ?? GameObject.Find("кнопка початку гри");
        if (startBtn != null)
        {
            var bm = startBtn.GetComponent<ButtonMenu>() ?? startBtn.AddComponent<ButtonMenu>();
            bm.buttonType      = ButtonMenu.ButtonType.Start;
            bm.gameSceneName   = "Game";
            bm.buttonImage     = startBtn.GetComponent<UnityEngine.UI.Image>();
            bm.normalSprite    = LoadSprite(SP_BTN_NORM);
            bm.highlightSprite = LoadSprite(SP_BTN_HIGH);
        }
        else Debug.LogWarning("Кнопка Start не знайдена");

        var exitBtn = GameObject.Find("end") ?? GameObject.Find("кнопка виходу");
        if (exitBtn != null)
        {
            var bm = exitBtn.GetComponent<ButtonMenu>() ?? exitBtn.AddComponent<ButtonMenu>();
            bm.buttonType      = ButtonMenu.ButtonType.Exit;
            bm.buttonImage     = exitBtn.GetComponent<UnityEngine.UI.Image>();
            bm.normalSprite    = LoadSprite(SP_BTN_NORM);
            bm.highlightSprite = LoadSprite(SP_BTN_HIGH);
        }
        else Debug.LogWarning("Кнопка Exit не знайдена");

        // Зберігаємо сцену
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("✅ SplashScreen: скрипти підключено!");
    }

    [MenuItem("SkyWar/Setup PrepWindow UI")]
    public static void SetupPrepWindowMenu()
    {
        // Знаходимо або створюємо HUDCanvas
        var canvasGo = GameObject.Find("HUDCanvas") ?? GameObject.Find("Canvas");
        if (canvasGo == null)
        {
            canvasGo = CreateCanvas("HUDCanvas");
        }

        // Якщо PrepWindow вже є — не дублюємо
        if (canvasGo.GetComponent<PrepWindow>() != null)
        {
            Debug.Log("PrepWindow вже існує!");
            return;
        }

        var prepPanel = CreatePanel(canvasGo.transform, "PrepWindow");
        var rt = prepPanel.GetComponent<RectTransform>();
        Center(rt, new Vector2(360, 420), Vector2.zero);
        prepPanel.SetActive(false);

        var layout = prepPanel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 16, 16);
        layout.spacing = 10;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childControlHeight = false;
        layout.childControlWidth = true;

        Sprite norm = LoadSprite(SP_BTN_NORM);
        Sprite high = LoadSprite(SP_BTN_HIGH);

        var groundGo   = CreateSpriteButton(prepPanel.transform, "GroundBtn",   "Земля (ПВО)",  norm, high);
        var airToAirGo = CreateSpriteButton(prepPanel.transform, "AirToAirBtn", "Повітря (AA)", norm, high);
        var cruiseGo   = CreateSpriteButton(prepPanel.transform, "CruiseBtn",   "Крилата",      norm, high);

        // Висота кнопок
        foreach (var g in new[] { groundGo, airToAirGo, cruiseGo })
            g.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 70);

        // Fuel slider
        var sliderGo = new GameObject("FuelSlider");
        sliderGo.transform.SetParent(prepPanel.transform, false);
        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
        sliderGo.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 40);

        var confirmGo = CreateSpriteButton(prepPanel.transform, "ConfirmBtn", "Підтвердити ✓", norm, high);
        confirmGo.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 70);

        // Підключаємо PrepWindow
        var pw = canvasGo.AddComponent<PrepWindow>();
        pw.panel        = prepPanel;
        pw.groundBtn    = groundGo.GetComponent<Button>();
        pw.airToAirBtn  = airToAirGo.GetComponent<Button>();
        pw.cruiseBtn    = cruiseGo.GetComponent<Button>();
        pw.fuelSlider   = slider;
        pw.confirmBtn   = confirmGo.GetComponent<Button>();
        pw.groundHighlight = groundGo.GetComponent<Image>();
        pw.aaHighlight     = airToAirGo.GetComponent<Image>();
        pw.cruiseHighlight = cruiseGo.GetComponent<Image>();

        EditorSceneManager.SaveOpenScenes();
        Debug.Log("✅ PrepWindow UI створено!");
    }

    [MenuItem("SkyWar/Setup Game Scene")]
    public static void SetupGameMenu() { SetupGame(); AssetDatabase.SaveAssets(); }

    [MenuItem("SkyWar/Setup All Scenes")]
    public static void SetupAll()
    {
        SetupSplashScreen();
        SetupMainBase();
        SetupGame();
        SetupGameOver();
        ConfigureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("✅ SkyWar: всі сцени налаштовані!");
    }

    // ── SplashScreen ─────────────────────────────────────────

    static void SetupSplashScreen()
    {
        var scene = NewScene("SplashScreen");

        var camGo = new GameObject("Main Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.05f, 0.08f, 0.12f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();

        // Порожній Canvas 1920×1080 — наповниш сам
        var canvas = CreateCanvas("Canvas");

        EditorSceneManager.SaveScene(scene, ScenePath("SplashScreen"));
    }

    // ── MainBase ─────────────────────────────────────────────

    static void SetupMainBase()
    {
        var scene = NewScene("MainBase");

        var camGo = new GameObject("Main Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.53f, 0.81f, 0.98f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();

        AddGlobalLight2D();

        // Основне поле (Osnovne_pole.png 1672×941, ratio 16:9) — фон на весь екран
        FullScreenBackground("BgCanvas", SP_FIELD, -10);

        var dbGo = new GameObject("GameDatabase");
        dbGo.AddComponent<GameDatabase>();

        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();

        var rsGo = new GameObject("RearmStation");
        rsGo.AddComponent<RearmStation>();

        // Zones — позиції прив'язані до референс-картинки (camera 17.78×10 world units)
        // Ангари: 3 в ряд по центру нижньої частини екрана
        // Angar.png 1938×1177 (19.38×11.77 wu) → scale 0.145 → 2.81×1.70 wu
        var zonesRoot = new GameObject("Zones");
        var hangar1 = CreateZone(zonesRoot.transform, "Hangar1",      ZoneType.Hangar,
            new Vector2(-3.0f, -0.5f), LoadSprite(SP_ANGAR), new Vector2(2.8f, 1.8f), 0.145f);
        var hangar2 = CreateZone(zonesRoot.transform, "Hangar2",      ZoneType.Hangar,
            new Vector2( 0.0f, -0.5f), LoadSprite(SP_ANGAR), new Vector2(2.8f, 1.8f), 0.145f);
        var hangar3 = CreateZone(zonesRoot.transform, "Hangar3",      ZoneType.Hangar,
            new Vector2( 3.0f, -0.5f), LoadSprite(SP_ANGAR), new Vector2(2.8f, 1.8f), 0.145f);

        // Prep-майданчики: по краях екрана
        // MapElem.png 1198×432 (11.98×4.32 wu) → scale 0.25 → 3.0×1.08 wu
        var prepL   = CreateZone(zonesRoot.transform, "PrepLeft",     ZoneType.PrepArea,
            new Vector2(-6.3f, -0.2f), LoadSprite(SP_MAP_ELEM), new Vector2(3.0f, 1.2f), 0.25f);
        var prepR   = CreateZone(zonesRoot.transform, "PrepRight",    ZoneType.PrepArea,
            new Vector2( 6.3f, -0.2f), LoadSprite(SP_MAP_ELEM), new Vector2(3.0f, 1.2f), 0.25f);

        // Злітна смуга: внизу, повна ширина екрана
        // Zlitnia_smyga.png 5597×496 (55.97×4.96 wu) → scale 0.286 → 16.0×1.42 wu
        var runway  = CreateZone(zonesRoot.transform, "Runway",       ZoneType.Runway,
            new Vector2( 0.0f, -1.8f), LoadSprite(SP_RUNWAY),   new Vector2(16.0f, 1.4f), 0.286f);

        // Станція переозброєння: за ангарами
        var rearm   = CreateZone(zonesRoot.transform, "RearmStation", ZoneType.RearmStation,
            new Vector2( 0.0f,  0.5f), LoadSprite(SP_MAP_ELEM), new Vector2(2.0f, 1.0f), 0.25f);

        // UI Canvas (HUD)
        var canvas = CreateCanvas("HUDCanvas");

        // Hearts
        var heartsRoot = new GameObject("Hearts");
        heartsRoot.transform.SetParent(canvas.transform, false);
        var heartsRect = heartsRoot.AddComponent<RectTransform>();
        heartsRect.anchorMin = new Vector2(0, 1);
        heartsRect.anchorMax = new Vector2(0, 1);
        heartsRect.pivot     = new Vector2(0, 1);
        heartsRect.anchoredPosition = new Vector2(10, -10);
        var hLayout = heartsRoot.AddComponent<HorizontalLayoutGroup>();
        hLayout.spacing = 5;

        var hearts = new System.Collections.Generic.List<GameObject>();
        for (int i = 0; i < 3; i++)
        {
            var h = CreateImage(heartsRoot.transform, $"Heart{i + 1}");
            h.color = Color.red;
            h.rectTransform.sizeDelta = new Vector2(30, 30);
            hearts.Add(h.gameObject);
        }

        var storeText = CreateTMPText(canvas.transform, "StorePointsText", "0");
        storeText.fontSize = 24;
        storeText.color = Color.yellow;
        TopRight(storeText.rectTransform, new Vector2(150, 36), new Vector2(-10, -10));

        var scoreText = CreateTMPText(canvas.transform, "ScorePointsText", "0");
        scoreText.fontSize = 24;
        scoreText.color = Color.white;
        TopRight(scoreText.rectTransform, new Vector2(150, 36), new Vector2(-10, -46));

        // PrepWindow
        var prepPanel = CreatePanel(canvas.transform, "PrepWindow");
        Center(prepPanel.GetComponent<RectTransform>(), new Vector2(320, 360), Vector2.zero);
        prepPanel.SetActive(false);
        var pw = canvas.AddComponent<PrepWindow>();
        pw.panel = prepPanel;

        var prepLayout = prepPanel.AddComponent<VerticalLayoutGroup>();
        prepLayout.padding = new RectOffset(10, 10, 10, 10);
        prepLayout.spacing = 8;

        pw.groundBtn   = CreateSpriteButton(prepPanel.transform, "GroundBtn",   "Земля (ПВО)", LoadSprite(SP_BTN_NORM), LoadSprite(SP_BTN_HIGH)).GetComponent<Button>();
        pw.airToAirBtn = CreateSpriteButton(prepPanel.transform, "AirToAirBtn", "Повітря (AA)", LoadSprite(SP_BTN_NORM), LoadSprite(SP_BTN_HIGH)).GetComponent<Button>();
        pw.cruiseBtn   = CreateSpriteButton(prepPanel.transform, "CruiseBtn",   "Крилата",      LoadSprite(SP_BTN_NORM), LoadSprite(SP_BTN_HIGH)).GetComponent<Button>();

        var sliderGo = new GameObject("FuelSlider");
        sliderGo.transform.SetParent(prepPanel.transform, false);
        pw.fuelSlider = sliderGo.AddComponent<Slider>();
        sliderGo.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 30);

        pw.confirmBtn = CreateSpriteButton(prepPanel.transform, "ConfirmBtn", "Підтвердити", LoadSprite(SP_BTN_NORM), LoadSprite(SP_BTN_HIGH)).GetComponent<Button>();

        pw.groundHighlight  = pw.groundBtn.GetComponent<Image>();
        pw.aaHighlight      = pw.airToAirBtn.GetComponent<Image>();
        pw.cruiseHighlight  = pw.cruiseBtn.GetComponent<Image>();

        // Return queue panel
        var returnPanel = new GameObject("ReturnQueuePanel");
        returnPanel.transform.SetParent(canvas.transform, false);
        var rpRect = returnPanel.AddComponent<RectTransform>();
        rpRect.anchorMin = new Vector2(1, 0);
        rpRect.anchorMax = new Vector2(1, 0);
        rpRect.pivot = new Vector2(1, 0);
        rpRect.anchoredPosition = new Vector2(-10, 10);
        returnPanel.AddComponent<HorizontalLayoutGroup>();

        // Shop button
        var shopBtn = CreateSpriteButton(canvas.transform, "ShopButton", "Магазин",
            LoadSprite(SP_BTN_NORM), LoadSprite(SP_BTN_HIGH));
        BottomLeft(shopBtn.GetComponent<RectTransform>(), new Vector2(140, 50), new Vector2(10, 10));

        // ShopPanel
        var shopPanelGo = CreatePanel(canvas.transform, "ShopPanel");
        Center(shopPanelGo.GetComponent<RectTransform>(), new Vector2(400, 500), Vector2.zero);
        shopPanelGo.SetActive(false);
        var sp = canvas.AddComponent<ShopPanel>();
        sp.panel = shopPanelGo;
        sp.hangars = new System.Collections.Generic.List<Zone> { hangar1, hangar2, hangar3 };

        var shopContainer = new GameObject("ItemContainer");
        shopContainer.transform.SetParent(shopPanelGo.transform, false);
        var scRect = shopContainer.AddComponent<RectTransform>();
        Stretch(scRect);
        shopContainer.AddComponent<VerticalLayoutGroup>();
        sp.itemContainer = shopContainer.transform;

        shopBtn.GetComponent<Button>().onClick.AddListener(sp.Toggle);

        gm.heartIcons       = hearts;
        gm.storePointsText  = storeText;
        gm.scorePointsText  = scoreText;
        gm.returnQueuePanel = returnPanel.transform;

        EditorSceneManager.SaveScene(scene, ScenePath("MainBase"));
    }

    // ── Game ──────────────────────────────────────────────────

    static void SetupGame()
    {
        var scene = NewScene("Game");

        var camGo = new GameObject("Main Camera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.53f, 0.81f, 0.98f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();

        AddGlobalLight2D();

        // Той самий фон що й у MainBase — Osnovne_pole.png повністю покриває екран
        FullScreenBackground("BgCanvas", SP_FIELD, -10);

        // Вороги летять зверху (y≈1.5 до 4.0) — нижня частина це база
        var wmGo = new GameObject("WaveManager");
        var wm = wmGo.AddComponent<WaveManager>();

        // Spawn праворуч за екраном на висоті неба
        var spawnPoint = new GameObject("SpawnPoint");
        spawnPoint.transform.position = new Vector3(11f, 2.0f, 0f);
        wm.spawnPoint = spawnPoint.transform;

        // Маршрут: справа наліво через небо над базою
        var wpA = new GameObject("WaypointA");
        wpA.transform.position = new Vector3(-11f, 2.0f, 0f);

        EditorSceneManager.SaveScene(scene, ScenePath("Game"));
    }

    // ── GameOver ──────────────────────────────────────────────

    static void SetupGameOver()
    {
        var scene = NewScene("GameOver");

        new GameObject("Main Camera").AddComponent<Camera>().gameObject.AddComponent<AudioListener>();

        var canvas = CreateCanvas("Canvas");

        var title = CreateTMPText(canvas.transform, "GameOverText", "GAME OVER");
        title.fontSize = 72;
        title.color = Color.red;
        title.alignment = TextAlignmentOptions.Center;
        Center(title.rectTransform, new Vector2(600, 100), new Vector2(0, 60));

        var btn = CreateSpriteButton(canvas.transform, "RestartButton", "Знову",
            LoadSprite(SP_BTN_NORM), LoadSprite(SP_BTN_HIGH));
        Center(btn.GetComponent<RectTransform>(), new Vector2(240, 70), new Vector2(0, -40));

        var go = new GameObject("GameOverUI");
        go.AddComponent<GameOverUI>();

        EditorSceneManager.SaveScene(scene, ScenePath("GameOver"));
    }

    // ── Build Settings ────────────────────────────────────────

    static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath("SplashScreen"), true),
            new EditorBuildSettingsScene(ScenePath("MainBase"),     true),
            new EditorBuildSettingsScene(ScenePath("Game"),         true),
            new EditorBuildSettingsScene(ScenePath("GameOver"),     true),
        };
    }

    // ── Helpers ───────────────────────────────────────────────

    static Sprite LoadSprite(string path)
    {
        // Якщо спрайт імпортований у Multiple-режимі — виправляємо на Single
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;

        Debug.LogWarning("[SceneSetup] Sprite not found: " + path);
        return null;
    }

    static UnityEngine.SceneManagement.Scene NewScene(string name)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = name;
        return scene;
    }

    static string ScenePath(string name) => $"Assets/Scenes/{name}.unity";

    // Створює зону з BoxCollider2D у world-space і окремим дочірнім спрайтом.
    // spriteScale застосовується тільки до візуального child-об'єкта, не до collider-а.
    static Zone CreateZone(Transform parent, string name, ZoneType type, Vector2 pos,
        Sprite sprite, Vector2 colliderSize, float spriteScale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(pos.x, pos.y, 0);
        go.layer = 6; // Zone layer

        var col = go.AddComponent<BoxCollider2D>();
        col.size = colliderSize;

        var zone = go.AddComponent<Zone>();
        zone.zoneType = type;

        // Спрайт у дочірньому об'єкті, щоб масштаб не впливав на collider
        var vis = new GameObject("Visual");
        vis.transform.SetParent(go.transform, false);
        vis.transform.localScale = new Vector3(spriteScale, spriteScale, 1f);

        var sr = vis.AddComponent<SpriteRenderer>();
        sr.material = UnlitSpriteMaterial();
        if (sprite != null)
        {
            sr.sprite = sprite;
            sr.color = Color.white;
        }
        else
        {
            sr.color = type switch
            {
                ZoneType.Hangar       => new Color(0.2f, 0.4f, 0.8f, 0.35f),
                ZoneType.PrepArea     => new Color(0.8f, 0.8f, 0.2f, 0.35f),
                ZoneType.Runway       => new Color(0.2f, 0.8f, 0.2f, 0.35f),
                ZoneType.RearmStation => new Color(0.8f, 0.4f, 0.2f, 0.35f),
                _ => Color.white
            };
        }

        return zone;
    }

    // Canvas Image що розтягується на весь екран — для фонів сцен
    static void FullScreenBackground(string canvasName, string spritePath, int sortOrder)
    {
        var cvGo = CreateCanvas(canvasName);
        cvGo.GetComponent<Canvas>().sortingOrder = sortOrder;
        var img = CreateImage(cvGo.transform, "Background");
        img.sprite = LoadSprite(spritePath);
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static GameObject CreateCanvas(string name)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        go.AddComponent<GraphicRaycaster>();
        return go;
    }

    static Image CreateImage(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<Image>();
    }

    static TMP_Text CreateTMPText(Transform parent, string name, string text)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        return tmp;
    }

    // Button з реальним спрайтом замість кольорового прямокутника
    static GameObject CreateSpriteButton(Transform parent, string name, string label,
        Sprite normal, Sprite highlighted)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var img = go.AddComponent<Image>();
        if (normal != null)
        {
            img.sprite = normal;
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.2f, 0.3f, 0.5f);
        }

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor      = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.95f, 1f);
        colors.pressedColor     = new Color(0.6f, 0.7f, 0.8f);
        btn.colors = colors;

        if (highlighted != null)
        {
            var spriteState = btn.spriteState;
            spriteState.highlightedSprite = highlighted;
            btn.spriteState = spriteState;
            btn.transition = Selectable.Transition.SpriteSwap;
        }

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.fontStyle = FontStyles.Bold;
        Stretch(tmp.rectTransform);

        return go;
    }

    // Стара версія для зворотної сумісності
    static GameObject CreateButton(Transform parent, string name, string label) =>
        CreateSpriteButton(parent, name, label, null, null);

    static GameObject CreatePanel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.95f);
        return go;
    }

    // ── RectTransform helpers ─────────────────────────────────

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Center(RectTransform rt, Vector2 size, Vector2 offset)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;
    }

    static void TopRight(RectTransform rt, Vector2 size, Vector2 offset)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;
    }

    static void BottomLeft(RectTransform rt, Vector2 size, Vector2 offset)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;
    }

    static Material UnlitSpriteMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                  ?? Shader.Find("Sprites/Default");
        return shader != null ? new Material(shader) : null;
    }

    static void AddGlobalLight2D()
    {
        var go = new GameObject("GlobalLight2D");
        var light2d = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light2d.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
        light2d.intensity = 1f;
    }
}
