using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField, Min(0)] private float _openHeight = 3f;
    [SerializeField, Min(0.01f)] private float _speed = 2f;

    private Vector3 closed;
    private bool opening;
    private Vector3 Top => closed + Vector3.up * _openHeight;

    private void Awake() => closed = transform.position;

    // Обычное открытие, если катсцена не назначена.
    public void Open() => opening = true;

    private void Update()
    {
        if (!opening) return;
        transform.position = Vector3.MoveTowards(transform.position, Top,
            Mathf.Max(0.01f, _speed) * Time.deltaTime);
        if (transform.position == Top) OpenInstantly();
    }

    public void SetOpeningTime(float seconds)
    {
        opening = false;
        transform.position = Vector3.MoveTowards(closed, Top,
            Mathf.Max(0f, seconds) * Mathf.Max(0.01f, _speed));
    }

    public void OpenInstantly()
    {
        opening = false;
        transform.position = Top;
    }
}
