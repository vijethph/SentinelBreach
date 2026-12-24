using UnityEngine;

/// <summary>
/// Camera proxy target for Cinemachine. Mirrors CIPHER's X/Z and keeps the
/// camera's follow offset inside the corridor in both gravity orientations.
/// </summary>
public class CameraTarget : MonoBehaviour
{
    [Header("Target to Follow")]
    [Tooltip("Drag the CIPHER root GameObject here.")]
    public Transform cipherTransform;

    [Header("Y Clamp Settings")]
    [Tooltip("Minimum normal-state Y for the camera proxy.")]
    public float minY = 0.5f;

    [Tooltip("Maximum normal-state Y. With the 1.6 m camera offset, keep this below 2.05 m.")]
    public float maxY = 1.4f;

    [Tooltip("Minimum Y while CIPHER is supported by the ceiling.")]
    public float invertedMinY = 0.8f;

    [Tooltip("Maximum Y while CIPHER is supported by the ceiling. Keep the camera below the corridor ceiling.")]
    public float invertedMaxY = 1.8f;

    [Header("Smoothing")]
    [Tooltip("How fast the proxy follows CIPHER's Y.")]
    public float yFollowSpeed = 5f;

    [Tooltip("How fast the proxy follows CIPHER's X during lane switches.")]
    public float xFollowSpeed = 10f;

    private float currentY;

    private void Start()
    {
        if (cipherTransform == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null)
                cipherTransform = found.transform;
        }

        if (cipherTransform == null)
            return;

        GetYBounds(out float min, out float max);
        currentY = Mathf.Clamp(cipherTransform.position.y, min, max);
        transform.position = new Vector3(cipherTransform.position.x, currentY, cipherTransform.position.z);
    }

    private void LateUpdate()
    {
        if (cipherTransform == null || Time.deltaTime <= 0f)
            return;

        Vector3 cipherPos = cipherTransform.position;
        GetYBounds(out float min, out float max);

        float newX = Mathf.Lerp(transform.position.x, cipherPos.x, xFollowSpeed * Time.deltaTime);
        currentY = Mathf.Lerp(currentY, cipherPos.y, yFollowSpeed * Time.deltaTime);
        currentY = Mathf.Clamp(currentY, min, max);
        transform.position = new Vector3(newX, currentY, cipherPos.z);
    }

    private void GetYBounds(out float min, out float max)
    {
        bool inverted = GravityInversion.Instance != null && GravityInversion.Instance.IsInverted;
        min = inverted ? invertedMinY : minY;
        max = inverted ? invertedMaxY : maxY;
    }
}
