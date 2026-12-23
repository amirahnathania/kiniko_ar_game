using System.Collections.Generic;
using System.IO;
using Kiniko.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MainMenuBuilder
{
    const string SpriteDir = "Assets/KINIKO/Sprites/";
    const string SceneDir = "Assets/ScenesKiniko/";

    [MenuItem("KINIKO/Buat Scene Main Menu")]
    public static void Build()
    {
        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("KINIKO",
                "Import dulu: Window > TextMeshPro > Import TMP Essential Resources.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string menuPath = SceneDir + "MainMenu.unity";
        if (File.Exists(menuPath) && !EditorUtility.DisplayDialog("KINIKO",
                "MainMenu.unity sudah ada. Timpa isinya?", "Timpa", "Batal")) return;
        Directory.CreateDirectory(SceneDir);

        foreach (var name in new[] { "BubbleGrab", "MoveAndJump" })
        {
            string path = SceneDir + name + ".unity";
            if (!File.Exists(path))
                EditorSceneManager.SaveScene(
                    EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects), path);
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cam.GetComponent<Camera>().orthographic = true;

        CreateEventSystem();

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;

        Stretch(Img("Background", root, "bg_menu").rectTransform);
        var controller = canvasGo.AddComponent<MainMenuController>();

        // Layar Start
        var start = Panel("StartPanel", root);
        Logo(start, 170, new Vector2(1000, 520));
        ImageButton("PlayButton", start, "play_button",
            new Vector2(0, -238), new Vector2(240, 254), controller.ShowModeSelect);

        // Layar Pilih Mode
        var mode = Panel("ModePanel", root);
        Text("Subtitle", mode, "Pilih Mode Permainan", 64, Hex("#3B2A78"), new Vector2(0, 130));
        ImageButton("BubbleGrabCard", mode, "card_bubble_grab",
            new Vector2(-390, -197), new Vector2(720, 414), controller.PlayBubbleGrab);
        ImageButton("MoveJumpCard", mode, "card_move_jump",
            new Vector2(390, -197), new Vector2(720, 414), controller.PlayMoveAndJump);

        controller.Setup(start.gameObject, mode.gameObject);
        mode.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, menuPath);
        AddToBuildSettings("MainMenu", "BubbleGrab", "MoveAndJump");
        Debug.Log("KINIKO: MainMenu berhasil dibuat.");
    }

    static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem", typeof(EventSystem));
        var newInput = System.Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        go.AddComponent(newInput ?? typeof(StandaloneInputModule));
    }

    static void ImageButton(string name, Transform parent, string sprite,
        Vector2 pos, Vector2 size, UnityAction action)
    {
        var img = Img(name, parent, sprite);
        img.raycastTarget = true;
        Place(img, pos, size);
        var button = img.gameObject.AddComponent<Button>();
        img.gameObject.AddComponent<ButtonPop>();
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static Image Img(string name, Transform parent, string spriteName)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = LoadSprite(spriteName);
        img.raycastTarget = false;
        return img;
    }

    static Sprite LoadSprite(string name)
    {
        string path = SpriteDir + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new FileNotFoundException("Sprite tidak ditemukan: " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Logo(Transform parent, float y, Vector2 size)
    {
        var logo = Img("Logo", parent, "kiniko_logo");
        logo.preserveAspect = true;
        Place(logo, new Vector2(0, y), size);
    }

    static void Text(string name, Transform parent, string value, float size, Color color, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = value;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = new Vector2(700, 100);
    }

    static Transform Panel(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        return go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Place(Image img, Vector2 pos, Vector2 size)
    {
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    static void AddToBuildSettings(params string[] names)
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var n in names)
            list.Add(new EditorBuildSettingsScene(SceneDir + n + ".unity", true));
        foreach (var s in EditorBuildSettings.scenes)
            if (!list.Exists(x => x.path == s.path)) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
    }
}