using System.Collections;
using System.Collections.Generic;
using UnityEngine;
















public class AndroidInputHandler : MonoBehaviour
{
    

    [Header("Swipe Settings")]
    public float swipeThreshold    = 50f;
    public float maxSwipeTime      = 0.4f;
    public float doubleTapInterval = 0.3f;

    [Header("Tilt Settings (Accelerometer)")]
    public float laneThreshold  = 20f;
    public float laneDeadZone   = 5f;
    public float laneChangeCooldown = 0.4f;

    [Header("Gyroscope Settings")]
    public float gyroJumpThreshold  = 3.0f;
    public float gyroSlideThreshold = 3.0f;
    public float gyroCooldown       = 0.4f;

    [Header("Touch Fallback")]
    public bool  enableTouchFallback = true;
    public float tapCooldown         = 0.5f;

    

    private PlayerController playerController;

    
    private Vector2 touchStartPos;
    private float   touchStartTime;
    private bool    isSwiping;
    private int     activeFingerId = -1;
    private readonly System.Collections.Generic.HashSet<int> consumedFingerIds = new System.Collections.Generic.HashSet<int>();
    private bool    swipeActedThisFrame;
    private float   lastTapTimeLeft  = -1f;
    private float   lastTapTimeRight = -1f;

    
    private float laneChangeTimer = 0f;
    private float gyroTimer       = 0f;
    private float tapTimer        = 0f;
    private float baselineTiltX   = 0f;
    private bool  isNeutral       = true;

    

    void Start()
    {
        if (!Application.isMobilePlatform)
        {
            enabled = false;
            return;
        }

        playerController = GameObject.FindGameObjectWithTag("Player")
                                     ?.GetComponent<PlayerController>();

        if (SystemInfo.supportsGyroscope)
        {
            Input.gyro.enabled = true;
            Debug.Log("[AndroidInput] Gyroscope enabled.");
        }
        else
        {
            Debug.Log("[AndroidInput] Gyroscope not available — using touch fallback.");
        }

        baselineTiltX = Input.acceleration.x;
    }

    void Update()
    {
        if (playerController == null) return;

        
        if (laneChangeTimer > 0f) laneChangeTimer -= Time.deltaTime;
        if (gyroTimer       > 0f) gyroTimer       -= Time.deltaTime;
        if (tapTimer        > 0f) tapTimer         -= Time.deltaTime;

        
        HandleSwipeInput();
        HandleSensorInput();
    }

    

    void HandleSwipeInput()
    {
        if (Input.touchCount == 0) return;

        
        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            if (t0.phase == TouchPhase.Began && t1.phase == TouchPhase.Began)
            {
                consumedFingerIds.Add(t0.fingerId);
                consumedFingerIds.Add(t1.fingerId);
                GadgetManager.Instance?.Activate(2);
                return;
            }
        }

        Touch touch = Input.GetTouch(0);

        switch (touch.phase)
        {
            case TouchPhase.Began:
                touchStartPos  = touch.position;
                touchStartTime = Time.realtimeSinceStartup;
                activeFingerId = touch.fingerId;
                isSwiping      = true;
                if (IsPointerOverUI(touch.position, touch.fingerId))
                    consumedFingerIds.Add(touch.fingerId);
                break;

            case TouchPhase.Ended:
                if (!isSwiping) break;
                isSwiping = false;
                if (consumedFingerIds.Remove(touch.fingerId)) break;

                Vector2 delta    = touch.position - touchStartPos;
                float   duration = Time.realtimeSinceStartup - touchStartTime;
                bool    leftHalf = touchStartPos.x < Screen.width * 0.5f;
                string classification = ClassifyTouch(delta, duration);

                if (classification == "swipe")
                {
                    swipeActedThisFrame = true;
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        playerController.SwipeLane(delta.x < 0f ? -1 : 1);
                    }
                    else if (delta.y > 0f) playerController.SwipeJump();
                    else              playerController.SwipeSlide();
                }
                else if (classification == "tap")
                {
                    if (IsPointerOverUI(touch.position, touch.fingerId)) break;

                    if (leftHalf)
                    {
                        if (Time.realtimeSinceStartup - lastTapTimeLeft <= doubleTapInterval)
                            GadgetManager.Instance?.Activate(0);
                        else if (!SystemInfo.supportsGyroscope || !Input.gyro.enabled)
                        {
                            bool topHalf = touchStartPos.y > Screen.height * 0.5f;
                            if (topHalf) playerController.SwipeJump(); else playerController.SwipeSlide();
                        }
                        lastTapTimeLeft = Time.realtimeSinceStartup;
                    }
                    else
                    {
                        if (Time.realtimeSinceStartup - lastTapTimeRight <= doubleTapInterval)
                            GadgetManager.Instance?.Activate(1);
                        else if (!SystemInfo.supportsGyroscope || !Input.gyro.enabled)
                        {
                            bool topHalf = touchStartPos.y > Screen.height * 0.5f;
                            if (topHalf) playerController.SwipeJump(); else playerController.SwipeSlide();
                        }
                        lastTapTimeRight = Time.realtimeSinceStartup;
                    }
                }
                break;

            case TouchPhase.Canceled:
                isSwiping = false;
                break;
        }
    }

    

    void HandleSensorInput()
    {
        if (swipeActedThisFrame)
        {
            // A swipe already drove the player this frame; tilt waits for the next one.
            swipeActedThisFrame = false;
            return;
        }

        HandleTiltLanes();
        HandleGyroJumpSlide();
        // Touch fallback actions are classified on touch Ended inside
        // HandleSwipeInput; firing on Began would double-trigger with swipes.
    }

    public string ClassifyTouch(Vector2 delta, float duration)
    {
        float dist = delta.magnitude;
        if (dist >= swipeThreshold && duration <= maxSwipeTime)
            return "swipe";
        if (dist < 20f && duration < 0.2f)
            return "tap";
        return "none";
    }

    void HandleTiltLanes()
    {
        if (laneChangeTimer > 0f) return;

        float rawX   = Input.acceleration.x - baselineTiltX;
        float tiltDeg = rawX * 90f;

        if (tiltDeg < -laneThreshold)
        {
            playerController.SwipeLane(-1);
            laneChangeTimer = laneChangeCooldown;
            isNeutral = false;
        }
        else if (tiltDeg > laneThreshold)
        {
            playerController.SwipeLane(1);
            laneChangeTimer = laneChangeCooldown;
            isNeutral = false;
        }
        else if (Mathf.Abs(tiltDeg) < laneDeadZone)
        {
            isNeutral = true;
        }
    }

    void HandleGyroJumpSlide()
    {
        if (!Input.gyro.enabled || gyroTimer > 0f) return;

        float pitch = Input.gyro.rotationRate.x;

        if (pitch < -gyroJumpThreshold)
        {
            playerController.SwipeJump();
            gyroTimer = gyroCooldown;
        }
        else if (pitch > gyroSlideThreshold)
        {
            playerController.SwipeSlide();
            gyroTimer = gyroCooldown;
        }
    }

    // Retained for compatibility; actual fallback actions happen on touch Ended
    // through ClassifyTouch so a touch can never be both a tap and a swipe.
    // Retained for compatibility; actual fallback actions happen on touch Ended
    // through ClassifyTouch so a touch can never be both a tap and a swipe.
    void HandleTouchFallback()
    {
    }

    bool IsPointerOverUI(Vector2 screenPos) => IsPointerOverUI(screenPos, -1);

    public bool IsPointerOverUI(Vector2 screenPos, int pointerId)
    {
        return UnityEngine.EventSystems.EventSystem.current != null
            && UnityEngine.EventSystems.EventSystem.current
                          .IsPointerOverGameObject(pointerId);
    }

    public void Recalibrate()
    {
        baselineTiltX = Input.acceleration.x;
        Debug.Log($"[AndroidInput] Recalibrated. Baseline = {baselineTiltX:F2}");
    }
}