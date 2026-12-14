
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject _panel;
    [SerializeField] private MonoBehaviour _playerController;

    private bool _isPaused;
    private CursorLockMode _savedCursorMode;

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (_isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    private void Pause()
    {
        _isPaused = true;
        _panel.SetActive(true);

        Time.timeScale = 0f;

        _playerController.enabled = false;

        _savedCursorMode = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
    }

    public void Resume()
    {
        _isPaused = false;
        _panel.SetActive(false);

        Time.timeScale = 1f;

        _playerController.enabled = true;

        Cursor.lockState = _savedCursorMode;
    }

    public void Restart()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }
}
