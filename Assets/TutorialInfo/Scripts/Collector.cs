using TMPro;
using UnityEngine;

public class Collector : MonoBehaviour
{
    [SerializeField] private int _crystalsToOpen = 4;
    [SerializeField] private Door _door;
    [SerializeField] private TMP_Text _crystalsText;
    [SerializeField] private AudioClip _crystalSound;
    [SerializeField, Range(0f, 1f)] private float _crystalVolume = 0.4f;
    [SerializeField] private DoorCutsceneController _doorCutscene;

    private AudioSource sound;
    private int count;

    private void Awake()
    {
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.spatialBlend = 0f;
        UpdateText();
    }

    public void AddCrystal()
    {
        if (count >= _crystalsToOpen) return;
        count++;
        if (_crystalSound)
        {
            sound.pitch = Random.Range(0.95f, 1.1f);
            sound.PlayOneShot(_crystalSound, _crystalVolume);
        }
        UpdateText();
        if (count != _crystalsToOpen) return;
        if (!_door)
        {
            Debug.LogError("Collector: назначь Door.", this);
            return;
        }
        if (_doorCutscene && _doorCutscene.TryPlay(_door, _crystalsText)) return;
        _door.Open();
        if (_crystalsText) _crystalsText.text = "<color=green>Дверь открывается</color>";
    }

    private void UpdateText()
    {
        if (_crystalsText) _crystalsText.text = $"Кристаллы: {count} / {_crystalsToOpen}";
    }
}
