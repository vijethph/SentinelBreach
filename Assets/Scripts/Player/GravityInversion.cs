using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gravity inversion power-up effect. The player root and CharacterController never rotate;
/// only the explicitly assigned visual root performs the roll.
/// </summary>
public class GravityInversion : MonoBehaviour
{
    public static GravityInversion Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Duration added to the current inversion hold when a chip is collected.")]
    public float invertDuration = 6f;

    [Tooltip("Seconds to complete the 180-degree visual roll.")]
    public float flipTweenDuration = 0.35f;

    [Tooltip("Maximum screen-edge tint opacity while inverted.")]
    [Range(0f, 0.18f)]
    public float overlayAlpha = 0.18f;

    [Header("References")]
    [SerializeField, Tooltip("Rendered CIPHER model transform. Never assign the player root.")]
    private Transform visualRoot;

    [Tooltip("Optional full-screen Image overlay tinted during inversion.")]
    public Image invertOverlay;

    private bool isInverted;
    private Coroutine activeCoroutine;
    private PlayerController playerController;
    private Quaternion visualRootBaseRotation;
    private float inversionExpiresAt;
    private float pendingHoldDuration;
    private bool hasEnteredInvertedHold;
    private bool hasVisualRoot;

    public bool IsInverted => isInverted;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        playerController = GetComponent<PlayerController>();
        if (visualRoot == null || visualRoot == transform)
        {
            Debug.LogError("[GravityInversion] Assign the Cipher model child to visualRoot; the player root is never a roll target.", this);
        }
        else
        {
            visualRootBaseRotation = visualRoot.localRotation;
            hasVisualRoot = true;
        }

        if (invertOverlay != null)
        {
            invertOverlay.raycastTarget = false;
            Color color = invertOverlay.color;
            color.a = 0f;
            invertOverlay.color = color;
            invertOverlay.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        StopAndRestore();
    }

    private void OnDestroy()
    {
        StopAndRestore();
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Called by CollectibleManager when an Invert Chip is collected.</summary>
    public void Activate()
    {
        if (!hasVisualRoot || visualRoot == null)
            return;

        if (playerController == null)
        {
            Debug.LogError("[GravityInversion] PlayerController is required to activate inversion.", this);
            return;
        }

        float duration = Mathf.Max(0f, invertDuration);
        if (activeCoroutine == null)
        {
            pendingHoldDuration = duration;
            inversionExpiresAt = 0f;
            hasEnteredInvertedHold = false;
            activeCoroutine = StartCoroutine(InversionCoroutine());
        }
        else if (hasEnteredInvertedHold)
        {
            inversionExpiresAt = Mathf.Max(inversionExpiresAt, Time.time) + duration;
        }
        else
        {
            pendingHoldDuration += duration;
        }
    }

    private IEnumerator InversionCoroutine()
    {
        try
        {
            isInverted = true;
            playerController.SetGravityInverted(true);
            SetOverlayActive(true);
            yield return StartCoroutine(FlipRoll(0f, 180f));
            hasEnteredInvertedHold = true;
            inversionExpiresAt = Time.time + pendingHoldDuration;
            pendingHoldDuration = 0f;

            while (true)
            {
                while (Time.time < inversionExpiresAt)
                    yield return null;

                playerController.SetGravityInverted(false);
                yield return StartCoroutine(FlipRoll(180f, 0f));

                // A pickup during the return roll extends the same effect. Complete this roll,
                // then smoothly roll back into the inverted state without restarting a coroutine.
                if (Time.time >= inversionExpiresAt)
                    break;

                playerController.SetGravityInverted(true);
                yield return StartCoroutine(FlipRoll(0f, 180f));
            }
        }
        finally
        {
            RestoreState();
            activeCoroutine = null;
        }
    }

    private IEnumerator FlipRoll(float fromZ, float toZ)
    {
        if (!hasVisualRoot || visualRoot == null)
            yield break;

        Quaternion from = visualRootBaseRotation * Quaternion.Euler(0f, 0f, fromZ);
        Quaternion to = visualRootBaseRotation * Quaternion.Euler(0f, 0f, toZ);
        float duration = Mathf.Max(0f, flipTweenDuration);
        if (duration <= 0f)
        {
            visualRoot.localRotation = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            visualRoot.localRotation = Quaternion.Slerp(from, to, eased);
            yield return null;
        }

        visualRoot.localRotation = to;
    }

    private void SetOverlayActive(bool active)
    {
        if (invertOverlay == null)
            return;

        invertOverlay.raycastTarget = false;
        Color color = invertOverlay.color;
        color.a = active ? Mathf.Clamp(overlayAlpha, 0f, 0.18f) : 0f;
        invertOverlay.color = color;
        invertOverlay.gameObject.SetActive(active);
    }

    private void RestoreState()
    {
        if (playerController != null)
            playerController.SetGravityInverted(false);

        isInverted = false;
        pendingHoldDuration = 0f;
        inversionExpiresAt = 0f;
        hasEnteredInvertedHold = false;
        if (hasVisualRoot && visualRoot != null)
            visualRoot.localRotation = visualRootBaseRotation;
        SetOverlayActive(false);
    }

    private void StopAndRestore()
    {
        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
            activeCoroutine = null;
        }

        RestoreState();
    }
}
