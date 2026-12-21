using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class DungeonMainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "SampleScene";
    [SerializeField] string gameTitle = "ПЕЧАТЬ БЕЗДНЫ";
    [SerializeField] AudioClip menuMusic;
    [SerializeField] AudioClip clickSound;
    [SerializeField] Font menuFont;

    const string VolumeKey = "Dungeon.Volume";
    const string DisplayKey = "Dungeon.Fullscreen";
    readonly Color ice = new Color32(117, 244, 227, 255);
    readonly Color muted = new Color32(161, 191, 201, 255);
    RectTransform root, home, settings, crystal;
    Text status, volumeLabel, screenLabel, sensitivityLabel, fovLabel;
    AudioSource sound;
    Button play, minus;
    bool loading;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        if (!Application.isEditor && PlayerPrefs.HasKey(DisplayKey))
            Screen.fullScreen = PlayerPrefs.GetInt(DisplayKey) == 1;

        if (!menuFont) menuFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sound = gameObject.AddComponent<AudioSource>();
        sound.spatialBlend = 0;
        sound.loop = true;
        sound.clip = menuMusic;
        sound.volume = 0.55f;
        if (menuMusic) sound.Play();

        if (!FindFirstObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var canvas = new GameObject("Menu UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root = (RectTransform)canvas.transform;

        var bg = Box(root, "Night", 0, 0, 0, 0, new Color32(7, 14, 24, 255));
        bg.rectTransform.anchorMin = Vector2.zero;
        bg.rectTransform.anchorMax = Vector2.one;
        Ornament();
        Label(root, "Title", gameTitle, -350, 270, 780, 105, 68, Color.white);
        Box(root, "Line", -350, 190, 560, 2, new Color32(48, 85, 95, 255));

        home = Area(root, "Home", 0, 60, 1600, 900);
        play = ActionButton(home, "Играть", -350, 25, 460, PlayGame, true);
        ActionButton(home, "Настройки", -350, -75, 460, () => Switch(true));
        ActionButton(home, "Выход", -350, -175, 460, Quit);

        settings = Area(root, "Settings", 0, 0, 1600, 900);
        minus = ActionButton(settings, "−", -595, 120, 70, () => Volume(-1));
        ActionButton(settings, "+", -105, 120, 70, () => Volume(1));
        volumeLabel = Label(settings, "Volume", "", -350, 120, 410, 70, 26, Color.white);
        ActionButton(settings, "−", -595, 25, 70, () => ChangeSensitivity(-1));
        ActionButton(settings, "+", -105, 25, 70, () => ChangeSensitivity(1));
        sensitivityLabel = Label(settings, "Sensitivity", "", -350, 25, 410, 70, 25, Color.white);
        ActionButton(settings, "−", -595, -70, 70, () => ChangeFov(-1));
        ActionButton(settings, "+", -105, -70, 70, () => ChangeFov(1));
        fovLabel = Label(settings, "FOV", "", -350, -70, 410, 70, 26, Color.white);
        Button display = ActionButton(settings, "", -350, -165, 560, ToggleScreen);
        screenLabel = display.GetComponentInChildren<Text>();
        screenLabel.fontSize = 25;
        ActionButton(settings, "Назад", -350, -260, 560, () => Switch(false), true);
        status = Label(root, "Status", "", -350, -365, 840, 100, 22, muted);
        Switch(false);
    }

    void Update()
    {
        if (crystal)
            crystal.anchoredPosition = new Vector2(365, 25 + 12 * Mathf.Sin(Time.unscaledTime * 1.4f));
        if (!loading && settings && settings.gameObject.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Switch(false);
    }

    void Switch(bool show)
    {
        settings.gameObject.SetActive(show);
        home.gameObject.SetActive(!show);
        status.text = "";
        RefreshLabels();
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject((show ? minus : play).gameObject);
    }

    void ChangeSensitivity(int delta)
    {
        int ticks = Mathf.RoundToInt(Sensitivity * 200f);
        PlayerPrefs.SetInt("Dungeon.MouseTicks", Mathf.Clamp(ticks + delta, 1, 60));
        PlayerPrefs.Save();
        RefreshLabels();
    }

    void ChangeFov(int delta)
    {
        PlayerPrefs.SetInt("Dungeon.Fov", Mathf.Clamp(FieldOfView + delta, 50, 110));
        PlayerPrefs.Save();
        RefreshLabels();
    }

    public static float Sensitivity =>
        Mathf.Clamp(PlayerPrefs.GetInt("Dungeon.MouseTicks", 8), 1, 60) / 200f;
    public static int FieldOfView =>
        Mathf.Clamp(PlayerPrefs.GetInt("Dungeon.Fov", 75), 50, 110);

    void Volume(int delta)
    {
        int value = Mathf.Clamp(Mathf.RoundToInt(AudioListener.volume * 10) + delta, 0, 10);
        AudioListener.volume = value / 10f;
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        PlayerPrefs.Save();
        RefreshLabels();
    }

    bool Fullscreen => PlayerPrefs.GetInt(DisplayKey, Screen.fullScreen ? 1 : 0) == 1;

    void ToggleScreen()
    {
        bool on = !Fullscreen;
        PlayerPrefs.SetInt(DisplayKey, on ? 1 : 0);
        PlayerPrefs.Save();
        if (Application.isEditor) status.text = "Режим экрана применяется в сборке игры.";
        else Screen.fullScreen = on;
        RefreshLabels();
    }

    void RefreshLabels()
    {
        sensitivityLabel.text = "Чувствительность  " + Sensitivity.ToString("0.000");
        fovLabel.text = "Угол обзора (FOV)  " + FieldOfView + "°";
        volumeLabel.text = "Громкость  " + Mathf.RoundToInt(AudioListener.volume * 100) + "%";
        screenLabel.text = "Полный экран    " + (Fullscreen ? "Вкл" : "Выкл");
    }

    void PlayGame()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(gameScene) ||
            gameScene == SceneManager.GetActiveScene().name)
        {
            status.text = "Проверь Game Scene и список сцен в Build Profiles.\nНужная сцена: " + gameScene;
            return;
        }
        // Сохраняем также показанные в меню начальные значения.
        PlayerPrefs.SetInt("Dungeon.MouseTicks", Mathf.RoundToInt(Sensitivity * 200f));
        PlayerPrefs.SetInt("Dungeon.Fov", FieldOfView);
        PlayerPrefs.Save();
        loading = true;
        play.interactable = false;
        status.text = "Загрузка…";
        SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Single);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    RectTransform Area(Transform parent, string id, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    Image Box(Transform parent, string id, float x, float y, float w, float h, Color color)
    {
        Image im = Area(parent, id, x, y, w, h).gameObject.AddComponent<Image>();
        im.color = color;
        im.raycastTarget = false;
        return im;
    }

    Text Label(Transform parent, string id, string value, float x, float y, float w, float h, int size, Color color)
    {
        Text t = Area(parent, id, x, y, w, h).gameObject.AddComponent<Text>();
        t.font = menuFont;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.text = value;
        return t;
    }

    Button ActionButton(Transform parent, string caption, float x, float y, float width,
        UnityAction action, bool primary = false)
    {
        Image im = Box(parent, "Button " + caption, x, y, width, 78, Color.white);
        im.raycastTarget = true;
        Button b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        ColorBlock colors = b.colors;
        colors.normalColor = primary ? ice : new Color32(24, 45, 59, 255);
        colors.highlightedColor = primary ? Color.white : new Color32(44, 90, 103, 255);
        colors.selectedColor = primary ? new Color32(153, 255, 242, 255) : new Color32(35, 75, 88, 255);
        colors.pressedColor = new Color32(73, 156, 157, 255);
        b.colors = colors;
        Label(im.transform, "Caption", caption, 0, 0, width, 78, 31,
            primary ? new Color32(7, 24, 31, 255) : Color.white);
        b.onClick.AddListener(() => {
            if (loading) return;
            if (clickSound) sound.PlayOneShot(clickSound, 0.5f);
            action();
        });
        return b;
    }

    void Ornament()
    {
        var rng = new System.Random(87);
        for (int i = 0; i < 80; i++)
        {
            int size = rng.Next(2, 6);
            Box(root, "Spark", rng.Next(30, 800), rng.Next(-445, 445), size, size,
                new Color(0.44f, 0.92f, 0.9f, (float)rng.NextDouble() * 0.58f))
                .rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        for (int i = 0; i < 3; i++)
        {
            int side = 430 - 28 * i;
            Box(root, "Frame", 365, 25, side, side, new Color32(32, 97, 111, 255))
                .rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Box(root, "Inset", 365, 25, side - 3, side - 3, new Color32(9, 26, 38, 255))
                .rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        crystal = Area(root, "Crystal", 365, 25, 200, 400);
        var gem = crystal.gameObject.AddComponent<RawImage>();
        gem.raycastTarget = false;
        surface = new Texture2D(256, 400, TextureFormat.RGBA32, false);
        var pixels = new Color32[256 * 400];
        for (int y = 0; y < 400; y++)
            for (int x = 0; x < 256; x++)
            {
                float t = y / 399f;
                float u = (x - 127.5f) / 128f;
                float edge = 1 - Mathf.Abs(2 * t - 1);
                if (Mathf.Abs(u) > edge) continue;
                bool upper = t > 0.41f + 0.09f * Mathf.Abs(u);
                Color tint = upper
                    ? Color.Lerp(ice, Color.white, 0.7f * t)
                    : Color.Lerp(new Color32(9, 64, 124, 255), ice, 1.65f * t);
                if (u > 0) tint = Color.Lerp(tint, new Color32(7, 86, 116, 255), upper ? .54f : .76f);
                if (edge - Mathf.Abs(u) < .014f) tint = ice;
                pixels[y * 256 + x] = tint;
            }
        surface.SetPixels32(pixels);
        surface.Apply(false, true);
        gem.texture = surface;
    }

    Texture2D surface;
    void OnDestroy()
    {
        if (surface) Destroy(surface);
        if (root) Destroy(root.gameObject);
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Dungeon/Create Main Menu")]
    static void CreateScene()
    {
        const string path = "Assets/MainMenu.unity";
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (System.IO.File.Exists(path))
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
            Debug.Log("Открыта существующая сцена MainMenu. Её содержимое не изменено.");
            return;
        }
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
            UnityEditor.SceneManagement.NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(7, 14, 24, 255);
        var menu = new GameObject("MainMenu").AddComponent<DungeonMainMenu>();
        menu.menuMusic = FindAudio("Dungeon");
        menu.clickSound = FindAudio("CrystalPickup");
        UnityEditor.Selection.activeGameObject = menu.gameObject;
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, path);
    }

    static AudioClip FindAudio(string clipName)
    {
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets(clipName + " t:AudioClip", new[] { "Assets" }))
        {
            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip && clip.name == clipName) return clip;
        }
        return null;
    }
#endif
}