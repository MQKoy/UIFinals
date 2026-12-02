using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class ThornEmberSceneBuilder
{
    public static string Base
    {
        get
        {
            const string tail = "/Editor/ThornEmberSceneBuilder.cs";
            foreach (var guid in AssetDatabase.FindAssets("ThornEmberSceneBuilder t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(tail)) return path.Substring(0, path.Length - tail.Length);
            }
            return "Assets/ThornAndEmber";
        }
    }
    public static string GenDir => Base + "/UI/Generated";
    public static string FontDir => Base + "/UI/Fonts";
    public static string ScenePath => Base + "/Scenes/ThornAndEmber.unity";

    static TMP_FontAsset fontBold, fontSemi, fontBody;

    [MenuItem("Thorn & Ember/Build UI Scene")]
    public static void BuildMenu() => Build(true);

    [MenuItem("Thorn & Ember/Open Scene")]
    public static void OpenScene()
    {
        if (!File.Exists(ScenePath)) { Build(true); return; }
        EditorSceneManager.OpenScene(ScenePath);
    }

    public static bool Build(bool interactive)
    {
        if (TMP_Settings.instance == null)
        {
            bool started = TryImportTmpEssentials();
            if (started)
            {
                Debug.Log("[Thorn & Ember] Importing TextMesh Pro essentials, the scene will build right after.");
                EditorApplication.delayCall += () =>
                {
                    if (TMP_Settings.instance != null) Build(interactive);
                    else Debug.LogWarning("[Thorn & Ember] TMP essentials are still missing. Use Window > TextMeshPro > Import TMP Essential Resources, then Thorn & Ember > Build UI Scene.");
                };
                return false;
            }
            const string msg = "TextMesh Pro essential resources are missing.\n\n" +
                               "Open  Window > TextMeshPro > Import TMP Essential Resources,  import them, then run  Thorn & Ember > Build UI Scene.";
            if (interactive) EditorUtility.DisplayDialog("Thorn & Ember", msg, "OK");
            else Debug.LogWarning("[Thorn & Ember] " + msg);
            return false;
        }

        ImportSprites();
        BuildFonts();

        Directory.CreateDirectory(Base + "/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCameraAndEventSystem();
        BuildCanvas();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.productName = "Thorn and Ember";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;

        AssetDatabase.SaveAssets();
        Debug.Log("[Thorn & Ember] UI scene built: " + ScenePath + "  -  set the Game view to 1920x1080 and press Play.");
        if (interactive) EditorUtility.DisplayDialog("Thorn & Ember", "Scene built:\n" + ScenePath + "\n\nSet the Game view to Full HD (1920x1080) and press Play.", "OK");
        return true;
    }

    static bool TryImportTmpEssentials()
    {
        try
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = asm.GetType("TMPro.TMP_PackageResourceImporter");
                if (type == null) continue;
                var method = type.GetMethod("ImportResources",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                if (method == null) continue;
                method.Invoke(null, new object[] { true, false, false });
                return true;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Thorn & Ember] Could not auto-import TMP essentials: " + e.Message);
        }
        return false;
    }


    static void ImportSprites()
    {
        var borders = new System.Collections.Generic.Dictionary<string, int>
        {
            { "frame_slice", 12 }, { "panel_dark", 20 }, { "panel_parchment", 48 }
        };

        foreach (var path in Directory.GetFiles(GenDir, "*.png"))
        {
            string p = path.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(p);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 2048;
            ti.spritePixelsPerUnit = 100;
            if (borders.TryGetValue(name, out int b)) ti.spriteBorder = new Vector4(b, b, b, b);
            ti.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{GenDir}/{name}.png");

    static void BuildFonts()
    {
        fontBold = MakeFont("CrimsonText-Bold");
        fontSemi = MakeFont("CrimsonText-SemiBold");
        fontBody = MakeFont("CrimsonText-Regular");
    }

    static TMP_FontAsset MakeFont(string file)
    {
        string assetPath = $"{FontDir}/{file} SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{file}.ttf");
        if (font == null)
        {
            Debug.LogWarning($"[Thorn & Ember] Font {file}.ttf not found, using the TMP default font.");
            return TMP_Settings.defaultFontAsset;
        }

        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = file + " SDF";
        AssetDatabase.CreateAsset(fa, assetPath);
        fa.material.name = file + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        if (fa.atlasTexture != null)
        {
            fa.atlasTexture.name = file + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        }
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }


    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(l, b);
        r.offsetMax = new Vector2(-rt, -t);
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    static readonly Vector2 TopLeft = new Vector2(0, 1), TopCenter = new Vector2(0.5f, 1), TopRight = new Vector2(1, 1);
    static readonly Vector2 BottomLeft = new Vector2(0, 0), BottomCenter = new Vector2(0.5f, 0), BottomRight = new Vector2(1, 0);
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f), MidLeft = new Vector2(0, 0.5f), MidRight = new Vector2(1, 0.5f);

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type = Image.Type.Simple, bool raycast = false)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = type;
        img.raycastTarget = raycast;
        return img;
    }

    static TextMeshProUGUI NewText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal, float spacing = 0f)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.characterSpacing = spacing;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static LayoutElement Le(GameObject go, float w = -1, float h = -1, float fw = -1, float fh = -1)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (w >= 0) le.preferredWidth = w;
        if (h >= 0) le.preferredHeight = h;
        if (fw >= 0) le.flexibleWidth = fw;
        if (fh >= 0) le.flexibleHeight = fh;
        return le;
    }

    static VerticalLayoutGroup VLayout(GameObject go, int pad, float spacing, TextAnchor align = TextAnchor.UpperCenter, bool ctrlW = true, bool ctrlH = true)
    {
        var v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(pad, pad, pad, pad);
        v.spacing = spacing;
        v.childAlignment = align;
        v.childControlWidth = ctrlW;
        v.childControlHeight = ctrlH;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;
        return v;
    }

    static HorizontalLayoutGroup HLayout(GameObject go, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = align;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return h;
    }


    static Button NewButton(string name, Transform parent, string label, float w, float h, float fontSize = 34, bool stretchWidth = false)
    {
        var rt = NewRect(name, parent);
        rt.sizeDelta = new Vector2(w, h);

        var fill = rt.gameObject.AddComponent<Image>();
        fill.sprite = Spr("white");
        fill.color = UIPalette.InkSoft;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = fill;
        btn.transition = Selectable.Transition.None;

        rt.gameObject.AddComponent<CanvasGroup>();
        Le(rt.gameObject, w, h, stretchWidth ? 1 : 0);

        var frame = NewImage("Frame", rt, Spr("frame_slice"), new Color(0.62f, 0.55f, 0.4f, 1f), Image.Type.Sliced);
        Stretch(frame.rectTransform);

        var marker = NewImage("Marker", rt, Spr("diamond"), UIPalette.GoldBright);
        Place(marker.rectTransform, MidLeft, new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(14, 14));

        var text = NewText("Label", rt, label, fontSemi, fontSize, UIPalette.Cream, TextAlignmentOptions.Center, FontStyles.UpperCase, 4f);
        Stretch(text.rectTransform, 10, 0, 10, 0);
        text.textWrappingMode = TextWrappingModes.NoWrap;

        var fb = rt.gameObject.AddComponent<ButtonFeedback>();
        fb.fill = fill;
        fb.frame = frame;
        fb.marker = marker;
        fb.label = text;
        return btn;
    }

    static RectTransform NewDivider(Transform parent, Color color, float width, string name = "Divider")
    {
        var img = NewImage(name, parent, Spr("line_fade"), color);
        img.rectTransform.sizeDelta = new Vector2(width, 6);
        Le(img.gameObject, width, 14, 1);
        return img.rectTransform;
    }

    static ScreenPanel NewScreen(string name, Transform parent, ScreenPanel.Style style, float dim)
    {
        var rt = NewRect(name, parent);
        Stretch(rt);
        rt.gameObject.AddComponent<CanvasGroup>();
        var sp = rt.gameObject.AddComponent<ScreenPanel>();
        sp.style = style;
        if (dim > 0f)
        {
            var d = NewImage("Dim", rt, Spr("white"), new Color(0.03f, 0.02f, 0.01f, dim), Image.Type.Simple, true);
            Stretch(d.rectTransform);
        }
        return sp;
    }

    static RectTransform NewCard(Transform parent, string name, float w, float h, bool hasLayout = true)
    {
        var img = NewImage(name, parent, Spr("panel_parchment"), Color.white, Image.Type.Sliced, true);
        var rt = img.rectTransform;
        Place(rt, Center, Center, Vector2.zero, new Vector2(w, h));
        return rt;
    }

    static Image NewBackdrop(string name, Transform parent, string sprite)
    {
        var img = NewImage(name, parent, Spr(sprite), Color.white);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = Center;
        rt.pivot = Center;
        rt.anchoredPosition = Vector2.zero;
        var fit = img.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1080f;
        return img;
    }

    static Image NewVignette(Transform parent, float alpha)
    {
        var v = NewImage("Vignette", parent, Spr("vignette"), new Color(0, 0, 0, alpha));
        Stretch(v.rectTransform);
        return v;
    }

    static RectTransform NewHudPanel(string name, Transform parent)
    {
        var img = NewImage(name, parent, Spr("panel_dark"), Color.white, Image.Type.Sliced);
        return img.rectTransform;
    }

    static void NewBar(Transform parent, string name, Color fillColor, out Image fill, out Image ghost, bool withGhost)
    {
        var track = NewImage(name, parent, Spr("white"), new Color(0.05f, 0.035f, 0.02f, 0.95f));
        var frame = NewImage("Frame", track.transform, Spr("frame_slice"), new Color(0.62f, 0.55f, 0.4f, 1f), Image.Type.Sliced);
        Stretch(frame.rectTransform);
        ghost = null;
        if (withGhost)
        {
            ghost = NewImage("Ghost", track.transform, Spr("white"), new Color(0.93f, 0.72f, 0.5f, 0.9f));
            ghost.type = Image.Type.Filled;
            ghost.fillMethod = Image.FillMethod.Horizontal;
            ghost.fillOrigin = 0;
            Stretch(ghost.rectTransform, 4, 4, 4, 4);
        }
        fill = NewImage("Fill", track.transform, Spr("white"), fillColor);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        Stretch(fill.rectTransform, 4, 4, 4, 4);
        frame.transform.SetAsLastSibling();
    }


    static void CreateCameraAndEventSystem()
    {
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var c = cam.GetComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = UIPalette.Ink;
        c.orthographic = true;
        c.cullingMask = 0;

        var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }


    static void BuildCanvas()
    {
        var canvasGo = new GameObject("UI_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        var manager = canvasGo.AddComponent<UIManager>();
        var screens = NewRect("Screens", canvasGo.transform);
        Stretch(screens);

        var mainMenu = BuildMainMenu(screens, manager, out var menuCtrl);
        var gameplay = BuildGameplay(screens, manager, out var hud);
        var pause = BuildPause(screens, manager);
        var tutorial = BuildTutorial(screens, out var tutCtrl);
        var options = BuildOptions(screens, manager);
        var credits = BuildCredits(screens, manager);
        var transition = BuildTransition(canvasGo.transform);

        manager.mainMenu = mainMenu;
        manager.gameplay = gameplay;
        manager.pause = pause;
        manager.tutorial = tutorial;
        manager.options = options;
        manager.credits = credits;
        manager.transition = transition;
        manager.menuController = menuCtrl;
        manager.tutorialController = tutCtrl;
        manager.hud = hud;
    }


    static ScreenPanel BuildMainMenu(Transform parent, UIManager m, out MainMenuController ctrl)
    {
        var panel = NewScreen("MainMenu", parent, ScreenPanel.Style.Fade, 0f);
        var bg = NewBackdrop("Background", panel.transform, "bg_menu");
        NewVignette(panel.transform, 0.55f);

        var titleGroup = NewRect("TitleGroup", panel.transform);
        Place(titleGroup, TopCenter, TopCenter, new Vector2(0, -36), new Vector2(1400, 300));
        var titleCg = titleGroup.gameObject.AddComponent<CanvasGroup>();

        var crest = NewImage("Crest", titleGroup, Spr("crest"), Color.white);
        Place(crest.rectTransform, TopCenter, TopCenter, new Vector2(0, 0), new Vector2(92, 109));
        var title = NewText("Title", titleGroup, GameInfo.Title, fontBold, 124, UIPalette.Cream, TextAlignmentOptions.Center, FontStyles.Normal, 14f);
        Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -118), new Vector2(1400, 160));
        title.textWrappingMode = TextWrappingModes.NoWrap;
        var diamond = NewImage("DividerDiamond", titleGroup, Spr("diamond"), UIPalette.Gold);
        Place(diamond.rectTransform, BottomCenter, Center, new Vector2(0, -12), new Vector2(20, 20));

        var divider = NewImage("DividerLine", panel.transform, Spr("line_fade"), UIPalette.Gold);
        Place(divider.rectTransform, TopCenter, Center, new Vector2(0, -352), new Vector2(720, 6));

        var subtitle = NewText("Subtitle", panel.transform, GameInfo.Subtitle, fontBody, 40, UIPalette.Gold, TextAlignmentOptions.Center, FontStyles.Italic, 3f);
        Place(subtitle.rectTransform, TopCenter, TopCenter, new Vector2(0, -378), new Vector2(900, 54));
        var subtitleCg = subtitle.gameObject.AddComponent<CanvasGroup>();

        var stack = NewRect("ButtonStack", panel.transform);
        Place(stack, TopCenter, TopCenter, new Vector2(0, -470), new Vector2(560, 470));
        VLayout(stack.gameObject, 0, 14);

        var play = NewButton("PlayButton", stack, "Play", 520, 74);
        var how = NewButton("HowToPlayButton", stack, "How to Play", 520, 74);
        var opt = NewButton("OptionsButton", stack, "Options", 520, 74);
        var cred = NewButton("CreditsButton", stack, "Credits", 520, 74);
        var quit = NewButton("QuitButton", stack, "Quit", 520, 74);

        var footer = NewText("Footer", panel.transform, GameInfo.Genre + "     |     " + GameInfo.Version, fontBody, 26, UIPalette.Muted);
        Place(footer.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 26), new Vector2(1500, 40));
        var footerCg = footer.gameObject.AddComponent<CanvasGroup>();

        ctrl = panel.gameObject.AddComponent<MainMenuController>();
        ctrl.background = bg.rectTransform;
        ctrl.titleRect = titleGroup;
        ctrl.title = titleCg;
        ctrl.divider = divider.rectTransform;
        ctrl.dividerWidth = 720f;
        ctrl.subtitle = subtitleCg;
        ctrl.buttons = new[]
        {
            play.GetComponent<CanvasGroup>(), how.GetComponent<CanvasGroup>(), opt.GetComponent<CanvasGroup>(),
            cred.GetComponent<CanvasGroup>(), quit.GetComponent<CanvasGroup>()
        };
        ctrl.footer = footerCg;

        m.playButton = play;
        m.howToPlayButton = how;
        m.menuOptionsButton = opt;
        m.creditsButton = cred;
        m.quitButton = quit;
        return panel;
    }


    static ScreenPanel BuildGameplay(Transform parent, UIManager m, out HUDController hud)
    {
        var panel = NewScreen("Gameplay", parent, ScreenPanel.Style.Fade, 0f);
        NewBackdrop("SimulatedWorld", panel.transform, "bg_game");
        NewVignette(panel.transform, 0.4f);

        hud = panel.gameObject.AddComponent<HUDController>();
        var hudRoot = NewRect("HUD", panel.transform);
        Stretch(hudRoot);

        var cross = NewImage("Crosshair", hudRoot, Spr("diamond"), new Color(UIPalette.Cream.r, UIPalette.Cream.g, UIPalette.Cream.b, 0.8f));
        Place(cross.rectTransform, Center, Center, Vector2.zero, new Vector2(10, 10));

        var prompt = NewHudPanel("InteractPrompt", hudRoot);
        Place(prompt, Center, Center, new Vector2(0, -90), new Vector2(380, 60));
        var promptCg = prompt.gameObject.AddComponent<CanvasGroup>();
        var promptText = NewText("Text", prompt, "<color=#EBCB78>E</color>   Search the coin purse", fontSemi, 28, UIPalette.Cream);
        Stretch(promptText.rectTransform);

        var status = NewHudPanel("StatusPanel", hudRoot);
        Place(status, TopLeft, TopLeft, new Vector2(40, -40), new Vector2(520, 0));
        VLayout(status.gameObject, 22, 12);
        status.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        BarRow(status, "HealthRow", "HEALTH", UIPalette.Oxblood, true, out var healthFill, out var healthGhost, out var healthValue);
        BarRow(status, "StaminaRow", "STAMINA", UIPalette.Moss, false, out var staminaFill, out _, out var staminaValue);

        var coinPanel = NewHudPanel("GroschenCounter", hudRoot);
        Place(coinPanel, TopLeft, TopLeft, new Vector2(40, -222), new Vector2(240, 64));
        HLayout(coinPanel.gameObject, 14).padding = new RectOffset(20, 20, 8, 8);
        var coinIcon = NewImage("CoinIcon", coinPanel, Spr("icon_coin"), Color.white);
        Le(coinIcon.gameObject, 44, 44);
        var coinText = NewText("CoinText", coinPanel, "0", fontBold, 38, UIPalette.GoldBright, TextAlignmentOptions.MidlineLeft);
        Le(coinText.gameObject, 60, 44, 1);
        var coinLabel = NewText("CoinLabel", coinPanel, "GROSCHEN", fontSemi, 20, UIPalette.Muted, TextAlignmentOptions.MidlineRight, FontStyles.Normal, 2f);
        Le(coinLabel.gameObject, 90, 44);

        var toast = NewHudPanel("Toast", hudRoot);
        Place(toast, TopLeft, TopLeft, new Vector2(40, -304), new Vector2(520, 58));
        var toastCg = toast.gameObject.AddComponent<CanvasGroup>();
        toastCg.alpha = 0f;
        var toastText = NewText("Text", toast, "", fontSemi, 28, UIPalette.GoldBright);
        Stretch(toastText.rectTransform, 12, 0, 12, 0);

        var obj = NewHudPanel("ObjectivePanel", hudRoot);
        Place(obj, TopRight, TopRight, new Vector2(-40, -40), new Vector2(560, 0));
        VLayout(obj.gameObject, 24, 10);
        obj.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var objHeader = NewText("Header", obj, "CURRENT OBJECTIVE", fontSemi, 20, UIPalette.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 3f);
        Le(objHeader.gameObject, -1, 24);
        var objTitle = NewText("Title", obj, "Reach Rathgard", fontBold, 38, UIPalette.GoldBright, TextAlignmentOptions.MidlineLeft);
        Le(objTitle.gameObject, -1, 46);
        var objDetail = NewText("Detail", obj, "", fontBody, 26, UIPalette.Cream, TextAlignmentOptions.TopLeft);
        Le(objDetail.gameObject, -1, 70);
        var objRow = NewRect("ProgressRow", obj);
        HLayout(objRow.gameObject, 14);
        Le(objRow.gameObject, -1, 30);
        NewBar(objRow, "ProgressBar", UIPalette.Gold, out var objFill, out _, false);
        Le(objFill.transform.parent.gameObject, -1, 26, 1);
        var objCount = NewText("Count", objRow, "0 / 20", fontSemi, 24, UIPalette.Cream, TextAlignmentOptions.MidlineRight);
        Le(objCount.gameObject, 90, 28);

        var timePanel = NewHudPanel("TimePanel", hudRoot);
        Place(timePanel, TopCenter, TopCenter, new Vector2(0, -40), new Vector2(340, 96));
        VLayout(timePanel.gameObject, 12, 0, TextAnchor.MiddleCenter);
        var loc = NewText("Location", timePanel, "Sasau Woods", fontBold, 30, UIPalette.GoldBright);
        Le(loc.gameObject, -1, 38);
        var clock = NewText("Clock", timePanel, "06:45  Day", fontSemi, 26, UIPalette.Cream);
        Le(clock.gameObject, -1, 32);

        var dlg = NewHudPanel("DialogueBox", hudRoot);
        Place(dlg, BottomCenter, BottomCenter, new Vector2(0, 84), new Vector2(1160, 170));
        var dlgCg = dlg.gameObject.AddComponent<CanvasGroup>();
        dlgCg.alpha = 0f;
        var speaker = NewText("Speaker", dlg, "Speaker", fontBold, 32, UIPalette.GoldBright, TextAlignmentOptions.TopLeft, FontStyles.Normal, 2f);
        Place(speaker.rectTransform, TopLeft, TopLeft, new Vector2(34, -22), new Vector2(700, 40));
        var line = NewText("Line", dlg, "", fontBody, 32, UIPalette.Cream, TextAlignmentOptions.TopLeft);
        Place(line.rectTransform, TopLeft, TopLeft, new Vector2(34, -66), new Vector2(1092, 90));

        var slot = NewHudPanel("QuickSlot", hudRoot);
        Place(slot, BottomLeft, BottomLeft, new Vector2(40, 40), new Vector2(112, 112));
        var breadIcon = NewImage("BreadIcon", slot, Spr("icon_bread"), Color.white);
        Place(breadIcon.rectTransform, Center, Center, new Vector2(0, 4), new Vector2(64, 64));
        var key = NewText("Key", slot, "Q", fontBold, 24, UIPalette.GoldBright, TextAlignmentOptions.TopLeft);
        Place(key.rectTransform, TopLeft, TopLeft, new Vector2(10, -6), new Vector2(30, 30));
        var breadCount = NewText("Count", slot, "3", fontBold, 28, UIPalette.Cream, TextAlignmentOptions.BottomRight);
        Place(breadCount.rectTransform, BottomRight, BottomRight, new Vector2(-10, 6), new Vector2(50, 34));

        var hint = NewText("ControlsHint", hudRoot,
            "<color=#EBCB78>SPACE</color> sprint     <color=#EBCB78>F</color> take a hit     <color=#EBCB78>E</color> interact     <color=#EBCB78>Q</color> eat bread     <color=#EBCB78>ESC</color> pause",
            fontBody, 24, new Color(UIPalette.Cream.r, UIPalette.Cream.g, UIPalette.Cream.b, 0.85f));
        Place(hint.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 28), new Vector2(1400, 36));

        var pauseBtn = NewButton("PauseButton", hudRoot, "Pause", 200, 62, 28);
        Place((RectTransform)pauseBtn.transform, BottomRight, BottomRight, new Vector2(-40, 40), new Vector2(200, 62));

        hud.healthFill = healthFill; hud.healthGhost = healthGhost; hud.healthValue = healthValue;
        hud.staminaFill = staminaFill; hud.staminaValue = staminaValue;
        hud.coinText = coinText; hud.coinIcon = coinIcon.rectTransform;
        hud.objectiveTitle = objTitle; hud.objectiveDetail = objDetail; hud.objectiveFill = objFill; hud.objectiveCount = objCount;
        hud.clockText = clock; hud.locationText = loc;
        hud.dialogueGroup = dlgCg; hud.dialogueSpeaker = speaker; hud.dialogueLine = line;
        hud.toast = (RectTransform)toast.transform; hud.toastGroup = toastCg; hud.toastText = toastText;
        hud.breadCountText = breadCount; hud.breadSlot = (RectTransform)slot.transform;
        hud.interactPrompt = promptCg; hud.interactText = promptText;

        m.pauseButton = pauseBtn;
        return panel;
    }

    static void BarRow(Transform parent, string name, string label, Color fillColor, bool ghost,
        out Image fill, out Image ghostImg, out TextMeshProUGUI value)
    {
        var row = NewRect(name, parent);
        HLayout(row.gameObject, 14);
        Le(row.gameObject, -1, 34);

        var lbl = NewText("Label", row, label, fontSemi, 22, UIPalette.Muted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 3f);
        Le(lbl.gameObject, 120, 34);

        NewBar(row, "Bar", fillColor, out fill, out ghostImg, ghost);
        Le(fill.transform.parent.gameObject, -1, 30, 1);

        value = NewText("Value", row, "100", fontBold, 28, UIPalette.Cream, TextAlignmentOptions.MidlineRight);
        Le(value.gameObject, 60, 34);
    }


    static ScreenPanel BuildPause(Transform parent, UIManager m)
    {
        var panel = NewScreen("PauseMenu", parent, ScreenPanel.Style.ScalePop, 0.62f);
        var card = NewCard(panel.transform, "Card", 640, 740);
        panel.content = card;
        VLayout(card.gameObject, 76, 16);

        var title = NewText("Title", card, "PAUSED", fontBold, 70, UIPalette.Ink, TextAlignmentOptions.Center, FontStyles.Normal, 8f);
        Le(title.gameObject, -1, 84);
        NewDivider(card, UIPalette.InkLight, 420);

        m.resumeButton = NewButton("ResumeButton", card, "Resume", 480, 74, 34, true);
        m.restartButton = NewButton("RestartButton", card, "Restart", 480, 74, 34, true);
        m.pauseHowToPlayButton = NewButton("HowToPlayButton", card, "How to Play", 480, 74, 34, true);
        m.pauseOptionsButton = NewButton("OptionsButton", card, "Options", 480, 74, 34, true);
        m.pauseMainMenuButton = NewButton("MainMenuButton", card, "Main Menu", 480, 74, 34, true);
        return panel;
    }


    static ScreenPanel BuildTutorial(Transform parent, out TutorialController tc)
    {
        var panel = NewScreen("Tutorial", parent, ScreenPanel.Style.SlideUp, 0.7f);
        var card = NewCard(panel.transform, "Card", 1380, 820);
        panel.content = card;
        tc = panel.gameObject.AddComponent<TutorialController>();

        var counter = NewText("StepCounter", card, "STEP 1 OF 5", fontSemi, 26, UIPalette.InkLight, TextAlignmentOptions.Center, FontStyles.Normal, 6f);
        Place(counter.rectTransform, TopCenter, TopCenter, new Vector2(0, -50), new Vector2(600, 34));

        var progBg = NewImage("ProgressBar", card, Spr("white"), new Color(UIPalette.Ink.r, UIPalette.Ink.g, UIPalette.Ink.b, 0.35f));
        Place(progBg.rectTransform, TopCenter, TopCenter, new Vector2(0, -96), new Vector2(760, 12));
        var progFill = NewImage("Fill", progBg.transform, Spr("white"), UIPalette.Oxblood);
        progFill.type = Image.Type.Filled;
        progFill.fillMethod = Image.FillMethod.Horizontal;
        Stretch(progFill.rectTransform);

        var dotsRow = NewRect("StepDots", card);
        Place(dotsRow, TopCenter, TopCenter, new Vector2(0, -126), new Vector2(240, 26));
        HLayout(dotsRow.gameObject, 22);
        var dots = new Image[5];
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = NewImage("Dot" + (i + 1), dotsRow, Spr("diamond"), UIPalette.Muted);
            Le(dots[i].gameObject, 18, 18);
        }

        var content = NewRect("StepContent", card);
        Place(content, TopCenter, TopCenter, new Vector2(0, -168), new Vector2(1180, 480));
        var contentCg = content.gameObject.AddComponent<CanvasGroup>();

        var title = NewText("TitleText", content, "TITLE", fontBold, 64, UIPalette.Ink, TextAlignmentOptions.Center, FontStyles.Normal, 6f);
        Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, 0), new Vector2(1180, 80));
        var body = NewText("BodyText", content, "", fontBody, 33, UIPalette.Ink, TextAlignmentOptions.TopLeft);
        Place(body.rectTransform, TopLeft, TopLeft, new Vector2(0, -96), new Vector2(660, 300));
        body.enableAutoSizing = true;
        body.fontSizeMin = 24;
        body.fontSizeMax = 33;

        var chip = NewHudPanel("ControlsChip", content);
        Place(chip, BottomCenter, BottomCenter, new Vector2(0, 0), new Vector2(1180, 66));
        var controls = NewText("ControlsText", chip, "", fontBold, 30, UIPalette.GoldBright, TextAlignmentOptions.Center, FontStyles.Normal, 2f);
        Stretch(controls.rectTransform, 10, 0, 10, 0);

        var demo = NewHudPanel("DemoPanel", content);
        Place(demo, TopRight, TopRight, new Vector2(0, -96), new Vector2(460, 300));
        var demoLabel = NewText("DemoLabel", demo, "STAMINA", fontSemi, 24, UIPalette.Muted, TextAlignmentOptions.Center, FontStyles.Normal, 4f);
        Place(demoLabel.rectTransform, TopCenter, TopCenter, new Vector2(0, -22), new Vector2(400, 30));

        var barTrack = NewImage("DemoBar", demo, Spr("white"), new Color(0.05f, 0.035f, 0.02f, 0.95f));
        Place(barTrack.rectTransform, TopCenter, TopCenter, new Vector2(-30, -70), new Vector2(310, 34));
        var barFrame = NewImage("Frame", barTrack.transform, Spr("frame_slice"), new Color(0.62f, 0.55f, 0.4f, 1f), Image.Type.Sliced);
        Stretch(barFrame.rectTransform);
        var demoFill = NewImage("Fill", barTrack.transform, Spr("white"), UIPalette.Moss);
        demoFill.type = Image.Type.Filled;
        demoFill.fillMethod = Image.FillMethod.Horizontal;
        Stretch(demoFill.rectTransform, 4, 4, 4, 4);
        barFrame.transform.SetAsLastSibling();

        var demoValue = NewText("DemoValue", demo, "100%", fontBold, 28, UIPalette.Cream, TextAlignmentOptions.MidlineRight);
        Place(demoValue.rectTransform, TopCenter, TopCenter, new Vector2(170, -70), new Vector2(100, 34));

        var tryBtn = NewButton("TryButton", demo, "Try it", 300, 60, 28);
        Place((RectTransform)tryBtn.transform, TopCenter, TopCenter, new Vector2(0, -130), new Vector2(300, 60));
        var tryLabel = tryBtn.GetComponentInChildren<TMP_Text>();

        var done = NewText("DemoDone", demo, "Well done!", fontBold, 40, UIPalette.GoldBright);
        Place(done.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 26), new Vector2(400, 56));
        done.alpha = 0f;

        var footer = NewRect("Footer", card);
        Place(footer, BottomCenter, BottomCenter, new Vector2(0, 54), new Vector2(1180, 70));
        HLayout(footer.gameObject, 20);

        var skip = NewButton("SkipButton", footer, "Skip", 190, 62, 28);
        var spacer = NewRect("Spacer", footer);
        Le(spacer.gameObject, 0, 62, 1);
        var back = NewButton("BackButton", footer, "Back", 220, 62, 30);
        var next = NewButton("NextButton", footer, "Next", 320, 62, 30);

        tc.stepCounter = counter;
        tc.titleText = title;
        tc.bodyText = body;
        tc.controlsText = controls;
        tc.stepContent = content;
        tc.stepContentGroup = contentCg;
        tc.progressFill = progFill;
        tc.dots = dots;
        tc.demoPanel = demo.gameObject;
        tc.demoLabel = demoLabel;
        tc.demoFill = demoFill;
        tc.demoValue = demoValue;
        tc.demoDone = done;
        tc.demoTryButton = tryBtn;
        tc.demoTryLabel = tryLabel;
        tc.nextButton = next;
        tc.nextLabel = next.GetComponentInChildren<TMP_Text>();
        tc.backButton = back;
        tc.skipButton = skip;
        return panel;
    }


    static ScreenPanel BuildOptions(Transform parent, UIManager m)
    {
        var panel = NewScreen("Options", parent, ScreenPanel.Style.ScalePop, 0.7f);
        var card = NewCard(panel.transform, "Card", 940, 600);
        panel.content = card;
        VLayout(card.gameObject, 80, 22);

        var title = NewText("Title", card, "OPTIONS", fontBold, 70, UIPalette.Ink, TextAlignmentOptions.Center, FontStyles.Normal, 8f);
        Le(title.gameObject, -1, 84);
        NewDivider(card, UIPalette.InkLight, 520);

        var vRow = NewRect("VolumeRow", card);
        HLayout(vRow.gameObject, 24);
        Le(vRow.gameObject, -1, 64);
        var vLabel = NewText("Label", vRow, "Master Volume", fontSemi, 36, UIPalette.Ink, TextAlignmentOptions.MidlineLeft);
        Le(vLabel.gameObject, 300, 64);
        var slider = NewSlider(vRow);
        Le(slider.gameObject, -1, 40, 1);
        var vValue = NewText("Value", vRow, "80%", fontBold, 36, UIPalette.Oxblood, TextAlignmentOptions.MidlineRight);
        Le(vValue.gameObject, 110, 64);

        var fRow = NewRect("FullscreenRow", card);
        HLayout(fRow.gameObject, 24);
        Le(fRow.gameObject, -1, 64);
        var fLabel = NewText("Label", fRow, "Fullscreen", fontSemi, 36, UIPalette.Ink, TextAlignmentOptions.MidlineLeft);
        Le(fLabel.gameObject, 300, 64);
        var fSpacer = NewRect("Spacer", fRow);
        Le(fSpacer.gameObject, 0, 40, 1);
        var toggle = NewToggle(fRow);
        Le(toggle.gameObject, 56, 56);

        var back = NewButton("BackButton", card, "Back", 480, 74, 34, true);

        var oc = panel.gameObject.AddComponent<OptionsController>();
        oc.volumeSlider = slider;
        oc.volumeValue = vValue;
        oc.fullscreenToggle = toggle;
        m.optionsBackButton = back;
        return panel;
    }

    static Slider NewSlider(Transform parent)
    {
        var rt = NewRect("VolumeSlider", parent);
        var slider = rt.gameObject.AddComponent<Slider>();

        var bg = NewImage("Background", rt, Spr("white"), new Color(UIPalette.Ink.r, UIPalette.Ink.g, UIPalette.Ink.b, 0.35f), Image.Type.Simple, true);
        bg.rectTransform.anchorMin = new Vector2(0, 0.5f);
        bg.rectTransform.anchorMax = new Vector2(1, 0.5f);
        bg.rectTransform.sizeDelta = new Vector2(0, 12);

        var fillArea = NewRect("FillArea", rt);
        fillArea.anchorMin = new Vector2(0, 0.5f);
        fillArea.anchorMax = new Vector2(1, 0.5f);
        fillArea.sizeDelta = new Vector2(-24, 12);
        var fill = NewImage("Fill", fillArea, Spr("white"), UIPalette.InkLight);
        fill.rectTransform.anchorMin = new Vector2(0, 0);
        fill.rectTransform.anchorMax = new Vector2(0, 1);
        fill.rectTransform.sizeDelta = new Vector2(10, 0);

        var handleArea = NewRect("HandleSlideArea", rt);
        Stretch(handleArea, 12, 0, 12, 0);
        var handle = NewImage("Handle", handleArea, Spr("diamond"), UIPalette.Oxblood, Image.Type.Simple, true);
        handle.rectTransform.sizeDelta = new Vector2(38, 38);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;
        return slider;
    }

    static Toggle NewToggle(Transform parent)
    {
        var rt = NewRect("FullscreenToggle", parent);
        var toggle = rt.gameObject.AddComponent<Toggle>();
        var bg = NewImage("Background", rt, Spr("white"), new Color(UIPalette.Ink.r, UIPalette.Ink.g, UIPalette.Ink.b, 0.15f), Image.Type.Simple, true);
        Stretch(bg.rectTransform);
        var frame = NewImage("Frame", bg.transform, Spr("frame_slice"), UIPalette.Ink, Image.Type.Sliced);
        Stretch(frame.rectTransform);
        var check = NewImage("Checkmark", bg.transform, Spr("diamond"), UIPalette.Oxblood);
        Place(check.rectTransform, Center, Center, Vector2.zero, new Vector2(30, 30));
        toggle.targetGraphic = bg;
        toggle.graphic = check;
        toggle.isOn = true;
        return toggle;
    }


    static ScreenPanel BuildCredits(Transform parent, UIManager m)
    {
        var panel = NewScreen("Credits", parent, ScreenPanel.Style.SlideUp, 0.7f);
        var card = NewCard(panel.transform, "Card", 1100, 960);
        panel.content = card;
        VLayout(card.gameObject, 80, 18);

        var title = NewText("Title", card, "CREDITS", fontBold, 70, UIPalette.Ink, TextAlignmentOptions.Center, FontStyles.Normal, 8f);
        Le(title.gameObject, -1, 84);
        NewDivider(card, UIPalette.InkLight, 520);

        string red = "#" + ColorUtility.ToHtmlStringRGB(UIPalette.Oxblood);
        string text =
            $"<size=125%><b><color={red}>{GameInfo.Title}</color></b></size>\n" +
            $"<i>{GameInfo.Subtitle}</i>\n\n" +
            $"<b><color={red}>GENRE</color></b>\n{GameInfo.Genre}\n\n" +
            $"<b><color={red}>TARGET AUDIENCE</color></b>\n{GameInfo.Audience}\n\n" +
            $"<b><color={red}>ABOUT</color></b>\n{GameInfo.Description}\n\n" +
            $"<b><color={red}>UI DESIGN AND CODE</color></b>\nYour Name Here\n\n" +
            $"<b><color={red}>BUILT WITH</color></b>\nUnity 6000.5.4f1, DOTween by Demigiant, TextMesh Pro\nTypeface: Crimson Text (SIL Open Font License)\n\n" +
            "<i>Visual mood inspired by Kingdom Come: Deliverance. This is an unaffiliated student prototype that uses no original game assets.</i>";

        var body = NewText("Body", card, text, fontBody, 30, UIPalette.Ink, TextAlignmentOptions.Top);
        body.enableAutoSizing = true;
        body.fontSizeMin = 18;
        body.fontSizeMax = 30;
        Le(body.gameObject, -1, -1, 1, 1);

        m.creditsBackButton = NewButton("BackButton", card, "Back", 480, 74, 34, true);
        return panel;
    }


    static MaskedTransition BuildTransition(Transform parent)
    {
        var layer = NewRect("TransitionLayer", parent);
        Stretch(layer);
        var cg = layer.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        var iris = NewImage("IrisMask", layer, Spr("circle"), Color.white, Image.Type.Simple, false);
        iris.rectTransform.anchorMin = iris.rectTransform.anchorMax = Center;
        iris.rectTransform.pivot = Center;
        iris.rectTransform.sizeDelta = Vector2.zero;
        var mask = iris.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var cover = NewImage("Cover", iris.transform, Spr("white"), UIPalette.Ink);
        cover.rectTransform.anchorMin = cover.rectTransform.anchorMax = Center;
        cover.rectTransform.pivot = Center;
        cover.rectTransform.sizeDelta = new Vector2(4600, 4600);
        cover.rectTransform.anchoredPosition = Vector2.zero;

        var emblem = NewRect("Emblem", cover.transform);
        Place(emblem, Center, Center, Vector2.zero, new Vector2(900, 300));
        var emblemCg = emblem.gameObject.AddComponent<CanvasGroup>();
        var crest = NewImage("Crest", emblem, Spr("crest"), Color.white);
        Place(crest.rectTransform, TopCenter, TopCenter, new Vector2(0, 0), new Vector2(92, 109));
        var t = NewText("Title", emblem, GameInfo.Title, fontBold, 80, UIPalette.Cream, TextAlignmentOptions.Center, FontStyles.Normal, 12f);
        Place(t.rectTransform, TopCenter, TopCenter, new Vector2(0, -130), new Vector2(900, 110));
        t.textWrappingMode = TextWrappingModes.NoWrap;

        var mt = layer.gameObject.AddComponent<MaskedTransition>();
        mt.irisMask = iris.rectTransform;
        mt.blocker = cg;
        mt.emblem = emblemCg;
        mt.fullSize = 3600f;
        return mt;
    }
}

[InitializeOnLoad]
static class ThornEmberAutoBuild
{
    static ThornEmberAutoBuild()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ThornEmberSceneBuilder.ScenePath)) return;
            if (!Directory.Exists(ThornEmberSceneBuilder.GenDir)) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            {
                Debug.Log("[Thorn & Ember] Save your open scene, then run Thorn & Ember > Build UI Scene.");
                return;
            }
            ThornEmberSceneBuilder.Build(false);
        };
    }
}
