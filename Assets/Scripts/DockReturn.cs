using System.Collections.Generic;
using UnityEngine;

public class DockReturn : MonoBehaviour
{
    [Header("Dock References")]
    public Transform dockPoint;

    [Header("Navigation Settings")]
    [Tooltip("Distance d'arrivée considérée comme sur la station (m)")]
    public float arrivalDistance = 0.25f;

    [Tooltip("Distance entre deux points mémorisés à l'aller (m)")]
    public float breadcrumbSpacing = 0.6f;

    [Tooltip("Distance pour valider un point intermédiaire du chemin retour (m)")]
    public float waypointTolerance = 0.25f;

    [Header("Status (Lecture seule)")]
    [SerializeField] private bool isReturning;
    [SerializeField] private bool isCharging;
    [SerializeField] private bool unreachableWarning;
    [SerializeField] private int recordedWaypoints;

    public bool IsReturning => isReturning;
    public bool IsCharging => isCharging;
    public bool UnreachableWarning => unreachableWarning;
    public float DistanceToDock => dockPoint != null
        ? Vector3.Distance(
            new Vector3(transform.position.x, 0f, transform.position.z),
            new Vector3(dockPoint.position.x, 0f, dockPoint.position.z))
        : 0f;

    private readonly List<Vector3> pathHistory = new List<Vector3>();
    private int currentWaypointIndex = -1;
    private float avoidTimer;
    private float avoidDirection;
    private float stuckTimer;
    private Vector3 lastProgressPos;

    void Awake()
    {
        if (dockPoint == null)
        {
            GameObject found = GameObject.Find("DockPoint");
            if (found != null)
                dockPoint = found.transform;
        }
    }

    public void ResetDockState()
    {
        isReturning = false;
        isCharging = false;
        unreachableWarning = false;
        avoidTimer = 0f;
        stuckTimer = 0f;
        pathHistory.Clear();
        currentWaypointIndex = -1;
        RecordBreadcrumb(true);
    }

    public void RecordBreadcrumb(bool force = false)
    {
        Vector3 pos = transform.position;
        if (force || pathHistory.Count == 0)
        {
            pathHistory.Add(pos);
            recordedWaypoints = pathHistory.Count;
            return;
        }

        Vector3 last = pathHistory[pathHistory.Count - 1];
        Vector3 delta = pos - last;
        delta.y = 0f;

        if (delta.magnitude >= breadcrumbSpacing)
        {
            pathHistory.Add(pos);
            recordedWaypoints = pathHistory.Count;
        }
    }

    public void BeginReturn()
    {
        if (dockPoint == null)
        {
            Debug.LogError("[DockReturn] DockPoint non assigné !");
            unreachableWarning = true;
            return;
        }

        isReturning = true;
        isCharging = false;
        unreachableWarning = false;
        avoidTimer = 0f;
        stuckTimer = 0f;
        lastProgressPos = transform.position;
        currentWaypointIndex = pathHistory.Count - 1;

        Debug.Log($"[DockReturn] Retour à la base amorcé (distance : {DistanceToDock:F2} m).");
    }

    public bool HasArrivedAtDock()
    {
        if (dockPoint == null) return false;
        return DistanceToDock <= arrivalDistance;
    }

    public void BeginCharging()
    {
        isReturning = false;
        isCharging = true;
        Debug.Log("[DockReturn] Robot sur la station : recharge en cours.");
    }

    public void FinishCharging()
    {
        isCharging = false;
        isReturning = false;
        pathHistory.Clear();
        RecordBreadcrumb(true);
        Debug.Log("[DockReturn] Batterie pleine (100 %) : reprise du nettoyage.");
    }

    /// <summary>
    /// Calcule les commandes (move, turn) pour rentrer à la station en respectant les capteurs.
    /// </summary>
    public void TickReturn(RobotSensors sensors, float dt, out float move, out float turn)
    {
        move = 0f;
        turn = 0f;

        if (dockPoint == null)
            return;

        // 1. Priorité absolue : sécurité vide et obstacles
        bool cliff = sensors.cliffLeft || sensors.cliffRight;
        bool blocked = sensors.obstacleFront || sensors.bumperTriggered || cliff;

        if (blocked && avoidTimer <= 0f)
        {
            avoidTimer = 0.85f;
            if (sensors.obstacleLeft && !sensors.obstacleRight)
                avoidDirection = 1f;
            else if (sensors.obstacleRight && !sensors.obstacleLeft)
                avoidDirection = -1f;
            else
                avoidDirection = Random.value < 0.5f ? -1f : 1f;
        }

        if (avoidTimer > 0f)
        {
            avoidTimer -= dt;
            if (cliff)
                move = -0.5f;
            else
                move = 0f;

            turn = avoidDirection;
            return;
        }

        // Surveillance blocage prolongé pendant le retour
        Vector3 moved = transform.position - lastProgressPos;
        moved.y = 0f;
        if (moved.magnitude > 0.08f)
        {
            lastProgressPos = transform.position;
            stuckTimer = 0f;
        }
        else
        {
            stuckTimer += dt;
            if (stuckTimer > 5f)
            {
                if (!unreachableWarning)
                {
                    unreachableWarning = true;
                    Debug.LogWarning("[DockReturn] Passage retour difficile, bascule vers la balise directe.");
                }
                currentWaypointIndex = -1; // Bascule directe vers dockPoint
                stuckTimer = 0f;
            }
        }

        // 2. Sélection de la cible courante (chemin mémorisé ou balise finale)
        Vector3 targetPos = dockPoint.position;

        if (currentWaypointIndex >= 0 && currentWaypointIndex < pathHistory.Count)
        {
            Vector3 wp = pathHistory[currentWaypointIndex];
            Vector3 toWp = wp - transform.position;
            toWp.y = 0f;

            if (toWp.magnitude <= waypointTolerance)
            {
                currentWaypointIndex--;
            }

            if (currentWaypointIndex >= 0)
                targetPos = pathHistory[currentWaypointIndex];
        }

        // 3. Guidage angulaire vers la cible
        Vector3 toTarget = targetPos - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.0001f)
            return;

        float angle = Vector3.SignedAngle(transform.forward, toTarget.normalized, Vector3.up);

        if (Mathf.Abs(angle) > 15f)
        {
            move = 0.15f;
            turn = Mathf.Clamp(angle / 45f, -1f, 1f);
        }
        else
        {
            move = DistanceToDock < 0.6f ? 0.5f : 1f;
            turn = Mathf.Clamp(angle / 30f, -1f, 1f);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (dockPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(dockPoint.position, arrivalDistance);
        }

        Gizmos.color = Color.yellow;
        for (int i = 0; i < pathHistory.Count - 1; i++)
        {
            Gizmos.DrawLine(pathHistory[i], pathHistory[i + 1]);
        }
    }
}
