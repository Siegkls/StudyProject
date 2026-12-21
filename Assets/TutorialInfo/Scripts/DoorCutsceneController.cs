using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

[RequireComponent(typeof(PlayableDirector))]
public class DoorCutsceneController : MonoBehaviour
{
    [SerializeField] private Camera _doorCamera;
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private FirstPersonController _playerController;
    [SerializeField] private LevelTimer _levelTimer;
    [SerializeField] private AudioClip _mechanismSound;
    [SerializeField, Range(0f, 1f)] private float _volume = 0.55f;
    [SerializeField, Range(0f, 25f)] private float _zoom = 12f;

    private PlayableDirector director;
    private Door door;
    private TMP_Text label;
    private AudioSource audioOut;
    private bool active, used, wasPlaying, wasTiming, hadCamera, sounded, titled;
    private float fov;
    private int startFrame;

    private void Awake()
    {
        director = GetComponent<PlayableDirector>();
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.None;
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.spatialBlend = 0f;
        audioOut.clip = _mechanismSound;
        audioOut.volume = _volume;
    }

    public bool TryPlay(Door target, TMP_Text text)
    {
        if (used || !isActiveAndEnabled || !target) return false;
        if (!_mainCamera || !_doorCamera || !_playerController || !_levelTimer ||
            _mainCamera == _doorCamera || !director.playableAsset ||
            director.playableAsset.duration < 3.95 || _doorCamera.gameObject == gameObject)
        {
            Debug.LogWarning("Проверь поля DoorCutsceneController и длительность Timeline (4 секунды). Дверь откроется без ролика.", this);
            return false;
        }

        door = target;
        label = text;
        used = active = true;
        startFrame = Time.frameCount;
        fov = _doorCamera.fieldOfView;
        wasPlaying = _playerController.enabled;
        wasTiming = _levelTimer.enabled;
        hadCamera = _mainCamera.enabled;
        _levelTimer.enabled = false;
        _mainCamera.enabled = false;
        _playerController.enabled = false;
        _doorCamera.gameObject.SetActive(true);
        _doorCamera.enabled = true;
        director.timeUpdateMode = DirectorUpdateMode.GameTime;
        director.stopped += Finish;
        director.time = 0;
        director.Play();
        director.Evaluate();
        return true;
    }

    private void LateUpdate()
    {
        if (!active) return;
        if (Time.timeScale <= 0f)
        {
            if (audioOut.isPlaying) audioOut.Pause();
            return;
        }
        if (Time.frameCount > startFrame && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            director.Stop();
            Finish(director);
            return;
        }
        if (_playerController && _playerController.enabled) _playerController.enabled = false;
        float t = (float)director.time;
        _doorCamera.fieldOfView = Mathf.SmoothStep(fov, Mathf.Max(10f, fov - _zoom), t / 3f);
        if (t >= 1f)
        {
            if (door) door.SetOpeningTime(t - 1f);
            if (!sounded && _mechanismSound)
            {
                sounded = true;
                audioOut.Play();
            }
            else if (sounded && !audioOut.isPlaying) audioOut.UnPause();
        }
        if (t >= 3f && !titled)
        {
            titled = true;
            if (label) label.text = "<color=#88FF88>Путь открыт</color>";
        }
    }

    private void Finish(PlayableDirector source)
    {
        if (!active) return;
        active = false;
        if (source) source.stopped -= Finish;
        if (audioOut) audioOut.Stop();
        if (door) door.OpenInstantly();
        if (label) label.text = "<color=green>Дверь открыта</color>";
        if (_doorCamera)
        {
            _doorCamera.fieldOfView = fov;
            _doorCamera.gameObject.SetActive(false);
        }
        if (_mainCamera) _mainCamera.enabled = hadCamera;
        if (_levelTimer) _levelTimer.enabled = wasTiming;
        if (_playerController) _playerController.enabled = wasPlaying;
    }

    private void OnDisable()
    {
        if (!active) return;
        if (director) director.Stop();
        Finish(director);
    }
}
