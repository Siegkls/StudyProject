using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

// Добавить на активный Canvas игровой сцены. Старый PauseMenu отключить.
[DisallowMultipleComponent]
public class DungeonPauseMenu : MonoBehaviour
{
    [SerializeField] string menuScene = "MainMenu";
    [SerializeField] AudioClip clickSound;
    [SerializeField] Font menuFont;

    readonly Color ice = new Color32(117, 244, 227, 255);
    RectTransform root, crystal;
    Texture2D surface;
    AudioSource sound;
    Button resumeButton;
    Text status;
    bool paused, loading, previousAudioPause;
    float previousScale;
    int cursorChecks;
    GameObject previousSelection;

    void Start()
    {
        if (!menuFont) menuFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!FindFirstObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var overlay = new GameObject("Dungeon Pause UI", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root = (RectTransform)overlay.transform;
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0;
        sound.ignoreListenerPause = true;

        var shade = Box(root, "Darken", 0, 0, 0, 0, new Color32(3, 10, 19, 185));
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        Box(root, "Border", 0, 0, 626, 682, new Color32(45, 99, 111, 255));
        Box(root, "Panel", 0, 0, 622, 678, new Color32(7, 14, 24, 250));
        Box(root, "Left line", -142, 240, 176, 2, new Color32(48, 85, 95, 255));
        Box(root, "Right line", 142, 240, 176, 2, new Color32(48, 85, 95, 255));
        MakeGem();
        Label(root, "Title", "ПАУЗА", 0, 143, 570, 92, 63, Color.white);
        resumeButton = ActionButton(root, "Продолжить", 0, 34, 460, Resume, true);
        ActionButton(root, "Начать заново", 0, -64, 460, Restart);
        ActionButton(root, "В главное меню", 0, -162, 460, ReturnToMenu);
        status = Label(root, "Hint", "", 0, -265, 580, 94, 22, new Color32(161, 191, 201, 255));
        overlay.SetActive(false);
        RequestCursor();
    }

    // Не полагаемся на состояние курсора, оставшееся после Escape в редакторе.
    void RequestCursor()
    {
        cursorChecks = 3;
        ApplyCursor();
    }

    void ApplyCursor()
    {
        if (!Application.isFocused || loading || !root) return;
        bool free = paused || Time.timeScale <= 0f;
        CursorLockMode target = free ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != target) Cursor.lockState = target;
        Cursor.visible = free;
    }

    void OnApplicationFocus(bool focused)
    {
        if (focused && root && !loading) RequestCursor();
    }

    void LateUpdate()
    {
        if (loading || !root || !Application.isFocused) return;
        // Повторяем захват после отпускания Esc, когда редактор обработал клавишу.
        if (cursorChecks > 0)
        {
            if (!paused && Keyboard.current != null && Keyboard.current.escapeKey.isPressed)
                return;
            ApplyCursor();
            cursorChecks--;
        }
    }

    void Update()
    {
        if (loading || !root) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (paused) Resume();
            else Pause();
        }
        if (paused) crystal.anchoredPosition = new Vector2(0, 240 + 4 * Mathf.Sin(Time.unscaledTime * 1.6f));
    }

    public void Pause()
    {
        if (!root || paused || loading || Time.timeScale <= 0f) return;
        paused = true;
        previousScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        previousSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        Time.timeScale = 0;
        AudioListener.pause = true;
        RequestCursor();
        root.gameObject.SetActive(true);
        status.text = "Esc   /   Продолжить";
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void Resume()
    {
        if (!paused || loading) return;
        Restore();
        RequestCursor();
        if (root) root.gameObject.SetActive(false);
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(previousSelection ? previousSelection : null);
    }

    void Restore()
    {
        paused = false;
        Time.timeScale = previousScale;
        AudioListener.pause = previousAudioPause;
    }

    public void Restart() => Load(SceneManager.GetActiveScene().name);
    public void ReturnToMenu() => Load(menuScene);

    void Load(string target)
    {
        if (!paused || loading) return;
        if (string.IsNullOrWhiteSpace(target) || !Application.CanStreamedLevelBeLoaded(target))
        {
            status.text = "Сцена «" + target + "» недоступна.\nПроверь Build Profiles → Scene List.";
            return;
        }
        loading = true;
        status.text = "Загрузка…";
        // Пауза держится до выгрузки старой сцены. OnDisable восстановит время и звук.
        if (SceneManager.LoadSceneAsync(target, LoadSceneMode.Single) == null)
        {
            loading = false;
            status.text = "Не удалось загрузить сцену «" + target + "».";
        }
    }

    void OnDisable()
    {
        if (paused) Restore();
        if (root) root.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (root) Destroy(root.gameObject);
        if (surface) Destroy(surface);
        if (sound) Destroy(sound);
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

    void MakeGem()
    {
        crystal = Area(root, "Crystal", 0, 240, 48, 86);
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
}