using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ThirdPersonOrbitCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0, 0.85f, 0);

    [Header("Distance & Orbit")]
    public float distance = 3.5f;
    public float minDistance = 1.2f;
    public float maxDistance = 12.0f;
    public float xSpeed = 120.0f;
    public float ySpeed = 80.0f;
    [Tooltip("Negative values let you tilt the camera UP towards the temple roof and sky!")]
    public float yMinLimit = -50f;
    public float yMaxLimit = 75f;
    public float zoomSensitivity = 3.0f;

    private float currentX = 0.0f;
    private float currentY = 15.0f;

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
    }

    void LateUpdate()
    {
        if (!target) return;

        bool isOrbiting = false;
        float mouseX = 0f;
        float mouseY = 0f;
        float scroll = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            isOrbiting = Mouse.current.rightButton.isPressed;
            Vector2 delta = Mouse.current.delta.ReadValue();
            mouseX = delta.x * 0.1f;
            mouseY = delta.y * 0.1f;
            scroll = Mouse.current.scroll.ReadValue().y * 0.001f;
        }
#else
        isOrbiting = Input.GetMouseButton(1);
        mouseX = Input.GetAxis("Mouse X");
        mouseY = Input.GetAxis("Mouse Y");
        scroll = Input.GetAxis("Mouse ScrollWheel");
#endif

        if (isOrbiting)
        {
            currentX += mouseX * xSpeed * Time.deltaTime * 50f;
            currentY -= mouseY * ySpeed * Time.deltaTime * 50f;
        }

        currentY = Mathf.Clamp(currentY, yMinLimit, yMaxLimit);
        distance = Mathf.Clamp(distance - scroll * zoomSensitivity, minDistance, maxDistance);

        // When tilting upward (currentY < 0), smoothly raise the focus point so you frame both Chibi and the towering temple/sky!
        float lookUpFactor = Mathf.InverseLerp(0f, -50f, currentY);
        Vector3 dynamicOffset = targetOffset + new Vector3(0f, lookUpFactor * 1.4f, 0f);
        Vector3 focusPoint = target.position + dynamicOffset;

        Quaternion rotation = Quaternion.Euler(currentY, currentX, 0);
        Vector3 position = rotation * new Vector3(0.0f, 0.0f, -distance) + focusPoint;

        // Keep the camera physically above the Pavement floor so the floor never disappears,
        // while preserving the upward rotation so you can look straight up at the temple roof and sky!
        float minCamY = target.position.y + 0.18f;
        if (position.y < minCamY)
        {
            position.y = minCamY;
        }

        transform.position = position;
        transform.rotation = rotation;
    }
}