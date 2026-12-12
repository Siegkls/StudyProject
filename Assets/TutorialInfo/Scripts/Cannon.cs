
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Cannon : MonoBehaviour
{
    [SerializeField] private GameObject _ballPrefab;
    [SerializeField] private float _force = 20f;
    [SerializeField] private float _lifetime = 5f;

    [SerializeField] private TMP_Text _prompt;
    [SerializeField] private Transform _playerCamera;
    [SerializeField] private Transform _barrel;

    [SerializeField] private float _interactionDistance = 3f;
    [SerializeField] private float _aimAngle = 10f;

    private bool _canShoot;

    void Start()
    {
        if (_prompt != null)
            _prompt.gameObject.SetActive(false);
    }

    void Update()
    {
        _canShoot = IsLookingAtCannon();

        if (_prompt != null)
            _prompt.gameObject.SetActive(_canShoot);

        if (_canShoot &&
            Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            Shoot();
        }
    }

    bool IsLookingAtCannon()
    {
        if (_playerCamera == null || _barrel == null)
            return false;

        Vector3 directionToCannon =
            _barrel.position - _playerCamera.position;

        if (directionToCannon.magnitude > _interactionDistance)
            return false;

        float angle = Vector3.Angle(
            _playerCamera.forward,
            directionToCannon
        );

        return angle <= _aimAngle;
    }

    void Shoot()
    {
        if (_ballPrefab == null || _barrel == null)
            return;

        GameObject ball = Instantiate(
            _ballPrefab,
            _barrel.position + _barrel.forward * 1.5f,
            _barrel.rotation
        );

        Rigidbody rb = ball.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.AddForce(
                _barrel.forward * _force,
                ForceMode.Impulse
            );
        }

        Destroy(ball, _lifetime);
    }
}
