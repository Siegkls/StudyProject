using UnityEngine;
using UnityEngine.InputSystem;

public class FirstPersonController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] private float _speed = 5f;
    [SerializeField] private float _jumpSpeed = 6f;
    [SerializeField] private float _gravity = -20f;
    [SerializeField] private float _mouseSensitivity = 0.1f;
    [SerializeField] private float _maxLookAngle = 80f;
    [SerializeField] private Transform _cameraTransform;

    [Header("Бег")]
    [SerializeField] private float _runMultiplier = 1.8f;
    [SerializeField] private float _fovIncrease = 10f;
    [SerializeField] private float _fovSmooth = 7f;

    [Header("Звуки шагов")]
    [SerializeField] private AudioSource _footstepSource;
    [SerializeField] private AudioClip _walkSound;
    [SerializeField] private AudioClip _runSound;
    [SerializeField] private AudioClip _landSound;
    [SerializeField] private float _walkInterval = 0.48f;
    [SerializeField] private float _runInterval = 0.29f;

    private const float GroundedVelocity = -2f;

    private CharacterController _controller;
    private Camera _camera;

    private InputAction _moveAction;
    private InputAction _lookAction;
    private InputAction _jumpAction;

    private float _verticalVelocity;
    private float _pitch;
    private float _normalSpeed;
    private float _normalFov;
    private float _stepTimer;

    private bool _isRunning;

    void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _camera = _cameraTransform.GetComponent<Camera>();

        _normalSpeed = _speed;
        _normalFov = _camera.fieldOfView;
    }

    void Start()
    {
        _moveAction = InputSystem.actions.FindAction("Move");
        _lookAction = InputSystem.actions.FindAction("Look");
        _jumpAction = InputSystem.actions.FindAction("Jump");

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        // Управление мышью
        Vector2 look = _lookAction.ReadValue<Vector2>()
            * _mouseSensitivity;

        transform.Rotate(0, look.x, 0);

        _pitch = Mathf.Clamp(
            _pitch - look.y,
            -_maxLookAngle,
            _maxLookAngle
        );

        _cameraTransform.localRotation =
            Quaternion.Euler(_pitch, 0, 0);

        // Движение
        Vector2 input = _moveAction.ReadValue<Vector2>();
        input = Vector2.ClampMagnitude(input, 1f);

        bool isMoving = input.sqrMagnitude > 0.01f;

        // Бег на левый Shift
        _isRunning = Keyboard.current != null &&
                     Keyboard.current.leftShiftKey.isPressed &&
                     isMoving;

        float currentSpeed = _isRunning
            ? _speed * _runMultiplier
            : _speed;

        Vector3 velocity =
            (transform.right * input.x +
             transform.forward * input.y) * currentSpeed;

        // Прыжок
        if (_controller.isGrounded)
        {
            _verticalVelocity = GroundedVelocity;

            if (_jumpAction.WasPressedThisFrame())
            {
                _verticalVelocity = _jumpSpeed;
            }
        }

        // Гравитация
        _verticalVelocity += _gravity * Time.deltaTime;
        velocity.y = _verticalVelocity;

        bool wasGrounded = _controller.isGrounded;

        _controller.Move(velocity * Time.deltaTime);

        // Звук приземления
        if (!wasGrounded && _controller.isGrounded &&
            _verticalVelocity < -3f)
        {
            if (_footstepSource != null && _landSound != null)
            {
                _footstepSource.pitch = 1f;
                _footstepSource.PlayOneShot(_landSound, 0.45f);
            }

            _stepTimer = 0.3f;
        }

        // Проверка реального движения
        Vector3 actualVelocity = _controller.velocity;
        actualVelocity.y = 0f;

        bool moving = actualVelocity.sqrMagnitude > 0.1f;

        // Плавное изменение FOV
        float targetFov = _isRunning && moving
            ? _normalFov + _fovIncrease
            : _normalFov;

        _camera.fieldOfView = Mathf.Lerp(
            _camera.fieldOfView,
            targetFov,
            Time.deltaTime * _fovSmooth
        );

        // Воспроизведение шагов
        HandleFootsteps(moving && isMoving);
    }

    private void HandleFootsteps(bool moving)
    {
        // В воздухе шаги не проигрываются
        if (!_controller.isGrounded)
        {
            _stepTimer = 0f;
            return;
        }

        if (!moving)
        {
            _stepTimer = Mathf.Max(
                0f,
                _stepTimer - Time.deltaTime
            );

            return;
        }

        if (_footstepSource == null) return;

        _stepTimer -= Time.deltaTime;

        if (_stepTimer <= 0f)
        {
            AudioClip clip = _isRunning
                ? _runSound
                : _walkSound;

            if (clip == null) return;

            // Случайное изменение тональности
            _footstepSource.pitch = Random.Range(0.94f, 1.06f);

            float volume = _isRunning ? 0.5f : 0.25f;

            _footstepSource.PlayOneShot(clip, volume);

            _stepTimer = _isRunning
                ? _runInterval
                : _walkInterval;
        }
    }

    // Работа зоны ускорения
    public void SetSpeedMultiplier(float multiplier)
    {
        _speed = _normalSpeed * multiplier;
    }

    // Отключение управления при катсцене и паузе
    void OnDisable()
    {
        if (_camera != null)
            _camera.fieldOfView = _normalFov;

        if (_footstepSource != null)
            _footstepSource.Stop();

        _stepTimer = 0f;
    }
}