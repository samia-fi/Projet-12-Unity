
using UnityEngine;

public class RobotCleaning : MonoBehaviour
{
    public CoverageGrid coverageGrid;
    public bool cleaningEnabled = true;

    void Awake()
    {
        if (coverageGrid == null)
            Debug.LogError("RobotCleaning : CoverageGrid manquante.");
    }

    void FixedUpdate()
    {
        if (cleaningEnabled && coverageGrid != null)
            coverageGrid.CleanAt(transform.position);
    }
}
