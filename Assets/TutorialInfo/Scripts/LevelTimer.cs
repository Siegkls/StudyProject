using UnityEngine;
using TMPro;

public class LevelTimer : MonoBehaviour
{
    [SerializeField] private TMP_Text _timerText;

    private float elapsedTime;
    private bool isRunning;

    public float ElapsedTime => elapsedTime;

    void Awake()
    {
        elapsedTime = 0f;
        isRunning = false;
        _timerText.text = "0";
    }

    void Update()
    {
        if (!isRunning) return;

        elapsedTime += Time.deltaTime;
        _timerText.text = elapsedTime.ToString("0");
    }

    public void StartTimer()
    {
        elapsedTime = 0f;
        isRunning = true;
    }

    public void StopTimer()
    {
        isRunning = false;
    }
}