using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

[RequireComponent(typeof(RobotMovement))]
[RequireComponent(typeof(RobotSensors))]
[DefaultExecutionOrder(-50)]
public class CleaningController : MonoBehaviour
{
    public enum StrategyType
    {
        RandomBounce,
        Spiral,
        WallFollow,
        Rows,
        SmartCleaning
    }

    public enum RobotState
    {
        Idle,
        Cleaning,
        Returning,
        Charging,
        Resuming
    }

    [Serializable]
    public struct TrialResult
    {
        public string strategie;
        public int graine;
        public float couverture;
        public float temps;
        public float batterie;
    }

    [Header("Cleaning Strategy")]
    public StrategyType selectedStrategy;
    public bool running;

    [Header("Coverage & Energy")]
    public CoverageGrid coverageGrid;
    public Battery battery;
    public DockReturn dockReturn;

    [Header("Smart Navigation")]
    public float robotRadius = 0.175f;

    [Header("Anti-Stuck Settings")]
    public float stuckDelay = 2.2f;
    public float minimumDisplacement = 0.06f;
    public float reverseDuration = 0.7f;
    public float recoveryTurnDuration = 1.4f;

    [Header("Anti-Stagnation Settings")]
    public bool antiStagnationEnabled = true;
    public float stagnationDelay = 5f;
    public float explorationDuration = 6f;

    [Header("Random Seed")]
    public int randomSeed = 42;

    [Header("Experiment Protocol (20 Essais)")]
    public List<int> experimentSeeds = new List<int> { 1, 2, 3, 4, 5 };
    public float trialDurationSimulated = 600f;
    public float experimentTimeScale = 5f;
    public float quickTestDuration = 15f;

    [Header("Status")]
    public RobotState currentState = RobotState.Idle;
    public bool recovering;
    public bool exploring;
    public int recoveryCount;
    public int stagnationCount;

    private RobotMovement movement;
    private RobotSensors sensors;

    private ICleaningStrategy strategy;
    private SmartCleaning smart;
    private RandomBounce explorer;

    private StrategyType activeStrategy;
    private Vector3 lastPosition;

    private float stuckTimer;
    private float stagnationTimer;
    private float recoveryTimer;
    private float explorationTimer;
    private float recoveryDirection;

    private int recoveryPhase;
    private int lastCleanedCells;

    private bool resumeExploration;
    private bool lowBatteryHandled;
    private Vector2 scrollPosition;

    private bool expRunning;
    private bool expIsSmart;
    private int expTrialIndex;
    private int expTotalTrials;
    private float expElapsedSimTime;
    private float expTargetDuration;
    private float expSavedTimeScale = 1f;
    private bool expSavedAntiStagnation;
    private bool expWaitingForGrid;
    private string expLastCsvPath = "";
    private Vector3 expInitPos;
    private Quaternion expInitRot;
    private bool expInitCaptured;
    private readonly List<TrialResult> expResults = new List<TrialResult>();
    private readonly List<(StrategyType strat, int seed)> expQueue = new List<(StrategyType, int)>();

    private static readonly List<StrategyType> OfficialStrategies = new List<StrategyType>
    {
        StrategyType.RandomBounce,
        StrategyType.Spiral,
        StrategyType.WallFollow,
        StrategyType.Rows
    };

    private static readonly List<string> StrategyLabels = new List<string>
    {
        "Random Bounce",
        "Spiral",
        "Wall Follow",
        "Rows",
        "Smart Cleaning A*"
    };

    void Awake()
    {
        movement = GetComponent<RobotMovement>();
        sensors = GetComponent<RobotSensors>();

        if (coverageGrid == null)
            coverageGrid = FindFirstObjectByType<CoverageGrid>();

        if (battery == null)
            battery = GetComponent<Battery>();

        if (dockReturn == null)
            dockReturn = GetComponent<DockReturn>();
    }

    void Start()
    {
        running = false;
        currentState = RobotState.Idle;
        movement.SetManualControl(true);
        lastPosition = transform.position;
        CaptureInitialPose();
    }

    void CaptureInitialPose()
    {
        if (!expInitCaptured)
        {
            expInitPos = transform.position;
            expInitRot = transform.rotation;
            expInitCaptured = true;
        }
    }

    public void StartCleaning()
    {
        StopCleaning();

        UnityEngine.Random.InitState(randomSeed);

        activeStrategy = selectedStrategy;
        smart = null;

        switch (activeStrategy)
        {
            case StrategyType.RandomBounce:
                strategy = new RandomBounce();
                break;
            case StrategyType.Spiral:
                strategy = new Spiral();
                break;
            case StrategyType.WallFollow:
                strategy = new WallFollow();
                break;
            case StrategyType.Rows:
                strategy = new Rows();
                break;
            case StrategyType.SmartCleaning:
                if (coverageGrid == null)
                {
                    Debug.LogError("CoverageGrid manquant");
                    return;
                }
                smart = new SmartCleaning(coverageGrid, transform, robotRadius);
                strategy = smart;
                break;
        }

        strategy.Reset();

        explorer = new RandomBounce();
        explorer.Reset();

        if (dockReturn != null)
            dockReturn.ResetDockState();

        movement.cliffProtection = true;
        movement.obstacleProtection = true;
        movement.SetManualControl(false);

        running = true;
        currentState = RobotState.Cleaning;
        lowBatteryHandled = false;
        recoveryCount = 0;
        stagnationCount = 0;

        ResetTimers();
    }

    void ResetTimers()
    {
        stuckTimer = 0f;
        stagnationTimer = 0f;
        lastPosition = transform.position;
        lastCleanedCells = coverageGrid != null ? coverageGrid.CleanedCells : 0;
    }

    public void StopCleaning()
    {
        running = false;
        recovering = false;
        exploring = false;
        resumeExploration = false;
        currentState = RobotState.Idle;

        recoveryPhase = 0;
        recoveryTimer = 0f;
        explorationTimer = 0f;

        ResetTimers();

        if (movement != null)
        {
            movement.SetManualControl(false);
            movement.StopRobot();
        }
    }

    public void ManualMode()
    {
        StopCleaning();
        movement.SetManualControl(true);
    }

    public void ResetRobotPose(Vector3 startPos, Quaternion startRot)
    {
        StopCleaning();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = startPos;
            rb.rotation = startRot;
        }

        transform.SetPositionAndRotation(startPos, startRot);

        if (battery != null)
            battery.ResetBattery(100f);

        if (dockReturn != null)
            dockReturn.ResetDockState();

        lowBatteryHandled = false;
        recoveryCount = 0;
        stagnationCount = 0;
        ResetTimers();
    }

    bool FrontBlocked()
    {
        return sensors.obstacleFront ||
               sensors.bumperTriggered ||
               sensors.cliffLeft ||
               sensors.cliffRight;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (expRunning)
        {
            TickExperiment(dt);
        }

        if (!running || strategy == null)
            return;

        if (battery != null && battery.IsEmpty && currentState != RobotState.Charging)
        {
            Debug.LogWarning("[CleaningController] Arrêt : batterie épuisée (0 %).");
            StopCleaning();
            return;
        }

        if (battery != null && dockReturn != null && battery.IsLow && !lowBatteryHandled &&
            currentState == RobotState.Cleaning)
        {
            lowBatteryHandled = true;
            recovering = false;
            exploring = false;
            currentState = RobotState.Returning;
            dockReturn.BeginReturn();
        }

        if (currentState == RobotState.Returning)
        {
            if (dockReturn.HasArrivedAtDock())
            {
                movement.StopRobot();
                currentState = RobotState.Charging;
                dockReturn.BeginCharging();
                return;
            }

            dockReturn.TickReturn(sensors, dt, out float rMove, out float rTurn);
            movement.SetMovement(rMove, rTurn);
            return;
        }

        if (currentState == RobotState.Charging)
        {
            movement.StopRobot();
            if (battery != null)
            {
                battery.Recharge(dt);
                if (battery.IsFull)
                {
                    currentState = RobotState.Resuming;
                    dockReturn.FinishCharging();
                }
            }
            return;
        }

        if (currentState == RobotState.Resuming)
        {
            lowBatteryHandled = false;
            strategy.Reset();
            if (smart != null)
                smart.Replan();

            ResetTimers();
            currentState = RobotState.Cleaning;
        }

        if (dockReturn != null)
            dockReturn.RecordBreadcrumb();

        if (recovering)
        {
            HandleRecovery(dt);
            return;
        }

        if (smart != null && !coverageGrid.Ready)
        {
            movement.StopRobot();
            ResetTimers();
            return;
        }

        DetectStuck(dt);

        if (recovering)
            return;

if (smart == null && !exploring && antiStagnationEnabled)
{
DetectStagnation(dt);
if (recovering)
return;
}
if (exploring)
{
explorer.Tick(sensors, dt, out float em, out float et);
movement.SetMovement(em, et);
explorationTimer -= dt;
if (explorationTimer <= 0f)
{
exploring = false;
strategy.Reset();
ResetTimers();
}
return;
}
strategy.Tick(sensors, dt, out float move, out float turn);
if (smart != null && smart.Finished)
{
StopCleaning();
Debug.Log("Nettoyage termine");
return;
}
movement.SetMovement(move, turn);
}
public void StartOfficialSeries(bool quickMode)
{
if (expRunning) return;
CaptureInitialPose();
expQueue.Clear();
foreach (var s in OfficialStrategies)
{
foreach (int seed in experimentSeeds)
{
expQueue.Add((s, seed));
}
}
expIsSmart = false;
expTargetDuration = quickMode ? quickTestDuration : trialDurationSimulated;
BeginExperimentSeries();
}
public void StartSmartAStarSeries(bool quickMode)
{
if (expRunning) return;
CaptureInitialPose();
expQueue.Clear();
foreach (int seed in experimentSeeds)
{
expQueue.Add((StrategyType.SmartCleaning, seed));
}
expIsSmart = true;
expTargetDuration = quickMode ? quickTestDuration : trialDurationSimulated;
BeginExperimentSeries();
}
void BeginExperimentSeries()
{
expResults.Clear();
expTrialIndex = 0;
expTotalTrials = expQueue.Count;
expSavedTimeScale = Time.timeScale;
expSavedAntiStagnation = antiStagnationEnabled;
antiStagnationEnabled = false;
Time.timeScale = experimentTimeScale;
expRunning = true;
StartNextTrial();
}
void StartNextTrial()
{
if (expTrialIndex >= expQueue.Count)
{
CompleteExperimentSeries();
return;
}
var (strat, seed) = expQueue[expTrialIndex];
StopCleaning();
ResetRobotPose(expInitPos, expInitRot);
if (coverageGrid != null)
{
if (!coverageGrid.Ready)
coverageGrid.BuildGrid();
else
coverageGrid.ResetCoverage();
}
expElapsedSimTime = 0f;
if (coverageGrid != null && !coverageGrid.Ready)
{
expWaitingForGrid = true;
return;
}
expWaitingForGrid = false;
selectedStrategy = strat;
randomSeed = seed;
StartCleaning();
}
void TickExperiment(float dt)
{
if (expWaitingForGrid)
{
if (coverageGrid != null && coverageGrid.Ready)
{
expWaitingForGrid = false;
var (strat, seed) = expQueue[expTrialIndex];
selectedStrategy = strat;
randomSeed = seed;
StartCleaning();
}
return;
}
expElapsedSimTime += dt;
bool timeReached = expElapsedSimTime >= expTargetDuration;
bool batteryDead = battery != null && battery.IsEmpty;
bool finishedEarly = !running && currentState == RobotState.Idle;
if (timeReached || batteryDead || finishedEarly)
{
TrialResult res = new TrialResult
{
strategie = expQueue[expTrialIndex].strat.ToString(),
graine = expQueue[expTrialIndex].seed,
couverture = coverageGrid != null ? coverageGrid.CoveragePercent : 0f,
temps = Mathf.Min(expElapsedSimTime, expTargetDuration),
batterie = battery != null ? battery.CurrentPercent : 0f
};
expResults.Add(res);
expTrialIndex++;
StartNextTrial();
}
}
void CompleteExperimentSeries()
{
expRunning = false;
StopCleaning();
RestoreExperimentSettings();
ExportExperimentCsv();
}
public void CancelExperimentSeries()
{
if (!expRunning) return;
expRunning = false;
StopCleaning();
RestoreExperimentSettings();
}
void RestoreExperimentSettings()
{
Time.timeScale = expSavedTimeScale > 0f ? expSavedTimeScale : 1f;
antiStagnationEnabled = expSavedAntiStagnation;
}
public void ExportExperimentCsv()
{
if (expResults.Count == 0) return;
string fileName = expIsSmart ? "results_smart_astar.csv" : "results.csv";
string fullPath = Path.Combine(Application.persistentDataPath, fileName);
StringBuilder sb = new StringBuilder();
sb.AppendLine("strategie,graine,couverture,temps,batterie");
foreach (TrialResult r in expResults)
{
sb.AppendLine(string.Format(
CultureInfo.InvariantCulture,
"{0},{1},{2:F2},{3:F2},{4:F2}",
r.strategie, r.graine, r.couverture, r.temps, r.batterie
));
}
File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);
expLastCsvPath = fullPath;
Debug.Log($"[Experiment] CSV exporté ({expResults.Count} lignes) : {fullPath}");
}
void DetectStuck(float dt)
{
Vector3 displacement = transform.position - lastPosition;
displacement.y = 0f;
if (displacement.magnitude >= minimumDisplacement)
{
stuckTimer = 0f;
lastPosition = transform.position;
return;
}
if (smart != null && !movement.isMoving && !FrontBlocked())
{
stuckTimer = 0f;
return;
}
stuckTimer += dt;
if (stuckTimer >= stuckDelay)
BeginRecovery(false);
}
void DetectStagnation(float dt)
{
if (coverageGrid == null || !coverageGrid.Ready)
return;
if (coverageGrid.CleanedCells != lastCleanedCells)
{
lastCleanedCells = coverageGrid.CleanedCells;
stagnationTimer = 0f;
return;
}
stagnationTimer += dt;
if (stagnationTimer >= stagnationDelay)
{
stagnationCount++;
BeginRecovery(true);
}
}
void BeginRecovery(bool stagnation)
{
resumeExploration = smart == null && (stagnation || exploring);
exploring = false;
recovering = true;
recoveryCount++;
recoveryPhase = 0;
recoveryTimer = reverseDuration;
if (sensors.obstacleLeft && !sensors.obstacleRight)
recoveryDirection = 1f;
else if (sensors.obstacleRight && !sensors.obstacleLeft)
recoveryDirection = -1f;
else
recoveryDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
movement.StopRobot();
}
void HandleRecovery(float dt)
{
recoveryTimer -= dt;
if (recoveryPhase == 0)
{
movement.SetMovement(-0.7f, 0f);
if (recoveryTimer <= 0f)
{
recoveryPhase = 1;
recoveryTimer = recoveryTurnDuration * UnityEngine.Random.Range(0.7f, 1.3f);
movement.StopRobot();
}
return;
}
if (recoveryPhase == 1)
{
movement.SetMovement(0f, recoveryDirection);
if (recoveryTimer <= 0f)
{
recoveryPhase = 2;
recoveryTimer = 1.5f;
movement.StopRobot();
}
return;
}
if (recoveryPhase == 2)
{
if (FrontBlocked())
movement.SetMovement(0f, recoveryDirection);
else
movement.SetMovement(1f, 0f);
if (recoveryTimer <= 0f)
FinishRecovery();
}
}
void FinishRecovery()
{
movement.StopRobot();
recovering = false;
recoveryPhase = 0;
ResetTimers();
if (smart != null)
smart.Replan();
else if (resumeExploration && antiStagnationEnabled)
{
exploring = true;
explorationTimer = explorationDuration;
explorer.Reset();
}
else
strategy.Reset();
resumeExploration = false;
}
void OnDisable()
{
if (expRunning)
{
expRunning = false;
RestoreExperimentSettings();
}
if (movement != null)
StopCleaning();
}
void OnGUI()
{
if (movement == null)
return;
float width = 285f;
float height = Screen.height - 20f;
GUILayout.BeginArea(
new Rect(Screen.width - width - 10f, 10f, width, height),
GUI.skin.box
);
scrollPosition = GUILayout.BeginScrollView(scrollPosition);
GUILayout.Label("ROBOT CLEANER - STRATEGIES");
GUILayout.Space(4);
selectedStrategy = (StrategyType)GUILayout.SelectionGrid(
(int)selectedStrategy,
StrategyLabels.ToArray(),
2
);
GUILayout.Space(4);
antiStagnationEnabled = GUILayout.Toggle(antiStagnationEnabled, "Anti-Stagnation");
GUILayout.Space(4);
if (GUILayout.Button("Demarrer le nettoyage", GUILayout.Height(28)))
StartCleaning();
GUILayout.BeginHorizontal();
if (GUILayout.Button("Arreter", GUILayout.Height(25)))
StopCleaning();
if (GUILayout.Button("Mode manuel", GUILayout.Height(25)))
ManualMode();
GUILayout.EndHorizontal();
GUILayout.Space(6);
string state =
currentState == RobotState.Returning ? "Retour station" :
currentState == RobotState.Charging ? "En charge (100%)" :
recovering ? "Anti-Stuck actif" :
exploring ? "Exploration active" :
running ? "Nettoyage autonome" :
movement.manualControl ? "Mode manuel" : "Arret";
GUILayout.Label("Etat : " + state);
GUILayout.Label("Strategie : " + (running ? activeStrategy : selectedStrategy));
if (smart != null)
GUILayout.Label("Navigation : " + smart.Status);
GUILayout.Label("Securite : " + (movement.safetyStop ? "Obstacle / Vide" : "OK"));
GUILayout.Label("Recuperations : " + recoveryCount + " | Stagnations : " + stagnationCount);
if (coverageGrid != null)
GUILayout.Label("Couverture : " + coverageGrid.CoveragePercent.ToString("F2") + " %");
if (battery != null)
{
Color prevColor = GUI.color;
if (battery.IsLow)
GUI.color = Color.red;
GUILayout.Label(
"Batterie : " + battery.CurrentPercent.ToString("F1") + " %" +
(battery.IsLow ? " (FAIBLE)" : "")
);
GUI.color = prevColor;
}
GUILayout.Space(10);
GUILayout.Label("--- EXPERIENCES (20 ESSAIS) ---");
if (!expRunning)
{
GUILayout.BeginHorizontal();
if (GUILayout.Button("20 essais (600s)", GUILayout.Height(25)))
StartOfficialSeries(false);
if (GUILayout.Button("Test (15s)", GUILayout.Height(25)))
StartOfficialSeries(true);
GUILayout.EndHorizontal();
if (GUILayout.Button("Serie Smart A* (5 graines)", GUILayout.Height(24)))
StartSmartAStarSeries(false);
}
else
{
var current = expQueue[Mathf.Clamp(expTrialIndex, 0, expQueue.Count - 1)];
GUILayout.Label($"Essai {expTrialIndex + 1}/{expTotalTrials} : {current.strat} (S{current.seed})");
GUILayout.Label($"Temps : {expElapsedSimTime:F0}/{expTargetDuration:F0} s (x{Time.timeScale:F0})");
if (GUILayout.Button("Arreter la serie", GUILayout.Height(24)))
CancelExperimentSeries();
}
if (!string.IsNullOrEmpty(expLastCsvPath))
{
if (GUILayout.Button("Ouvrir dossier CSV", GUILayout.Height(24)))
Application.OpenURL("file:///" + Application.persistentDataPath);
}
if (expResults.Count > 0)
{
foreach (var g in expResults.GroupBy(r => r.strategie))
{
float avgCov = g.Average(x => x.couverture);
float stdCov = Mathf.Sqrt(g.Average(x => Mathf.Pow(x.couverture - avgCov, 2f)));
GUILayout.Label($"{g.Key} : {avgCov:F2}% (±{stdCov:F2}%)");
}
}
GUILayout.EndScrollView();
GUILayout.EndArea();
}
}