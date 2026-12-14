
using TMPro;
using UnityEngine;

public class Collector : MonoBehaviour
{
    [SerializeField] private int _crystalsToOpen = 4;
    [SerializeField] private Door _door;
    [SerializeField] private TMP_Text _crystalsText;

    private int _crystals;

    private void Start()
    {
        UpdateText();
    }

    public void AddCrystal()
    {
        _crystals++;

        UpdateText();

        Debug.Log($"Кристаллов собрано: {_crystals} из {_crystalsToOpen}");

        if (_crystals == _crystalsToOpen)
        {
            _door.Open();
            _crystalsText.text = "<color=green>Дверь открыта</color>";
        }
    }

    private void UpdateText()
    {
        _crystalsText.text = $"Кристаллы: {_crystals} / {_crystalsToOpen}";
    }
}