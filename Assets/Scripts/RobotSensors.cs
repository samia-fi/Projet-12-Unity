
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class RobotSensors : MonoBehaviour
{
    [Header("Obstacle Sensors")]
    public float obstacleRange = 0.15f;
    public float sensorAngle = 45f;
    public float rearRange = 0.12f;

    [Header("Cliff Sensors")]
    public float cliffRange = 0.15f;
    public float sensorOffset = 0.20f;
    public float sideOffset = 0.09f;
    public float groundProbeHeight = 0.03f;

    public LayerMask environmentMask = ~0;

    [Header("Sensor Results")]
    public bool obstacleFront;
    public bool obstacleLeft;
    public bool obstacleRight;
    public bool obstacleRear;

    public bool cliffLeft;
    public bool cliffRight;
    public bool cliffRearLeft;
    public bool cliffRearRight;

    public bool bumperTriggered;

    private float lastBumper = -100f;

    void FixedUpdate()
    {
        Vector3 f = transform.forward;
        Vector3 r = transform.right;

        obstacleFront = CheckObstacle(f, obstacleRange);

        obstacleLeft = CheckObstacle(
            Quaternion.Euler(0, -sensorAngle, 0) * f,
            obstacleRange);

        obstacleRight = CheckObstacle(
            Quaternion.Euler(0, sensorAngle, 0) * f,
            obstacleRange);

        obstacleRear = CheckObstacle(-f, rearRange);

        Vector3 front = transform.position
            + f * sensorOffset;

        Vector3 rear = transform.position
            - f * sensorOffset;

        cliffLeft = CheckCliff(
            front - r * sideOffset);

        cliffRight = CheckCliff(
            front + r * sideOffset);

        cliffRearLeft = CheckCliff(
            rear - r * sideOffset);

        cliffRearRight = CheckCliff(
            rear + r * sideOffset);

        bumperTriggered =
            Time.fixedTime - lastBumper < 0.15f;
    }

    bool Detect(Vector3 origin, Vector3 direction,
                float distance, bool groundOnly = false)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction,
            distance,
            environmentMask,
            QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            if (groundOnly && hit.normal.y < 0.8f)
                continue;

            return true;
        }

        return false;
    }

    bool CheckObstacle(Vector3 direction, float range)
    {
        Vector3 origin = transform.position;

        float distance = sensorOffset + range;

        bool hit = Detect(origin, direction, distance);

        Debug.DrawRay(
            origin,
            direction * distance,
            hit ? Color.red : Color.green);

        return hit;
    }

    bool CheckCliff(Vector3 origin)
    {
        origin += Vector3.up * groundProbeHeight;

        float distance = cliffRange + groundProbeHeight;

        bool ground = Detect(
            origin,
            Vector3.down,
            distance,
            true);

        Debug.DrawRay(
            origin,
            Vector3.down * distance,
            ground ? Color.green : Color.red);

        return !ground;
    }

    void OnCollisionEnter(Collision collision)
    {
        CheckContact(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        CheckContact(collision);
    }

    void CheckContact(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (Mathf.Abs(contact.normal.y) < 0.5f)
            {
                lastBumper = Time.fixedTime;
                bumperTriggered = true;
                break;
            }
        }
    }
}
