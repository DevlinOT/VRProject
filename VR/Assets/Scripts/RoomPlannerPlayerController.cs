using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class RoomPlannerPlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 2f;
    private CharacterController body;
    private Camera eyeCamera;
    private float pitch;
    private bool requestedCursorLock;

    public bool IsWalking { get; private set; }

    private void Awake()
    {
        body = GetComponent<CharacterController>();
    }

    public void SetCamera(Camera camera)
    {
        eyeCamera = camera;
    }

    public void ResetLook()
    {
        pitch = 0f;
        eyeCamera.transform.localRotation = Quaternion.identity;
    }

    public void BeginWalking()
    {
        IsWalking = true;
        requestedCursorLock = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
    }

    public void PauseWalking()
    {
        IsWalking = false;
        ReleaseCursor();
    }

    private void ReleaseCursor()
    {
        if (!requestedCursorLock) return;
        requestedCursorLock = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (!IsWalking || !body.enabled || !Application.isFocused) return;

        bool escape;
        bool rightMouse;
        float horizontal;
        float vertical;
        Vector2 look;
#if ENABLE_INPUT_SYSTEM
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        escape = keys != null && keys.escapeKey.wasPressedThisFrame;
        horizontal = keys == null ? 0f :
            (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f);
        vertical = keys == null ? 0f :
            (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
        rightMouse = mouse != null && mouse.rightButton.isPressed;
        look = mouse == null ? Vector2.zero : mouse.delta.ReadValue() * 0.15f;
#else
        escape = Input.GetKeyDown(KeyCode.Escape);
        horizontal = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        vertical = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        rightMouse = Input.GetMouseButton(1);
        look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 3f;
#endif
        if (escape)
        {
            PauseWalking();
            return;
        }

        // Unity Editor can release the cursor without ending the walkthrough.
        if (eyeCamera != null && (Cursor.lockState == CursorLockMode.Locked || rightMouse))
        {
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
            eyeCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 direction = Vector3.ClampMagnitude(new Vector3(horizontal, 0f, vertical), 1f);
        body.SimpleMove(transform.TransformDirection(direction) * walkSpeed);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ReleaseCursor();
    }

    private void OnDisable()
    {
        PauseWalking();
    }
}
