using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.InputSystem;

public class CutsceneController : MonoBehaviour
{
    public Camera mainCamera;
    public FirstPersonController playerController;
    public LevelTimer levelTimer;

    private PlayableDirector timeline;
    private bool isPlaying;

    void Start()
    {
        timeline = GetComponent<PlayableDirector>();

        // Если игрок упал — пропускаем катсцену
        if (DeathZone.isRespawning)
        {
            DeathZone.isRespawning = false;

            mainCamera.enabled = true;
            playerController.enabled = true;
            levelTimer.StartTimer();

            return;
        }

        // Запуск катсцены
        timeline.stopped += OnCutsceneFinished;

        isPlaying = true;
        mainCamera.enabled = false;
        playerController.enabled = false;

        timeline.Play();
    }

    void Update()
    {
        if (!isPlaying) return;

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            timeline.Stop();
        }
    }

    void OnCutsceneFinished(PlayableDirector director)
    {
        isPlaying = false;

        mainCamera.enabled = true;
        playerController.enabled = true;

        levelTimer.StartTimer();

        Debug.Log("Катсцена завершена! Таймер запущен.");
    }

    void OnDestroy()
    {
        if (timeline != null)
            timeline.stopped -= OnCutsceneFinished;
    }
}