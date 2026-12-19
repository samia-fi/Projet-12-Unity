
using UnityEngine;

public class CoverageUI : MonoBehaviour
{
    public CoverageGrid coverageGrid;
    public RobotMovement robotMovement;

    void OnGUI()
    {
        if (coverageGrid == null) return;

        GUI.Box(new Rect(15, 15, 310, 210),
            "ROBOT CLEANER - COUVERTURE");

        GUILayout.BeginArea(new Rect(30, 45, 280, 175));

        GUILayout.Label("Couverture : " +
            coverageGrid.CoveragePercent.ToString("F2") + " %");

        GUILayout.Label("Cellules nettoyees : " +
            coverageGrid.CleanedCells + " / " +
            coverageGrid.TotalCells);

        GUILayout.Label("Surface nettoyee : " +
            coverageGrid.CleanedArea.ToString("F2") + " m2");

        GUILayout.Label("Surface totale : " +
            coverageGrid.TotalArea.ToString("F2") + " m2");

        if (robotMovement != null)
        {
            GUILayout.Label(robotMovement.safetyStop
                ? "Securite : STOP"
                : "Securite : OK");
        }

        if (GUILayout.Button("Reinitialiser la couverture"))
            coverageGrid.ResetCoverage();

        GUILayout.EndArea();
    }
}
