
using UnityEngine;

public class Finish : MonoBehaviour
{
    private bool _finished = false;

    private void OnTriggerEnter(Collider other)
    {
        if (_finished)
            return;

        if (other.GetComponentInParent<FirstPersonController>() != null)
        {
            _finished = true;

            float time = Time.timeSinceLevelLoad;

            Debug.Log("Уровень пройден! Время: " +
                      time.ToString("F2") + " секунд.");
        }
    }
}
