using UnityEngine;

/// <summary>
/// Follows a player's ball and orbits around it while the right mouse button is held in this camera's half of the screen.
/// </summary>
public class CameraController : MonoBehaviour
{
    public GameObject player;
    public float sensitivity = 5f;

    private Vector3 offset;
    private float rotationY = 0f; // pitch
    private float rotationX = 0f; // yaw
    private Camera cam;
    private bool isDragging = false;
    private bool dragStartedInViewport = false;

    /// <summary>
    /// Stores the starting offset from the ball and the starting angles.
    /// </summary>
    private void Start()
    {
        offset = transform.position - player.transform.position;
        cam = GetComponent<Camera>();

        Vector3 angles = transform.eulerAngles;
        rotationX = angles.y;
        rotationY = angles.x;
    }

    /// <summary>
    /// Applies mouse drag rotation and keeps the camera aimed at the ball.
    /// </summary>
    private void LateUpdate()
    {
        if (Input.GetMouseButtonDown(1))
        {
            isDragging = true;
            dragStartedInViewport = IsMouseInViewport();
        }

        if (Input.GetMouseButtonUp(1))
        {
            isDragging = false;
            dragStartedInViewport = false;
        }

        if (isDragging && dragStartedInViewport)
        {
            rotationX += Input.GetAxis("Mouse X") * sensitivity;
            rotationY -= Input.GetAxis("Mouse Y") * sensitivity;
            // Stops the camera from flipping over the top
            rotationY = Mathf.Clamp(rotationY, -80, 80);
        }

        transform.position = player.transform.position + Quaternion.Euler(rotationY, rotationX, 0) * offset;
        transform.LookAt(player.transform.position);
    }

    /// <summary>
    /// Whether the mouse is inside this camera's split-screen viewport.
    /// </summary>
    /// <returns>True if inside.</returns>
    private bool IsMouseInViewport()
    {
        Vector3 mousePos = Input.mousePosition;
        Rect camRect = cam.rect;
        float screenW = Screen.width;
        float screenH = Screen.height;

        float leftEdge = camRect.x * screenW;
        float rightEdge = (camRect.x + camRect.width) * screenW;
        float topEdge = (1f - camRect.y) * screenH;
        float bottomEdge = (1f - (camRect.y + camRect.height)) * screenH;

        return mousePos.x >= leftEdge && mousePos.x <= rightEdge &&
               mousePos.y >= bottomEdge && mousePos.y <= topEdge;
    }

    /// <summary>
    /// Replaces the camera's offset from the ball.
    /// </summary>
    /// <param name="newOffset">New offset.</param>
    public void UpdateOffset(Vector3 newOffset)
    {
        offset = newOffset;
    }
}
