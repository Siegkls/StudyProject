using UnityEngine;

public class Finish : MonoBehaviour
{
    [SerializeField] private LevelTimer _levelTimer;

    private bool _finished = false;

    private void OnTriggerEnter(Collider other)
    {
        if (_finished)
            return;

        if (other.GetComponentInParent<FirstPersonController>() != null)
        {
            _finished = true;

            // Останавливаем игровой таймер
            _levelTimer.StopTimer();

            // Получаем реальное время прохождения
            float time = _levelTimer.ElapsedTime;

            Debug.Log("Уровень пройден! Время: " +
                      time.ToString("F2") + " секунд.");
        }
    }
}