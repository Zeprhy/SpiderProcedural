using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SpiderHybridController : MonoBehaviour
{
    public enum MovementState { GroundWalk, WallClimb, Airborne, Transition }

    [Header("Kamera TPP")]
    public Transform cameraTransform;

    [Header("Layer Permukaan")]
    public LayerMask groundLayer;
    public LayerMask wallLayer;

    [Header("Kecepatan")]
    public float moveSpeed = 4f;
    public float groundTurnSpeed = 10f;
    public float wallTurnSpeed = 120f;
    public float tiltSmoothSpeed = 8f;

    [Header("Lompatan & Gravitasi")]
    public float jumpForce = 9f;
    public float gravity = -20f;

    [Header("Pengaturan Merayap Dinding")]
    public float hoverHeight = 0.28f;
    public float wallStickDistance = 3f;
    public float wallStickSpeed = 15f;

    [Header("Deteksi Permukaan")]
    public float wallProbeDistance = 0.9f;
    public float wallProbeHeight = 0.25f;
    public float wallProbeFan = 0.25f;
    public float minWallHeight = 1.2f;
    public float maxWallNormalY = 0.35f;
    public float minWallApproachDot = 0.3f;
    public float floorProbeRadius = 0.12f;
    public float floorProbeMargin = 0.35f;
    public float minFloorNormalY = 0.65f;

    [Header("Transisi Permukaan")]
    public float transitionDuration = 0.2f;
    public float wallReattachDelay = 0.3f;

    [Header("Referensi Gait")]
    public SpiderGaitManager8 gaitManager;

    public MovementState CurrentState { get; private set; } = MovementState.GroundWalk;
    public bool IsTransitioning => CurrentState == MovementState.Transition;

    private CharacterController controller;
    private float verticalVelocity;
    private float wallIgnoreUntil;
    private float floorIgnoreUntil;
    private Vector3 surfaceNormal = Vector3.up;
    private Vector3 airborneVelocity;

    private Vector3 transitionFromPos;
    private Vector3 transitionToPos;
    private Quaternion transitionFromRot;
    private Quaternion transitionToRot;
    private MovementState transitionTargetState;
    private float transitionProgress;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        if (gaitManager == null)
            gaitManager = GetComponent<SpiderGaitManager8>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        switch (CurrentState)
        {
            case MovementState.GroundWalk:
                HandleGroundMovement();
                break;
            case MovementState.WallClimb:
                HandleWallClimbing();
                break;
            case MovementState.Airborne:
                HandleAirborne();
                break;
            case MovementState.Transition:
                UpdateTransition();
                break;
        }
    }

    Vector3 GetCameraRelativeMoveDirection(Vector3 normal)
    {
        if (cameraTransform == null) return Vector3.zero;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        Vector3 camForward = Vector3.ProjectOnPlane(cameraTransform.forward, normal).normalized;
        Vector3 camRight = Vector3.ProjectOnPlane(cameraTransform.right, normal).normalized;

        return (camForward * v + camRight * h).normalized;
    }

    void HandleGroundMovement()
    {
        controller.enabled = true;
        Vector3 moveDir = GetCameraRelativeMoveDirection(Vector3.up);

        if (controller.isGrounded)
        {
            verticalVelocity = -2f;
            if (Input.GetKeyDown(KeyCode.Space))
                verticalVelocity = jumpForce;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 motion = moveDir * moveSpeed;
        motion.y = verticalVelocity;

        Vector3 groundNormal = Vector3.up;
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit groundHit,
                3f, groundLayer, QueryTriggerInteraction.Ignore))
            groundNormal = groundHit.normal;

        Vector3 heading = moveDir.sqrMagnitude > 0.01f ? moveDir : transform.forward;
        Vector3 projectedHeading = Vector3.ProjectOnPlane(heading, groundNormal).normalized;

        if (projectedHeading.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(projectedHeading, groundNormal);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot,
                groundTurnSpeed * Time.deltaTime);
        }

        controller.Move(motion * Time.deltaTime);
        TryEnterWall(moveDir);
    }

    void TryEnterWall(Vector3 moveDir)
    {
        if (moveDir.sqrMagnitude < 0.01f) return;
        if (Time.time < wallIgnoreUntil) return;

        Vector3 origin = transform.position + Vector3.up * wallProbeHeight;

        if (!SpiderSurfaceSensor.TryDetectWall(origin, moveDir, wallProbeDistance,
                wallProbeFan, wallLayer, maxWallNormalY, minWallHeight, out RaycastHit wallHit))
            return;

        // Jangan menempel kalau arah gerak hanya menyerempet dinding.
        if (Vector3.Dot(moveDir, -wallHit.normal) < minWallApproachDot) return;

        Vector3 targetPos = wallHit.point + wallHit.normal * hoverHeight;
        targetPos.y = transform.position.y;
        Vector3 wallUp = SpiderSurfaceSensor.GetSurfaceUp(wallHit.normal, moveDir);

        BeginTransition(targetPos, Quaternion.LookRotation(wallUp, wallHit.normal),
            MovementState.WallClimb);
    }

    void HandleWallClimbing()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            airborneVelocity = (transform.forward * 4f) + (surfaceNormal * jumpForce);
            CurrentState = MovementState.Airborne;
            return;
        }

        if (TryExitWallToGround()) return;

        Ray stickRay = new Ray(transform.position, -transform.up);
        if (Physics.Raycast(stickRay, out RaycastHit stickHit, wallStickDistance,
                wallLayer | groundLayer, QueryTriggerInteraction.Ignore))
        {
            if (stickHit.normal.y <= minFloorNormalY)
            {
                surfaceNormal = stickHit.normal;
                Vector3 targetPos = stickHit.point + surfaceNormal * hoverHeight;
                transform.position = Vector3.Lerp(transform.position, targetPos,
                    wallStickSpeed * Time.deltaTime);
            }
        }
        else
        {
            CurrentState = MovementState.Airborne;
            airborneVelocity = transform.forward * 2f;
            return;
        }

        float v = Input.GetAxis("Vertical");
        float h = Input.GetAxis("Horizontal");

        if (Mathf.Abs(v) > 0.1f)
            transform.position += transform.forward * (v * moveSpeed * Time.deltaTime);
        if (Mathf.Abs(h) > 0.1f)
            transform.Rotate(Vector3.up, h * wallTurnSpeed * Time.deltaTime, Space.Self);

        Vector3 fallback = cameraTransform != null ? cameraTransform.forward : transform.forward;
        Quaternion targetRot = SpiderSurfaceSensor.BuildRotation(transform.rotation, surfaceNormal, fallback);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot,
            tiltSmoothSpeed * Time.deltaTime);

        TryExitWallToGround();
    }

    bool TryExitWallToGround()
    {
        if (Time.time < floorIgnoreUntil) return false;

        float probeDistance = hoverHeight + floorProbeMargin;
        Vector3 origin = transform.position + Vector3.up * 0.02f;

        if (!SpiderSurfaceSensor.TryDetectFloor(origin, floorProbeRadius, probeDistance,
                groundLayer, minFloorNormalY, out RaycastHit floorHit))
            return false;

        // Hanya turun ke lantai kalau memang sedang bergerak ke bawah.
        bool movingDown = (transform.forward * Input.GetAxis("Vertical")).y < -0.01f;
        if (!movingDown) return false;

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        forward = Vector3.ProjectOnPlane(forward, floorHit.normal);
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.ProjectOnPlane(transform.forward, floorHit.normal);
        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;

        wallIgnoreUntil = Time.time + transitionDuration + wallReattachDelay;

        BeginTransition(
            floorHit.point + floorHit.normal * hoverHeight,
            Quaternion.LookRotation(forward.normalized, floorHit.normal),
            MovementState.GroundWalk);

        return true;
    }

    void HandleAirborne()
    {
        airborneVelocity.y += gravity * Time.deltaTime;

        Vector3 previousPos = transform.position;
        Vector3 delta = airborneVelocity * Time.deltaTime;
        transform.position += delta;

        // Jangan "mendarat" saat masih naik.
        if (airborneVelocity.y > 0f) return;

        if (!SpiderSurfaceSensor.TrySweep(previousPos, delta, floorProbeRadius,
                groundLayer | wallLayer, out RaycastHit landHit))
            return;

        airborneVelocity = Vector3.zero;
        Vector3 normal = landHit.normal;
        MovementState nextState = normal.y >= minFloorNormalY
            ? MovementState.GroundWalk
            : MovementState.WallClimb;

        Vector3 fallback = cameraTransform != null ? cameraTransform.forward : transform.forward;
        Quaternion targetRot = nextState == MovementState.WallClimb
            ? Quaternion.LookRotation(SpiderSurfaceSensor.GetSurfaceUp(normal, fallback), normal)
            : SpiderSurfaceSensor.BuildRotation(transform.rotation, normal, fallback);

        BeginTransition(landHit.point + normal * hoverHeight, targetRot, nextState);
    }

    void BeginTransition(Vector3 targetPos, Quaternion targetRot, MovementState targetState)
    {
        controller.enabled = false;
        transitionFromPos = transform.position;
        transitionToPos = targetPos;
        transitionFromRot = transform.rotation;
        transitionToRot = targetRot;
        transitionTargetState = targetState;
        transitionProgress = 0f;
        airborneVelocity = Vector3.zero;
        verticalVelocity = 0f;
        CurrentState = MovementState.Transition;
        gaitManager?.SetGaitEnabled(false);
    }

    void UpdateTransition()
    {
        transitionProgress += Time.deltaTime / Mathf.Max(0.01f, transitionDuration);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionProgress));

        transform.position = Vector3.Lerp(transitionFromPos, transitionToPos, t);
        transform.rotation = Quaternion.Slerp(transitionFromRot, transitionToRot, t);

        if (transitionProgress < 1f) return;

        transform.position = transitionToPos;
        transform.rotation = transitionToRot;
        surfaceNormal = transitionToRot * Vector3.up;
        CurrentState = transitionTargetState;

        if (CurrentState == MovementState.GroundWalk)
        {
            verticalVelocity = -2f;
            controller.enabled = true;
        }
        else if (CurrentState == MovementState.WallClimb)
        {
            floorIgnoreUntil = Time.time + wallReattachDelay;
        }

        gaitManager?.ReplantAll();
        gaitManager?.SetGaitEnabled(true);
    }
}
