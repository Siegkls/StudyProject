using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] float _speed = 5f;
    [SerializeField] float _jumpSpeed = 6f;
    [SerializeField] float _gravity = -20f;
    [SerializeField] float _mouseSensitivity = 0.04f;
    [SerializeField] float _maxLookAngle = 80f;
    [SerializeField] Transform _cameraTransform;

    [Header("Бег")]
    [SerializeField] float _forwardRunMultiplier = 1.4f;
    [SerializeField] float _fovIncrease = 10f;
    [SerializeField] float _fovSmooth = 7f;

    [Header("Звуки шагов")]
    [SerializeField] AudioSource _footstepSource;
    [SerializeField] AudioClip _walkSound, _runSound, _landSound;
    [SerializeField] float _walkInterval = 0.48f;
    [SerializeField] float _runInterval = 0.29f;
    [SerializeField, Range(0, 1)] float _walkVolume = 0.25f;
    [SerializeField, Range(0, 1)] float _runVolume = 0.5f;
    [SerializeField, Range(0, 1)] float _landVolume = 0.45f;

    [Header("Паладин")]
    [SerializeField] Animator _animator;
    [SerializeField] float _crouchHeight = 1.25f;
    [SerializeField] float _crouchSpeed = 1.8f;
    [SerializeField] float _rollDistance = 3.8f;
    [SerializeField, Min(0.1f)] float _rollDuration = 1.05f;

    [Header("Камера")]
    [SerializeField] bool _thirdPerson;
    [SerializeField] float _cameraDistance = 3f;
    [SerializeField] LayerMask _obstacles = ~0;

    CharacterController body;
    Camera cam;
    Renderer[] meshes;
    InputAction move, look, jump;
    Vector3 originalCenter, eye, rollDirection;
    float vertical, standingHeight, baseFov, pitch, stepTimer, rollLeft;
    float speedFactor = 1f;
    bool low, jumping, rolling;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        if (!_animator) _animator = GetComponentInChildren<Animator>(true);
        if (!_cameraTransform) _cameraTransform = transform.Find("Camera");
        if (!_footstepSource) _footstepSource = GetComponentInChildren<AudioSource>(true);
        if (!_animator || !_cameraTransform ||
            !_cameraTransform.TryGetComponent(out cam))
        {
            Debug.LogError("На Player укажи Camera Transform и Animator паладина.", this);
            enabled = false;
            return;
        }
        standingHeight = body.height;
        originalCenter = body.center;
        eye = _cameraTransform.localPosition;
        // До первого изменения в меню используем значения сцены.
        if (PlayerPrefs.HasKey("Dungeon.MouseTicks"))
            _mouseSensitivity = DungeonMainMenu.Sensitivity;
        if (PlayerPrefs.HasKey("Dungeon.Fov"))
            cam.fieldOfView = DungeonMainMenu.FieldOfView;
        baseFov = cam.fieldOfView;
        _animator.applyRootMotion = false;
        meshes = _animator.GetComponentsInChildren<Renderer>(true);
    }

    void Start()
    {
        move = InputSystem.actions.FindAction("Move", true);
        look = InputSystem.actions.FindAction("Look", true);
        jump = InputSystem.actions.FindAction("Jump", true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        speedFactor = multiplier;
    }

    void Update()
    {
        if (Time.timeScale == 0f || !cam || !_animator || !body.enabled) return;
        float dt = Time.deltaTime;
        var kb = Keyboard.current;
        if (kb != null && kb.vKey.wasPressedThisFrame) _thirdPerson = !_thirdPerson;

        Vector2 mouse = look.ReadValue<Vector2>() * _mouseSensitivity;
        if (!rolling) transform.Rotate(0, mouse.x, 0);
        pitch = Mathf.Clamp(pitch - mouse.y, -_maxLookAngle, _maxLookAngle);
        _cameraTransform.localRotation = Quaternion.Euler(pitch, 0, 0);

        bool grounded = body.isGrounded;
        bool ctrl = kb != null && kb.leftCtrlKey.isPressed;
        if (!rolling)
        {
            if (ctrl && grounded && !jumping) SetLow(true);
            else if (!ctrl && low && CanStand()) SetLow(false);
        }

        bool startRoll = grounded && !low && !rolling && !jumping &&
                         kb != null && kb.qKey.wasPressedThisFrame;
        if (startRoll)
        {
            rolling = true;
            rollLeft = _rollDuration;
            rollDirection = transform.forward;
            SetLow(true);
            _animator.SetTrigger("Roll");
        }

        if (grounded)
        {
            vertical = -2f;
            if (!rolling && !low && !jumping && jump.WasPressedThisFrame())
            {
                vertical = _jumpSpeed;
                jumping = true;
                _animator.SetTrigger("Jump");
            }
        }
        vertical += _gravity * dt;

        Vector2 input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        // Спринт только прямо вперёд. При движении по диагонали остаётся ходьба.
        bool forwardOnly = input.y > 0.1f && Mathf.Abs(input.x) < 0.1f;
        bool run = forwardOnly && !low && !rolling && kb != null && kb.leftShiftKey.isPressed;
        float speed = low ? _crouchSpeed : _speed * speedFactor * (run ? _forwardRunMultiplier : 1f);
        Vector3 delta = (transform.right * input.x + transform.forward * input.y) * speed * dt;
        if (rolling)
        {
            float portion = Mathf.Min(dt, rollLeft) / _rollDuration;
            delta = rollDirection * (_rollDistance * portion);
            rollLeft -= dt;
        }
        delta.y = vertical * dt;
        CollisionFlags flags = body.Move(delta);
        if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
        if (body.isGrounded && vertical <= 0)
        {
            jumping = false;
            if (!grounded && vertical < -3f && !rolling)
            {
                PlaySound(_landSound, _landVolume, 1f);
                stepTimer = 0.3f;
            }
        }

        Vector3 planar = body.velocity;
        planar.y = 0;
        bool moving = input.sqrMagnitude > 0.01f && planar.sqrMagnitude > 0.01f;
        _animator.SetBool("IsCrouching", low && !rolling);
        _animator.SetFloat("Speed", moving && !low && !rolling ? (run ? 2f : 1f) : 0f);
        float targetFov = baseFov + (run && moving ? _fovIncrease : 0f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, dt * _fovSmooth);

        stepTimer -= dt;
        if (moving && body.isGrounded && !rolling && stepTimer <= 0f)
        {
            PlaySound(run ? _runSound : _walkSound,
                      run ? _runVolume : _walkVolume * (low ? 0.55f : 1f),
                      Random.Range(0.94f, 1.06f));
            stepTimer = run ? _runInterval : (low ? 0.7f : _walkInterval);
        }
        if (rolling && rollLeft <= 0)
        {
            rolling = false;
            if (!ctrl && CanStand()) SetLow(false);
        }
    }

    void SetLow(bool value)
    {
        if (low == value) return;
        low = value;
        float height = low ? Mathf.Clamp(_crouchHeight, 2 * body.radius, standingHeight)
                           : standingHeight;
        body.height = height;
        body.center = originalCenter - Vector3.up * ((standingHeight - height) * 0.5f);
    }

    // Проверяем только пространство над головой. Триггеры уровня не мешают вставать.
    bool CanStand()
    {
        Vector3 top = transform.TransformPoint(body.center) +
                      Vector3.up * (body.height * 0.5f - body.radius);
        var hits = Physics.OverlapCapsule(top, top + Vector3.up * (standingHeight - body.height),
                                          body.radius * 0.95f, _obstacles, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
            if (!hit.transform.IsChildOf(transform)) return false;
        return true;
    }

    void LateUpdate()
    {
        if (!cam || !body || Time.timeScale == 0f) return;
        Vector3 pivot = transform.TransformPoint(eye - Vector3.up * (standingHeight - body.height));
        float distance = 0;
        if (_thirdPerson)
        {
            distance = _cameraDistance;
            Vector3 back = -_cameraTransform.forward;
            if (Physics.SphereCast(pivot, 0.22f, back, out RaycastHit hit,
                distance, _obstacles, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0, hit.distance - 0.05f);
        }
        _cameraTransform.position = pivot - _cameraTransform.forward * distance;
        ShowPaladin(!cam.enabled || (_thirdPerson && distance > 0.65f));
    }

    void ShowPaladin(bool visible)
    {
        if (meshes == null) return;
        foreach (var mesh in meshes)
            if (mesh) mesh.forceRenderingOff = !visible;
    }

    void PlaySound(AudioClip clip, float volume, float tone)
    {
        if (!_footstepSource || !clip) return;
        _footstepSource.pitch = tone;
        _footstepSource.PlayOneShot(clip, volume);
    }

    void OnDisable()
    {
        if (cam) cam.fieldOfView = baseFov;
        if (_footstepSource) _footstepSource.Stop();
        if (cam && !cam.enabled) ShowPaladin(true);
        stepTimer = 0;
    }
}