
using UnityEngine;
using TMPro;

public class LevelTimer : MonoBehaviour
{
    [SerializeField] private TMP_Text _timerText;

    void Update()
    {
        _timerText.text = Time.timeSinceLevelLoad.ToString("0");
    }
}