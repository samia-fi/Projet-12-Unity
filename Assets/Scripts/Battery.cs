using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Battery : MonoBehaviour
{
    [Header("Battery Settings")]
    [Tooltip("Pourcentage perdu par mètre parcouru (ex: 1.5 % / m)")]
    public float consumptionPerMeter = 1.5f;

    [Tooltip("Seuil de batterie faible en %")]
    [Range(1f, 50f)]
    public float lowBatteryThreshold = 15f;

    [Tooltip("Vitesse de recharge en % par seconde à la station")]
    public float chargeRatePerSecond = 25f;

    [Header("Status (Lecture seule)")]
    [SerializeField] private float currentBattery = 100f;
    [SerializeField] private float totalDistanceTraveled = 0f;
    [SerializeField] private bool lowBatteryTriggered = false;

    public float CurrentPercent => currentBattery;
    public float TotalDistance => totalDistanceTraveled;
    public bool IsLow => currentBattery < lowBatteryThreshold;
    public bool IsEmpty => currentBattery <= 0.001f;
    public bool IsFull => currentBattery >= 99.99f;

    public event Action LowBattery;
    public event Action BatteryDepleted;

    private Rigidbody rb;
    private Vector3 lastPosition;
    private bool skipNextFrameDistance;
    private bool depletedTriggered;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
            Debug.LogError($"[{gameObject.name}] Battery : Rigidbody manquant !");
    }

    void Start()
    {
        ResetBattery();
    }

    void FixedUpdate()
    {
        Vector3 currentPos = rb != null ? rb.position : transform.position;

        if (skipNextFrameDistance)
        {
            lastPosition = currentPos;
            skipNextFrameDistance = false;
            return;
        }

        Vector3 delta = currentPos - lastPosition;
        delta.y = 0f;
        float distance = delta.magnitude;

        if (distance > 0.0001f)
        {
            totalDistanceTraveled += distance;
            Consume(distance * consumptionPerMeter);
        }

        lastPosition = currentPos;
    }

    public void Consume(float amount)
    {
        if (amount <= 0f || IsEmpty) return;

        currentBattery = Mathf.Clamp(currentBattery - amount, 0f, 100f);

        if (!lowBatteryTriggered && currentBattery < lowBatteryThreshold)
        {
            lowBatteryTriggered = true;
            Debug.Log($"[Battery] Batterie faible ({currentBattery:F1} %) !");
            LowBattery?.Invoke();
        }

        if (!depletedTriggered && IsEmpty)
        {
            depletedTriggered = true;
            Debug.LogWarning("[Battery] Batterie épuisée (0 %) !");
            BatteryDepleted?.Invoke();
        }
    }

    public void Recharge(float dt)
    {
        if (dt <= 0f || IsFull) return;

        currentBattery = Mathf.Clamp(currentBattery + chargeRatePerSecond * dt, 0f, 100f);

        if (currentBattery >= lowBatteryThreshold)
            lowBatteryTriggered = false;

        if (currentBattery > 0.01f)
            depletedTriggered = false;
    }

    public void ResetBattery(float initialPercent = 100f)
    {
        currentBattery = Mathf.Clamp(initialPercent, 0f, 100f);
        totalDistanceTraveled = 0f;
        lowBatteryTriggered = currentBattery < lowBatteryThreshold;
        depletedTriggered = IsEmpty;
        NotifyTeleport();
    }

    public void NotifyTeleport()
    {
        lastPosition = rb != null ? rb.position : transform.position;
        skipNextFrameDistance = true;
    }
}
