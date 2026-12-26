using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class LaneMovement : MonoBehaviour
{
    [Header("Lanes")]
    [SerializeField] private float[] lanePositionsX = { -2f, 0f, 2f };
    [SerializeField] private int startLaneIndex = 1;

    [Header("Horizontal Movement")]
    [SerializeField] private float laneSwitchSpeed = 16f;
    [SerializeField] private bool clampToBounds = true;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 12.2f;
    [SerializeField] private float gravity = -30f;
    [SerializeField] private float fastFallSpeed = -26f;

    [Header("Slide")]
    [SerializeField] private float slideDuration = 0.72f;
    [SerializeField] private float slideHeightMultiplier = 0.42f;

    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int SlideHash = Animator.StringToHash("Slide");
    private static readonly int DodgeLeftHash = Animator.StringToHash("DodgeLeft");
    private static readonly int DodgeRightHash = Animator.StringToHash("DodgeRight");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    private static readonly int IsPausedHash = Animator.StringToHash("IsPaused");

    private CharacterController controller;
    private Animator animator;
    private WorldScroller worldScroller;

    private int currentLaneIndex;
    private float groundY;
    private float fixedZ;
    private float verticalVelocity;
    private bool isGrounded = true;

    private bool isSliding;
    private float slideTimer;
    private float postJumpGraceTimer;
    private float jumpBufferTimer;

    private float defaultHeight;
    private Vector3 defaultCenter;
    private bool hasRunningParam;
    private bool hasPausedParam;

    public bool IsSliding => isSliding;
    public bool IsGrounded => isGrounded;
    public bool HasJumpClearance => !isGrounded || postJumpGraceTimer > 0f;
    public float GroundY => groundY;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        // Forgiving, fair runner capsule dimensions (fits cleanly inside 2m lanes and under 1.25m high beams)
        controller.radius = 0.34f;
        controller.height = 1.85f;
        controller.center = new Vector3(0f, 0.925f, 0f);
        controller.skinWidth = 0.04f;
        controller.stepOffset = 0.15f;

        defaultHeight = controller.height;
        defaultCenter = controller.center;

        if (lanePositionsX == null || lanePositionsX.Length == 0)
        {
            lanePositionsX = new[] { -2f, 0f, 2f };
        }

        currentLaneIndex = Mathf.Clamp(startLaneIndex, 0, lanePositionsX.Length - 1);
        groundY = transform.position.y;
        fixedZ = transform.position.z;

        controller.enabled = false;
        Vector3 pos = transform.position;
        pos.x = lanePositionsX[currentLaneIndex];
        transform.position = pos;
        controller.enabled = true;

        RefreshAnimatorParams();
    }

    public void RefreshAnimatorParams()
    {
        animator = GetComponentInChildren<Animator>();
        hasRunningParam = false;
        hasPausedParam = false;
        if (animator == null || animator.runtimeAnimatorController == null) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.nameHash == IsRunningHash) hasRunningParam = true;
            if (p.nameHash == IsPausedHash) hasPausedParam = true;
        }
    }

    public void SetMenuIdleMode(bool inMenu)
    {
        RefreshAnimatorParams();
        if (controller == null) controller = GetComponent<CharacterController>();

        // In Hero Main Menu, stand cleanly on the right side facing the camera (with the 180m moonlit cemetery behind him!)
        if (controller != null) controller.enabled = false;
        Vector3 pos = transform.position;
        if (inMenu)
        {
            pos.x = 1.05f;
            pos.y = groundY;
            pos.z = fixedZ;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 156f, 0f);
        }
        else
        {
            currentLaneIndex = Mathf.Clamp(startLaneIndex, 0, lanePositionsX.Length - 1);
            pos.x = lanePositionsX[currentLaneIndex];
            pos.y = groundY;
            pos.z = fixedZ;
            transform.position = pos;
            transform.rotation = Quaternion.identity;
        }
        if (controller != null) controller.enabled = true;

        if (animator != null)
        {
            if (hasRunningParam) animator.SetBool(IsRunningHash, !inMenu);
            if (hasPausedParam) animator.SetBool(IsPausedHash, false);
            animator.speed = 1f;
        }
    }

    public void SetPausedPose(bool paused)
    {
        if (animator != null && hasPausedParam)
        {
            animator.SetBool(IsPausedHash, paused);
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsRunning)
        {
            return;
        }

        if (worldScroller == null)
        {
            worldScroller = FindAnyObjectByType<WorldScroller>();
        }

        if (postJumpGraceTimer > 0f) postJumpGraceTimer -= Time.deltaTime;
        if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.deltaTime;

        UpdateRunAnimationSpeed();
        ReadInput();
        if (jumpBufferTimer > 0f && isGrounded)
        {
            jumpBufferTimer = 0f;
            Jump();
        }
        UpdateSlide();
        MoveCharacter();
    }

    private void UpdateRunAnimationSpeed()
    {
        if (animator == null || worldScroller == null) return;
        // 1:1 stride speed scaling so The Watcher visibly sprints faster and faster as the run accelerates!
        float speedRatio = worldScroller.CurrentSpeed / Mathf.Max(1f, worldScroller.BaseSpeed);
        animator.speed = Mathf.Clamp(0.88f * speedRatio, 0.85f, 2.40f);
    }

    private void ReadInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
        {
            ChangeLane(-1);
        }
        else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
        {
            ChangeLane(1);
        }

        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
        {
            if (isGrounded) Jump();
            else jumpBufferTimer = 0.16f;
        }

        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
        {
            StartSlide();
        }
    }

    public void ChangeLane(int direction)
    {
        int nextIndex = currentLaneIndex + direction;
        if (nextIndex < 0 || nextIndex >= lanePositionsX.Length)
        {
            return;
        }

        currentLaneIndex = nextIndex;
        GameManager.Instance?.PlayDodgeSfx();

        if (animator != null && isGrounded && !isSliding)
        {
            animator.ResetTrigger(DodgeLeftHash);
            animator.ResetTrigger(DodgeRightHash);
            animator.SetTrigger(direction < 0 ? DodgeLeftHash : DodgeRightHash);
        }
    }

    public void Jump()
    {
        if (!isGrounded) return;

        if (isSliding) EndSlide();

        isGrounded = false;
        verticalVelocity = jumpForce;
        GameManager.Instance?.PlayJumpSfx();

        if (animator != null)
        {
            animator.ResetTrigger(SlideHash);
            animator.SetTrigger(JumpHash);
        }
    }

    public void StartSlide()
    {
        if (!isGrounded)
        {
            verticalVelocity = Mathf.Min(verticalVelocity, fastFallSpeed);
        }

        slideTimer = slideDuration;
        if (isSliding) return;

        isSliding = true;
        GameManager.Instance?.PlayDodgeSfx();

        float newHeight = defaultHeight * slideHeightMultiplier;
        controller.height = newHeight;
        controller.center = new Vector3(defaultCenter.x, newHeight * 0.5f, defaultCenter.z);

        if (animator != null)
        {
            animator.ResetTrigger(JumpHash);
            animator.SetTrigger(SlideHash);
        }
    }

    private void UpdateSlide()
    {
        if (!isSliding) return;

        if (isGrounded)
        {
            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0f)
            {
                EndSlide();
            }
        }
    }

    private void EndSlide()
    {
        isSliding = false;
        controller.height = defaultHeight;
        controller.center = defaultCenter;
    }

    private void MoveCharacter()
    {
        Vector3 currentPos = transform.position;

        float targetX = lanePositionsX[currentLaneIndex];
        if (clampToBounds)
        {
            targetX = Mathf.Clamp(targetX, lanePositionsX[0], lanePositionsX[lanePositionsX.Length - 1]);
        }

        float nextX = Mathf.Lerp(currentPos.x, targetX, laneSwitchSpeed * Time.deltaTime);
        if (clampToBounds)
        {
            nextX = Mathf.Clamp(nextX, lanePositionsX[0], lanePositionsX[lanePositionsX.Length - 1]);
        }

        float nextY = currentPos.y;
        if (!isGrounded)
        {
            verticalVelocity += gravity * Time.deltaTime;
            nextY += verticalVelocity * Time.deltaTime;

            if (nextY <= groundY)
            {
                nextY = groundY;
                verticalVelocity = 0f;
                isGrounded = true;
                postJumpGraceTimer = 0.16f; // Forgiving landing grace so trailing heel never clips the back lip of an obstacle
            }
        }

        if (animator != null)
        {
            animator.SetBool(IsGroundedHash, isGrounded);
        }

        // Lock Z strictly to fixedZ so physics can NEVER push the player off the back of the road!
        Vector3 delta = new Vector3(nextX - currentPos.x, nextY - currentPos.y, fixedZ - currentPos.z);
        controller.Move(delta);
    }
}
