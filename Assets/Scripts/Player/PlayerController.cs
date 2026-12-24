using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float runSpeed = 8f;
    public float laneWidth = 2.0f;
    public float laneSwitchSpeed = 10f;
	private float gravityEffective;

    [Header("Custom Gravity & Jump")]
    [Tooltip("Gravity constant. Negative = downward. NOT Physics.gravity.")]
    public float gravity = -25f;

    [Tooltip("Upward velocity on jump. NOT AddForce.")]
    public float jumpForce = 12f;

    [Header("Slide")]
    public float slideHeight = 0.6f;
    public float normalHeight = 2.0f;
    public float slideDuration = 0.8f;

    [Header("Custom Knockback — Student-Written Physics")]
    [Tooltip("How fast knockback velocity decays per second.")]
    public float knockbackDecay = 5f;

    private CharacterController cc;

	private CipherInputActions inputActions;
	private Vector2 moveInput;

    private float verticalVelocity = 0f;
    private Vector3 knockbackVelocity = Vector3.zero;
    private CollisionFlags lastCollisionFlags = CollisionFlags.None;
    private bool gravityInverted;

    private int currentLane = 1;
    private float targetX = 0f;

    private bool isSliding = false;
    private float slideTimer = 0f;
	private bool isJumping = false;

	[Header("Slide Physics (student-written)")]
	public float slideSpeedBoost = 3f;
	public float slideDrag       = 4f;
	private float slideExtraSpeed = 0f;
	
	[Header("Slide Resize Smoothing")]
	public float slideResizeDuration = 0.10f;   // seconds to complete capsule resize
	private Coroutine slideResizeCoroutine;
	
	[Header("Corridor Bounds")]
	[Tooltip("World Y of the ceiling face. Must match the segment prefab ceiling height.")]
	public float corridorCeiling = 3.85f; 

    public float DistanceRun { get; private set; } = 0f;
    public bool IsRunning { get; private set; } = true;
    public bool IsGrounded => cc != null && (gravityInverted
        ? (lastCollisionFlags & CollisionFlags.Above) != 0
        : (lastCollisionFlags & CollisionFlags.Below) != 0);

    void Start()
	{
		cc = GetComponent<CharacterController>();
		currentLane = 1;
		targetX = 0f;
		gravityEffective = gravity;   
		
		cc.height = normalHeight;
		cc.center = new Vector3(0f, normalHeight / 2f, 0f);
        lastCollisionFlags = cc.isGrounded ? CollisionFlags.Below : CollisionFlags.None;

		if (SkillTree.Instance != null)
		{
			runSpeed *= SkillTree.Instance.GetSpeedMultiplier();
		}
	}

	void OnEnable()
	{
		if (inputActions == null)
		{
			inputActions = new CipherInputActions();
			inputActions.Player.Jump.performed += OnJumpAction;
			inputActions.Player.Slide.performed += OnSlideAction;
			inputActions.Player.Gadget1.performed += OnGadget1Action;
			inputActions.Player.Gadget2.performed += OnGadget2Action;
			inputActions.Player.Gadget3.performed += OnGadget3Action;
		}
		inputActions.Player.Enable();
	}

	void OnDisable()
	{
		if (inputActions == null) return;
		inputActions.Player.Disable();
		inputActions.Player.Jump.performed -= OnJumpAction;
		inputActions.Player.Slide.performed -= OnSlideAction;
		inputActions.Player.Gadget1.performed -= OnGadget1Action;
		inputActions.Player.Gadget2.performed -= OnGadget2Action;
		inputActions.Player.Gadget3.performed -= OnGadget3Action;
		inputActions.Dispose();
		inputActions = null;
	}

	private void OnJumpAction(UnityEngine.InputSystem.InputAction.CallbackContext ctx) => OnJump();
	private void OnSlideAction(UnityEngine.InputSystem.InputAction.CallbackContext ctx) => OnSlide();
	private void OnGadget1Action(UnityEngine.InputSystem.InputAction.CallbackContext ctx) => GadgetManager.Instance?.Activate(0);
	private void OnGadget2Action(UnityEngine.InputSystem.InputAction.CallbackContext ctx) => GadgetManager.Instance?.Activate(1);
	private void OnGadget3Action(UnityEngine.InputSystem.InputAction.CallbackContext ctx) => GadgetManager.Instance?.Activate(2);

	private bool IsInputBlocked =>
		!IsRunning ||
		(PauseManager.Instance != null && PauseManager.Instance.IsPaused);

    void Update()
    {
        if (!IsRunning || Time.deltaTime <= 0f) return;
        HandleInput();
        HandleSlide();
        ApplyMovement();
        TrackDistance();
    }
	
	IEnumerator SmoothJumpCoroutine(float direction)
	{
		// Frame 1: apply 55% of jump force — feels more like a physical push-off
		verticalVelocity = jumpForce * 0.55f * direction;
		yield return null;
		// Frame 2: full force — two-frame ramp removes the instantaneous velocity pop
		verticalVelocity = jumpForce * direction;
	}

    void HandleInput()
	{
		if (inputActions == null) return;

		moveInput = inputActions.Player.Move.ReadValue<Vector2>();

		float horizontal = moveInput.x;
		if (horizontal < -0.5f && !laneMoving)
		{
			if (currentLane > 0) { currentLane--; targetX = (currentLane - 1) * laneWidth; }
			laneMoving = true;
		}
		else if (horizontal > 0.5f && !laneMoving)
		{
			if (currentLane < 2) { currentLane++; targetX = (currentLane - 1) * laneWidth; }
			laneMoving = true;
		}
		else if (Mathf.Abs(horizontal) < 0.1f)
		{
			laneMoving = false;
		}
	}

	private bool laneMoving = false;

	void OnJump()
	{
		if (IsInputBlocked) return;
		if (IsGrounded && !isJumping)
		{
			isJumping = true;
			StartCoroutine(SmoothJumpCoroutine(gravityInverted ? -1f : 1f));
		}
	}

	void OnSlide()
	{
		if (IsInputBlocked) return;
		if (IsGrounded && !isSliding)
			StartSlide();
	}
	
	IEnumerator ResizeCapsule(float fromHeight, float toHeight, float duration)
	{
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			// Smoothstep ease: t² (3 - 2t)
			float tEased = t * t * (3f - 2f * t);
			float h = Mathf.Lerp(fromHeight, toHeight, tEased);
			cc.height = h;
			cc.center = new Vector3(0f, h / 2f, 0f);
			yield return null;
		}
		cc.height = toHeight;
		cc.center = new Vector3(0f, toHeight / 2f, 0f);
	}

    void StartSlide()
    {
        isSliding = true;
		slideExtraSpeed = slideSpeedBoost;
        slideTimer = slideDuration;
        if (slideResizeCoroutine != null) StopCoroutine(slideResizeCoroutine);
		slideResizeCoroutine = StartCoroutine(ResizeCapsule(normalHeight, slideHeight, slideResizeDuration));
    }

    void HandleSlide()
    {
        if (!isSliding) return;
        slideTimer -= Time.deltaTime;
        if (slideTimer <= 0f)
        {
            isSliding = false;
			if (slideResizeCoroutine != null) StopCoroutine(slideResizeCoroutine);
			slideResizeCoroutine = StartCoroutine(ResizeCapsule(slideHeight, normalHeight, slideResizeDuration));
        }
    }

    void ApplyMovement()
    {
        if (cc == null)
            return;

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
            return;

        Vector3 move = Vector3.forward * runSpeed;

		if (isSliding && slideExtraSpeed > 0f)
		{
			slideExtraSpeed = Mathf.Lerp(slideExtraSpeed, 0f, slideDrag * deltaTime);
			if (slideExtraSpeed < 0.05f) slideExtraSpeed = 0f;
		}

		float effectiveSpeed = runSpeed + slideExtraSpeed;
        move.z = effectiveSpeed;

        float currentX = transform.position.x;
        float newX = Mathf.Lerp(currentX, targetX, laneSwitchSpeed * deltaTime);
        move.x = (newX - currentX) / deltaTime;

        if (IsGrounded)
        {
            bool movingAwayFromSupport = gravityInverted ? verticalVelocity < 0f : verticalVelocity > 0f;
            if (!movingAwayFromSupport)
                verticalVelocity = gravityInverted ? 2f : -2f;
        }
        else
        {
            gravityEffective = gravityInverted ? Mathf.Abs(gravity) : gravity;
            verticalVelocity += gravityEffective * deltaTime;
        }

        move.y = verticalVelocity;
        knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, knockbackDecay * deltaTime);
        move += knockbackVelocity;

        lastCollisionFlags = cc.Move(move * deltaTime);
        CollisionFlags activeSupport = gravityInverted ? CollisionFlags.Above : CollisionFlags.Below;
        if ((lastCollisionFlags & activeSupport) != 0)
        {
            bool movingAwayFromSupport = gravityInverted ? verticalVelocity < 0f : verticalVelocity > 0f;
            if (!movingAwayFromSupport)
                verticalVelocity = gravityInverted ? 2f : -2f;
            isJumping = false;
        }
    }

    void TrackDistance()
    {
        DistanceRun += runSpeed * Time.deltaTime;
    }

    public void ApplyKnockback(Vector3 sourcePosition, float force = 8f)
    {
        Vector3 dir = (transform.position - sourcePosition).normalized;
		dir.y = 0.4f;
        dir.Normalize();
        knockbackVelocity = dir * force;
    }

    public void StopRunning()
    {
        IsRunning = false;
        knockbackVelocity = Vector3.zero;
        verticalVelocity = 0f;
    }



	public void SwipeLane(int dir)
	{
		if (IsInputBlocked) return;
		int newLane = Mathf.Clamp(currentLane + dir, 0, 2);
		if (newLane != currentLane)
		{
			currentLane = newLane;
			targetX = (currentLane - 1) * laneWidth;
		}
	}


	public void SwipeJump()
	{
		if (IsInputBlocked) return;
		if (IsGrounded && !isJumping)
		{
			isJumping = true;
			StartCoroutine(SmoothJumpCoroutine(gravityInverted ? -1f : 1f));
		}
	}


	public void SwipeSlide()
	{
		if (IsInputBlocked) return;
		if (IsGrounded && !isSliding)
			StartSlide();
	}
	
	/// <summary>
	/// Called by GravityInversion to flip the effective gravity direction.
	/// Also resets verticalVelocity to give CIPHER an initial push toward the new surface.
	/// </summary>
	public void SetGravityInverted(bool inverted)
	{
		// Give a small initial impulse so CIPHER starts moving toward the new surface
		// rather than waiting for gravity alone to accelerate it.
        gravityInverted = inverted;
		verticalVelocity = inverted ? Mathf.Abs(gravity) * 0.3f : gravity * 0.3f;
		Debug.Log($"[PlayerController] Gravity inverted: {inverted}. Initial vel: {verticalVelocity:F2}");
	}
}