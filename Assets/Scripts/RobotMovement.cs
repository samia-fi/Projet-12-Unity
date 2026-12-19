
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(RobotSensors))]
public class RobotMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 0.3f;
    public float rotationSpeed = 90f;

    [Header("Control")]
    public bool manualControl = true;
    public bool cliffProtection = true;
    public bool obstacleProtection = true;

    [Header("Anti-Stuck System")]
    public bool antiStuckEnabled = true;
    public float stuckDelay = 0.6f;
    public float reverseDuration = 0.4f;
    public float recoveryAngle = 100f;

    [Header("Robot Status")]
    public bool isMoving;
    public bool isTurning;
    public bool safetyStop;
    public bool isRecovering;

    private Rigidbody rb;
    private RobotSensors sensors;

    private float moveInput;
    private float turnInput;

    private float stuckTimer;
    private float recoveryTimer;
    private float remainingAngle;
    private float recoveryDirection;

    private int recoveryPhase;
    private int lastDirection = -1;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        sensors = GetComponent<RobotSensors>();

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        rb.angularDamping = 10f;
    }

    void Update()
    {
        if (!manualControl) return;

        moveInput = 0f;
        turnInput = 0f;

        Keyboard k = Keyboard.current;

        if (k == null || !Application.isFocused)
            return;

        if (k.upArrowKey.isPressed ||
            k.zKey.isPressed ||
            k.wKey.isPressed)
            moveInput += 1f;

        if (k.downArrowKey.isPressed ||
            k.sKey.isPressed)
            moveInput -= 1f;

        if (k.leftArrowKey.isPressed ||
            k.qKey.isPressed ||
            k.aKey.isPressed)
            turnInput -= 1f;

        if (k.rightArrowKey.isPressed ||
            k.dKey.isPressed)
            turnInput += 1f;
    }

    void FixedUpdate()
    {
        float move = moveInput;
        float turn = turnInput;

        safetyStop = false;

        // Priorite aux commandes manuelles.
        if (manualControl &&
            (moveInput <= 0f ||
             Mathf.Abs(turnInput) > 0.01f))
        {
            CancelRecovery();
        }

        bool frontCliff = cliffProtection &&
            (sensors.cliffLeft || sensors.cliffRight);

        bool rearCliff = cliffProtection &&
            (sensors.cliffRearLeft ||
             sensors.cliffRearRight);

        bool frontBlocked = obstacleProtection &&
            (sensors.obstacleFront ||
             sensors.bumperTriggered);

        bool rearBlocked = obstacleProtection &&
            sensors.obstacleRear;

        if (!isRecovering)
        {
            bool blocked = moveInput > 0f &&
                (frontBlocked || frontCliff);

            Vector3 horizontalVelocity = rb.linearVelocity;
            horizontalVelocity.y = 0f;

            bool physicallyStuck =
                moveInput > 0f &&
                horizontalVelocity.magnitude < 0.025f;

            if (antiStuckEnabled &&
                Mathf.Abs(turnInput) < 0.01f &&
                (blocked || physicallyStuck))
            {
                stuckTimer += Time.fixedDeltaTime;

                if (stuckTimer >= stuckDelay)
                    StartRecovery();
            }
            else
            {
                stuckTimer = 0f;
            }
        }

        // Phase de degagement automatique.
        if (isRecovering)
        {
            move = 0f;
            turn = 0f;

            if (recoveryPhase == 1)
            {
                if (!rearCliff && !rearBlocked)
                {
                    move = -0.6f;
                    recoveryTimer -= Time.fixedDeltaTime;
                }
                else
                {
                    recoveryTimer = 0f;
                }

                if (recoveryTimer <= 0f)
                {
                    recoveryPhase = 2;
                    move = 0f;
                }
            }
            else if (recoveryPhase == 2)
            {
                float step = Mathf.Min(
                    remainingAngle,
                    rotationSpeed * Time.fixedDeltaTime);

                turn = recoveryDirection *
                    step / Mathf.Max(
                        rotationSpeed * Time.fixedDeltaTime,
                        0.0001f);

                remainingAngle -= step;

                if (remainingAngle <= 0.001f)
                    CancelRecovery();
            }
        }

        // Protection avant.
        if (move > 0f && (frontCliff || frontBlocked))
        {
            move = 0f;
            safetyStop = true;
        }

        // Protection arriere.
        if (move < 0f && (rearCliff || rearBlocked))
        {
            move = 0f;
            safetyStop = true;
        }

        // Rotation independante du deplacement.
        rb.angularVelocity = Vector3.zero;

        if (Mathf.Abs(turn) > 0.01f)
        {
            Quaternion rotation = Quaternion.Euler(
                0f,
                turn * rotationSpeed * Time.fixedDeltaTime,
                0f);

            rb.MoveRotation(rb.rotation * rotation);
        }

        // Deplacement horizontal.
        Vector3 velocity =
            transform.forward * move * moveSpeed;

        rb.linearVelocity = new Vector3(
            velocity.x,
            rb.linearVelocity.y,
            velocity.z);

        isMoving = Mathf.Abs(move) > 0.01f;
        isTurning = Mathf.Abs(turn) > 0.01f;
    }

    void StartRecovery()
    {
        isRecovering = true;
        recoveryPhase = 1;
        recoveryTimer = reverseDuration;
        remainingAngle = recoveryAngle;
        stuckTimer = 0f;

        if (sensors.obstacleLeft &&
            !sensors.obstacleRight)
        {
            recoveryDirection = 1f;
        }
        else if (sensors.obstacleRight &&
                 !sensors.obstacleLeft)
        {
            recoveryDirection = -1f;
        }
        else
        {
            lastDirection *= -1;
            recoveryDirection = lastDirection;
        }
    }

    void CancelRecovery()
    {
        isRecovering = false;
        recoveryPhase = 0;
        stuckTimer = 0f;
    }

    public void SetMovement(float move, float turn)
    {
        if (manualControl) return;

        moveInput = Mathf.Clamp(move, -1f, 1f);
        turnInput = Mathf.Clamp(turn, -1f, 1f);

        if (Mathf.Abs(moveInput) < 0.01f &&
            Mathf.Abs(turnInput) < 0.01f)
        {
            CancelRecovery();
        }
    }

    public void StopRobot()
    {
        moveInput = 0f;
        turnInput = 0f;

        CancelRecovery();

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(
                0f,
                rb.linearVelocity.y,
                0f);

            rb.angularVelocity = Vector3.zero;
        }

        isMoving = false;
        isTurning = false;
        safetyStop = false;
    }

    public void SetManualControl(bool enabled)
    {
        StopRobot();
        manualControl = enabled;
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            StopRobot();
    }

    void OnDisable()
    {
        StopRobot();
    }
}
