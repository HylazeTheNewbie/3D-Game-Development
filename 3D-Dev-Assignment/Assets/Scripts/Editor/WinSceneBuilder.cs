using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds Assets/Scenes/WinScene.unity in the same style as the main menu / game over screens.
// Menu: Tools > Win Scene > Build Win Scene   (safe to run again: it rebuilds the scene)
public static class WinSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/WinScene.unity";
    private const string FontPath = "Assets/Fonts/AgravePro-Bold SDF.asset";
    private const string BackgroundPath = "Assets/Picture/bloodcell.jpg";
    private const string ButtonPrefabPath = "Assets/Prefab/MainMenuPrefab/MainMenuButton.prefab";

    private static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
    private static readonly Color DarkRed = new Color(0.4f, 0f, 0f, 0.9f);

    [MenuItem("Tools/Win Scene/Build Win Scene")]
    public static void Build()
    {
        Scene active = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Sprite background = AssetDatabase.LoadAllAssetsAtPath(BackgroundPath).OfType<Sprite>().FirstOrDefault();
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // Camera
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var camera = cam.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;

        // Canvas
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform root = canvasGo.GetComponent<RectTransform>();

        // Background: blood cells, darkened, with a lighter band behind the text
        Image bg = Stretch(NewImage("Background", root, background, Color.white));
        bg.preserveAspect = false;
        Stretch(NewImage("DarkOverlay", root, null, new Color(0.05f, 0f, 0f, 0.72f)));

        // Floating cells (soft circles drifting up)
        RectTransform cellLayer = Stretch(NewRect("FloatingCells", root));
        var cells = new List<RectTransform>();
        var rng = new System.Random(7);
        for (int i = 0; i < 18; i++)
        {
            float size = 30 + (float)rng.NextDouble() * 120;
            bool white = i % 3 == 0;
            Color c = white ? new Color(1f, 1f, 1f, 0.10f + (float)rng.NextDouble() * 0.12f)
                            : new Color(0.9f, 0.1f, 0.1f, 0.18f + (float)rng.NextDouble() * 0.2f);
            Image cell = NewImage("Cell" + i, cellLayer, knob, c);
            cell.raycastTarget = false;
            RectTransform rt = cell.rectTransform;
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(-900 + (float)rng.NextDouble() * 1800, -650 + (float)rng.NextDouble() * 1300);
            cells.Add(rt);
        }

        RectTransform band = NewImage("CenterBand", root, null, new Color(0f, 0f, 0f, 0.55f)).rectTransform;
        band.anchorMin = new Vector2(0, 0.5f);
        band.anchorMax = new Vector2(1, 0.5f);
        band.sizeDelta = new Vector2(0, 560);
        band.anchoredPosition = new Vector2(0, 40);
        AddEdge(band, "TopEdge", 1f);
        AddEdge(band, "BottomEdge", 0f);

        // "BOSS DEFEATED"
        CanvasGroup topGroup = NewGroup("TopLabelGroup", root, new Vector2(0, 260), new Vector2(1200, 80));
        TextMeshProUGUI top = NewText("TopLabel", topGroup.transform, font, "BOSS DEFEATED", 46, new Color(1f, 0.85f, 0.85f));
        top.characterSpacing = 25;

        // "VICTORY" with a dark red shadow behind it
        CanvasGroup titleGroup = NewGroup("TitleGroup", root, new Vector2(0, 110), new Vector2(1600, 260));
        TextMeshProUGUI shadow = NewText("TitleShadow", titleGroup.transform, font, "VICTORY", 210, DarkRed);
        shadow.rectTransform.anchoredPosition = new Vector2(8, -8);
        NewText("Title", titleGroup.transform, font, "VICTORY", 210, Gold);

        // Divider + message
        CanvasGroup messageGroup = NewGroup("MessageGroup", root, new Vector2(0, -70), new Vector2(1400, 120));
        RectTransform divider = NewImage("Divider", messageGroup.transform, null, new Color(Gold.r, Gold.g, Gold.b, 0.8f)).rectTransform;
        divider.sizeDelta = new Vector2(700, 4);
        divider.anchoredPosition = new Vector2(0, 50);
        TextMeshProUGUI msg = NewText("Message", messageGroup.transform, font, "The infection has been wiped out.", 52, Color.white);
        msg.rectTransform.anchoredPosition = new Vector2(0, -15);

        CanvasGroup subGroup = NewGroup("SubMessageGroup", root, new Vector2(0, -150), new Vector2(1400, 70));
        NewText("SubMessage", subGroup.transform, font, "Thanks to you, the body is safe... for now.", 36, new Color(0.85f, 0.85f, 0.85f));

        // Back to main menu button (same prefab as the game over screen)
        CanvasGroup buttonGroup = NewGroup("ButtonGroup", root, new Vector2(0, -320), new Vector2(606.9f, 87.1f));
        var buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ButtonPrefabPath);
        if (buttonPrefab)
        {
            var button = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, scene);
            button.name = "BacktoMainMenuButton";
            var brt = button.GetComponent<RectTransform>();
            brt.SetParent(buttonGroup.transform, false);
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = Vector2.zero;
            brt.sizeDelta = new Vector2(606.9f, 87.1f);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label) label.text = "Back To Main Menu";

            var fade = button.AddComponent<FadeSceneButton>();
            fade.sceneName = "MainMenu";
            // No slide-in Animator here: WinScreen fades the button in instead
        }
        else Debug.LogError("[WinSceneBuilder] Missing button prefab: " + ButtonPrefabPath);

        // Screen logic
        var screen = canvasGo.AddComponent<WinScreen>();
        screen.title = titleGroup.GetComponent<RectTransform>();
        screen.titleGroup = titleGroup;
        screen.revealInOrder = new[] { topGroup, messageGroup, subGroup, buttonGroup };
        screen.floatingCells = cells.ToArray();

        // Event system (Input System version, like the other scenes)
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();

        if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        EditorSceneManager.CloseScene(scene, true);

        // If BossScene is open, also put the victory trigger on the boss
        if (active.IsValid() && active.path == "Assets/Scenes/BossScene.unity")
        {
            GameObject boss = GameObject.Find("BossMutant");
            if (boss && !boss.GetComponent<BossVictoryTrigger>())
            {
                Undo.AddComponent<BossVictoryTrigger>(boss);
                EditorSceneManager.MarkSceneDirty(active);
                EditorSceneManager.SaveScene(active);
                Debug.Log("[WinSceneBuilder] Added BossVictoryTrigger to BossMutant and saved BossScene.");
            }
        }
        else Debug.LogWarning("[WinSceneBuilder] Open BossScene and run this again to add BossVictoryTrigger to the boss.");

        Debug.Log("[WinSceneBuilder] Built " + ScenePath + " and added it to the build scene list.");
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
    }

    private static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == ScenePath)) return;
        list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static T Stretch<T>(T graphic) where T : Graphic
    {
        Stretch(graphic.rectTransform);
        return graphic;
    }

    private static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static void AddEdge(RectTransform band, string name, float y)
    {
        RectTransform edge = NewImage(name, band, null, new Color(0.75f, 0.05f, 0.05f, 0.9f)).rectTransform;
        edge.anchorMin = new Vector2(0, y);
        edge.anchorMax = new Vector2(1, y);
        edge.sizeDelta = new Vector2(0, 6);
        edge.anchoredPosition = Vector2.zero;
    }

    private static CanvasGroup NewGroup(string name, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return rt.gameObject.AddComponent<CanvasGroup>();
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Stretch(rt);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }
}
