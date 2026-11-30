using UnityEngine;

[DisallowMultipleComponent]
public sealed class CameraController : MonoBehaviour
{
    [Header("Скорость камеры")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float rotateSpeed = 90f;
    [SerializeField] private float zoomSpeed = 12f;
    [SerializeField] private float fastMoveMultiplier = 2f;

    [Header("Приближение")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float minZoomDistance = 12f;
    [SerializeField] private float maxZoomDistance = 48f;

    private Vector3 cameraOffsetDirection;
    private float cameraOffsetDistance;

    private void Awake()
    {
        if (cameraTransform == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
            {
                cameraTransform = childCamera.transform;
            }
        }

        if (cameraTransform != null)
        {
            cameraOffsetDistance = cameraTransform.localPosition.magnitude;
            cameraOffsetDirection = cameraOffsetDistance > 0.001f
                ? cameraTransform.localPosition.normalized
                : new Vector3(0f, 0.8f, -0.6f).normalized;

            cameraOffsetDistance = Mathf.Clamp(cameraOffsetDistance, minZoomDistance, maxZoomDistance);
            cameraTransform.localPosition = cameraOffsetDirection * cameraOffsetDistance;
        }
    }

    private void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        float rotation = 0f;

        if (Input.GetKey(KeyCode.Q))
        {
            rotation -= 1f;
        }

        if (Input.GetKey(KeyCode.E))
        {
            rotation += 1f;
        }

        float speedMultiplier = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
            ? fastMoveMultiplier
            : 1f;

        transform.Rotate(Vector3.up, rotation * rotateSpeed * Time.deltaTime, Space.World);

        Vector3 moveDirection = transform.right * horizontal + transform.forward * vertical;
        moveDirection.y = 0f;
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        transform.position += moveDirection * moveSpeed * speedMultiplier * Time.deltaTime;

        if (cameraTransform != null)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                cameraOffsetDistance = Mathf.Clamp(
                    cameraOffsetDistance - scroll * zoomSpeed,
                    minZoomDistance,
                    maxZoomDistance);

                cameraTransform.localPosition = cameraOffsetDirection * cameraOffsetDistance;
            }
        }
    }
}
