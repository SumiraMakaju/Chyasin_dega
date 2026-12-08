using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ThirdPersonOrbitCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0, 0.88f, 0);

    [Header("Distance & Smooth Zoom")]
    [Tooltip("Current camera distance from target")]
    public float distance = 3.5f;
    [Tooltip("Closest zoom (portrait view of Chibi)")]
    public float minDistance = 0.6f;
    [Tooltip("Furthest zoom (full panoramic monument & sky view)")]
    public float maxDistance = 25.0f;
    [Tooltip("How much distance changes per scroll notch")]
    public float zoomStep = 1.6f;
    [Tooltip("Smoothness of zoom transition")]
    public float zoomSmoothSpeed = 12.0f;

    [Header("Orbit Speeds & Limits")]
    public float xSpeed = 120.0f;
    public float ySpeed = 80.0f;
    [Tooltip("Negative values tilt camera UP towards the temple roof and sky (-50 deg)!")]
    public float yMinLimit = -50f;
    public float yMaxLimit = 75f;

    private float currentX = 0.0f;
    private float currentY = 15.0f;
    private float targetDistance = 3.5f;

    void Start()
    {
        if (target != null)
        {
            currentX = target.eulerAngles.y + 180f;
        }
        else
        {
            currentX = transform.eulerAngles.y;
        }
        currentY = 15.0f;
        targetDistance = distance;
    }

    void LateUpdate()
    {
        if (!target) return;

        bool isOrbiting = false;
        float mouseX = 0f;
        float mouseY = 0f;
        float scroll = 0f;
        float keyZoom = 0f;

        bool canOrbit = (HeritageLoreManager.Instance == null || !HeritageLoreManager.Instance.isCardOpen);

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            isOrbiting = canOrbit && (Mouse.current.rightButton.isPressed || Mouse.current.leftButton.isPressed);
            Vector2 delta = Mouse.current.delta.ReadValue();
            mouseX = delta.x;
            mouseY = delta.y;

            float rawScroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(rawScroll) > 0.01f)
            {
                // Normalize scroll wheel notches across various mouse drivers
                scroll = Mathf.Sign(rawScroll) * Mathf.Clamp(Mathf.Abs(rawScroll) / 120.0f, 0.5f, 2.0f);
            }
        }

        if (Keyboard.current != null)
        {
            // Keyboard zoom hotkeys (+ / - or keypad + / -)
            if (Keyboard.current.equalsKey.isPressed || Keyboard.current.numpadPlusKey.isPressed) keyZoom += 1f;
            if (Keyboard.current.minusKey.isPressed || Keyboard.current.numpadMinusKey.isPressed) keyZoom -= 1f;
        }
#else
        isOrbiting = canOrbit && (Input.GetMouseButton(1) || Input.GetMouseButton(0));
        mouseX = Input.GetAxis("Mouse X") * 12f;
        mouseY = Input.GetAxis("Mouse Y") * 12f;

        float rawScroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(rawScroll) > 0.001f)
        {
            scroll = Mathf.Sign(rawScroll);
        }

        if (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus)) keyZoom += 1f;
        if (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus)) keyZoom -= 1f;
#endif

        // Left/Right-click orbit rotation (frame-rate independent, calibrated sensitivity)
        if (isOrbiting)
        {
            currentX += mouseX * (xSpeed * 0.003f);
            currentY -= mouseY * (ySpeed * 0.003f);
        }

        currentY = Mathf.Clamp(currentY, yMinLimit, yMaxLimit);

        // Apply mouse scroll wheel zoom (proportional to distance for smooth close-up & panoramic control)
        if (Mathf.Abs(scroll) > 0.001f)
        {
            float dynamicStep = Mathf.Max(0.3f, targetDistance * 0.14f) * (zoomStep / 1.6f);
            targetDistance -= scroll * dynamicStep;
        }

        // Apply keyboard zoom (+ / -)
        if (Mathf.Abs(keyZoom) > 0.01f)
        {
            targetDistance -= keyZoom * (zoomStep * 3.5f) * Time.deltaTime;
        }

        targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);

        // Smooth cinematic interpolation
        distance = Mathf.Lerp(distance, targetDistance, Time.deltaTime * zoomSmoothSpeed);

        // Dynamic framing:
        // 1. When tilting upward (currentY < 0), raise focus point so the towering monument is in view.
        // 2. When zooming in close (distance < 1.2m), frame higher toward her face and traditional jewelry.
        float lookUpFactor = Mathf.InverseLerp(0f, -50f, currentY);
        float closeUpFactor = Mathf.InverseLerp(2.0f, minDistance, distance);
        Vector3 dynamicOffset = targetOffset + new Vector3(0f, lookUpFactor * 1.4f + closeUpFactor * 0.15f, 0f);
        Vector3 focusPoint = target.position + dynamicOffset;

        Quaternion rotation = Quaternion.Euler(currentY, currentX, 0);
        Vector3 position = rotation * new Vector3(0.0f, 0.0f, -distance) + focusPoint;

        // Floor safety lock: camera stays above Pavement so the brick floor never disappears
        float minCamY = target.position.y + 0.18f;
        if (position.y < minCamY)
        {
            position.y = minCamY;
        }

        transform.position = position;
        transform.rotation = rotation;
    }
}
