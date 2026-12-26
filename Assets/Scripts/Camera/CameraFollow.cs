using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target & Framing (Close Behind-the-Shoulder View)")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 3.45f, -5.2f);
    [SerializeField] private float pitchAngle = 14f;

    [Header("Smoothing & Speed Feel")]
    [SerializeField] private float horizontalFollowSpeed = 9f;
    [SerializeField] private float verticalFollowSpeed = 6f;
    [SerializeField] private bool followHorizontal = true;
    [SerializeField] private float baseFov = 60f;
    [SerializeField] private float maxSpeedFov = 68f;
    [SerializeField] private float boostFov = 74f;

    [Header("Hero Main Menu Framing")]
    [SerializeField] private Vector3 menuWorldOffsetFromOrigin = new Vector3(0.05f, 1.45f, -3.55f);
    [SerializeField] private Vector3 menuLookTargetOffset = new Vector3(0.15f, 1.18f, 3.0f);
    [SerializeField] private float menuToRunTransitionDuration = 0.75f;

    private Camera cam;
    private WorldScroller worldScroller;
    private float anchorZ = 30f;
    private bool inMenuMode;
    private bool isTransitioning;
    private float transitionT;
    private Vector3 transitionStartPos;
    private Quaternion transitionStartRot;
    private float shakeTimer;
    private float shakeMagnitude;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        EnsureTarget();
    }

    private void EnsureTarget()
    {
        if (target == null)
        {
            LaneMovement player = FindAnyObjectByType<LaneMovement>();
            if (player != null) target = player.transform;
        }
        if (target != null) anchorZ = target.position.z;
    }

    public void ConfigureChaseSightline(Vector3 chaseOffset, float chasePitch)
    {
        offset = chaseOffset;
        pitchAngle = chasePitch;
    }

    public void TriggerImpactShake(float duration = 0.30f, float magnitude = 0.24f)
    {
        shakeTimer = duration;
        shakeMagnitude = magnitude;
    }

    public void SetMenuMode(bool menuActive, bool snapImmediate = true)
    {
        EnsureTarget();
        inMenuMode = menuActive;

        if (menuActive)
        {
            isTransitioning = false;
            if (snapImmediate)
            {
                Vector3 baseOrigin = new Vector3(0f, 0f, anchorZ);
                transform.position = baseOrigin + menuWorldOffsetFromOrigin;
                transform.LookAt(baseOrigin + menuLookTargetOffset);
                if (cam != null) cam.fieldOfView = 45f;
            }
        }
        else if (!snapImmediate && target != null)
        {
            isTransitioning = true;
            transitionT = 0f;
            transitionStartPos = transform.position;
            transitionStartRot = transform.rotation;
        }
        else if (target != null)
        {
            isTransitioning = false;
            transform.position = GetChasePosition();
            transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);
            if (cam != null) cam.fieldOfView = baseFov;
        }
    }

    private Vector3 GetChasePosition()
    {
        float x = followHorizontal ? target.position.x + offset.x : offset.x;
        float y = target.position.y + offset.y;
        float z = anchorZ + offset.z;
        return new Vector3(x, y, z);
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (inMenuMode)
        {
            Vector3 baseOrigin = new Vector3(0f, 0f, anchorZ);
            float breatheX = Mathf.Sin(Time.unscaledTime * 0.55f) * 0.08f;
            float breatheY = Mathf.Cos(Time.unscaledTime * 0.42f) * 0.04f;
            Vector3 desiredPos = baseOrigin + menuWorldOffsetFromOrigin + new Vector3(breatheX, breatheY, 0f);
            transform.position = Vector3.Lerp(transform.position, desiredPos, 4f * Time.unscaledDeltaTime);
            Quaternion lookRot = Quaternion.LookRotation((baseOrigin + menuLookTargetOffset) - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 5f * Time.unscaledDeltaTime);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 45f, 4f * Time.unscaledDeltaTime);
            return;
        }

        if (isTransitioning)
        {
            transitionT += Time.deltaTime / Mathf.Max(0.1f, menuToRunTransitionDuration);
            float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionT));

            transform.position = Vector3.Lerp(transitionStartPos, GetChasePosition(), ease);
            transform.rotation = Quaternion.Slerp(transitionStartRot, Quaternion.Euler(pitchAngle, 0f, 0f), ease);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(45f, baseFov, ease);

            if (transitionT >= 1f) isTransitioning = false;
            return;
        }

        float dt = Time.unscaledDeltaTime;
        Vector3 currentPos = transform.position;
        float desiredX = followHorizontal ? target.position.x + offset.x : offset.x;
        float desiredY = Mathf.Max(0f, target.position.y) * 0.55f + offset.y;
        float desiredZ = anchorZ + offset.z;

        float nextX = Mathf.Lerp(currentPos.x, desiredX, horizontalFollowSpeed * dt);
        float nextY = Mathf.Lerp(currentPos.y, desiredY, verticalFollowSpeed * dt);

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= dt;
            float damper = Mathf.Clamp01(shakeTimer / 0.30f);
            shakeOffset = Random.insideUnitSphere * (shakeMagnitude * damper);
        }

        transform.position = new Vector3(nextX, nextY, desiredZ) + shakeOffset;
        transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);

        if (cam != null)
        {
            if (worldScroller == null) worldScroller = FindAnyObjectByType<WorldScroller>();
            float targetFov = baseFov;
            if (worldScroller != null)
            {
                targetFov = worldScroller.IsSpeedBoostActive
                    ? boostFov
                    : Mathf.Lerp(baseFov, maxSpeedFov, worldScroller.SpeedNormalized);
            }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 4f * dt);
        }
    }
}
