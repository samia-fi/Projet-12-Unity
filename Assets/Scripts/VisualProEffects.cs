using System.Collections.Generic;
using UnityEngine;

public class VisualProEffects : MonoBehaviour
{
    [Header("References")]
    public CleaningController controller;
    public RobotSensors sensors;
    public Battery battery;
    public Transform chargingStation;
    public Camera mainCamera;

    [Header("Options Pro")]
    public bool droneCameraMode = false;
    public bool showSensorLasers = true;
    public bool enableSoundEffects = true;

    private TrailRenderer trail;
    private Light stationLight;
    private Renderer stationRenderer;
    private LineRenderer dockRing;

    private Vector3 defaultCamPos;
    private Quaternion defaultCamRot;
    private float defaultNearClip = 0.3f;
    private bool camSaved;
    private Vector3 lastTrailPos;

    private readonly List<LineRenderer> sensorLines = new List<LineRenderer>();
    private Material unlitMat;

    private AudioSource vacuumSource;
    private AudioSource alertSource;
    private AudioClip lowBeepClip;
    private AudioClip fullBeepClip;
    private bool lowAlertPlayed;
    private bool fullAlertPlayed;

    void Start()
    {
        if (controller == null) controller = GetComponent<CleaningController>();
        if (sensors == null) sensors = GetComponent<RobotSensors>();
        if (battery == null) battery = GetComponent<Battery>();
        if (mainCamera == null) mainCamera = Camera.main;

        if (mainCamera != null && !camSaved)
        {
            defaultCamPos = mainCamera.transform.position;
            defaultCamRot = mainCamera.transform.rotation;
            defaultNearClip = mainCamera.nearClipPlane;
            camSaved = true;
        }

        if (chargingStation == null)
        {
            GameObject st = GameObject.Find("ChargingStation");
            if (st != null) chargingStation = st.transform;
        }

        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh != null) unlitMat = new Material(sh);

        SetupTrail();
        SetupStationVisuals();
        SetupSensorLasers();
        SetupAudio();

        lastTrailPos = transform.position;
    }

    void SetupTrail()
    {
        trail = GetComponent<TrailRenderer>();
        if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();

        trail.time = 40f;
        trail.startWidth = 0.045f;
        trail.endWidth = 0.01f;
        trail.minVertexDistance = 0.08f;

        if (unlitMat != null)
        {
            Material tMat = new Material(unlitMat);
            tMat.color = new Color(0.0f, 0.85f, 1f, 0.7f);
            trail.material = tMat;
        }

        trail.startColor = new Color(0.0f, 0.85f, 1f, 0.7f);
        trail.endColor = new Color(0.0f, 0.85f, 1f, 0.05f);
        trail.Clear();
    }

    void SetupStationVisuals()
    {
        if (chargingStation == null) return;

        stationRenderer = chargingStation.GetComponentInChildren<Renderer>();

        GameObject lightObj = new GameObject("StationLED");
        lightObj.transform.SetParent(chargingStation, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);

        stationLight = lightObj.AddComponent<Light>();
        stationLight.type = LightType.Point;
        stationLight.range = 0.45f;
        stationLight.intensity = 0.6f;
        stationLight.color = Color.green;

        GameObject ringObj = new GameObject("DockRing");
        ringObj.transform.SetParent(chargingStation, false);
        ringObj.transform.localPosition = new Vector3(0f, 0.02f, 0f);

        dockRing = ringObj.AddComponent<LineRenderer>();
        dockRing.useWorldSpace = false;
        dockRing.loop = true;
        dockRing.startWidth = 0.018f;
        dockRing.endWidth = 0.018f;
        if (unlitMat != null)
        {
            Material rMat = new Material(unlitMat);
            rMat.color = Color.green;
            dockRing.material = rMat;
        }

        int segments = 36;
        dockRing.positionCount = segments;
        float radius = 0.26f;
        for (int i = 0; segments > i; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            dockRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
    }

    void SetupSensorLasers()
    {
        sensorLines.Clear();

        for (int i = 0; 5 > i; i++)
        {
            GameObject lrObj = new GameObject("SensorLaser_" + i);
            lrObj.transform.SetParent(transform, false);
            LineRenderer lr = lrObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.016f;
            lr.endWidth = 0.008f;
            if (unlitMat != null)
            {
                Material lMat = new Material(unlitMat);
                lMat.color = Color.green;
                lr.material = lMat;
            }
            sensorLines.Add(lr);
        }
    }

    void SetupAudio()
    {
        vacuumSource = gameObject.AddComponent<AudioSource>();
        vacuumSource.loop = true;
        vacuumSource.spatialBlend = 0f;
        vacuumSource.volume = 0.14f;
        vacuumSource.clip = CreateSoftVacuumClip(2.0f);

        alertSource = gameObject.AddComponent<AudioSource>();
        alertSource.loop = false;
        alertSource.spatialBlend = 0f;
        alertSource.volume = 0.35f;

        lowBeepClip = CreateSmoothChime(520f, 420f, 0.25f);
        fullBeepClip = CreateSmoothChime(660f, 880f, 0.28f);
    }

    AudioClip CreateSoftVacuumClip(float duration)
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        List<float> raw = new List<float>(samples);
        System.Random rng = new System.Random(12345);

        float filtered = 0f;
        float alpha = 0.035f;
        for (int i = 0; samples > i; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            filtered += alpha * (white - filtered);
            raw.Add(filtered);
        }

        int fadeSamples = sampleRate / 10;
        List<float> finalData = new List<float>(samples);
        for (int i = 0; samples > i; i++)
        {
            float s = raw[i];
            if (fadeSamples > i)
            {
                float t = (float)i / fadeSamples;
                s = Mathf.Lerp(raw[samples - fadeSamples + i], raw[i], t);
            }
            finalData.Add(s * 0.85f);
        }

        AudioClip clip = AudioClip.Create("SoftVacuum", samples, 1, sampleRate, false);
        clip.SetData(finalData.ToArray(), 0);
        return clip;
    }

    AudioClip CreateSmoothChime(float freqStart, float freqEnd, float duration)
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        List<float> data = new List<float>(samples);
        float phase = 0f;

        for (int i = 0; samples > i; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(freqStart, freqEnd, t);
            float env = Mathf.Sin(Mathf.PI * t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            data.Add(Mathf.Sin(phase) * env * 0.4f);
        }

        AudioClip clip = AudioClip.Create("SmoothChime", samples, 1, sampleRate, false);
        clip.SetData(data.ToArray(), 0);
        return clip;
    }

    void Update()
    {
        if (trail != null && Vector3.Distance(transform.position, lastTrailPos) > 0.6f)
            trail.Clear();
        lastTrailPos = transform.position;

        if (controller != null && stationLight != null)
        {
            Color targetColor = Color.green;
            float pulse = 1f;

            if (controller.currentState == CleaningController.RobotState.Returning)
            {
                targetColor = new Color(1f, 0.45f, 0f);
                pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
            }
            else if (controller.currentState == CleaningController.RobotState.Charging)
            {
                targetColor = Color.cyan;
                pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            }

            stationLight.color = targetColor;
            stationLight.intensity = 0.4f + pulse * 0.4f;

            if (stationRenderer != null && stationRenderer.material != null)
                stationRenderer.material.color = targetColor;

            if (dockRing != null)
            {
                dockRing.startColor = targetColor;
                dockRing.endColor = targetColor;
                if (dockRing.material != null) dockRing.material.color = targetColor;
            }
        }

        UpdateSensorLasers();
        UpdateAudio();
    }

    void UpdateSensorLasers()
    {
        if (sensorLines.Count == 0 || sensors == null) return;

        for (int i = 0; sensorLines.Count > i; i++)
            sensorLines[i].enabled = showSensorLasers;

        if (!showSensorLasers) return;

        Vector3 origin = transform.position + Vector3.up * 0.14f;
        float frontDist = 0.40f;

        DrawLaser(0, origin, transform.forward * frontDist, sensors.obstacleFront);
        DrawLaser(1, origin, Quaternion.Euler(0, -32f, 0) * transform.forward * frontDist, sensors.obstacleLeft);
        DrawLaser(2, origin, Quaternion.Euler(0, 32f, 0) * transform.forward * frontDist, sensors.obstacleRight);

        Vector3 cliffOriginL = origin + transform.forward * 0.18f - transform.right * 0.11f;
        Vector3 cliffOriginR = origin + transform.forward * 0.18f + transform.right * 0.11f;
        DrawLaser(3, cliffOriginL, Vector3.down * 0.26f, sensors.cliffLeft);
        DrawLaser(4, cliffOriginR, Vector3.down * 0.26f, sensors.cliffRight);
    }
void DrawLaser(int idx, Vector3 start, Vector3 dir, bool alert)
{
LineRenderer lr = sensorLines[idx];
lr.SetPosition(0, start);
lr.SetPosition(1, start + dir);
Color c = alert ? Color.red : Color.green;
lr.startColor = c;
lr.endColor = c;
if (lr.material != null) lr.material.color = c;
}
void UpdateAudio()
{
if (!enableSoundEffects || controller == null || battery == null)
{
if (vacuumSource != null && vacuumSource.isPlaying) vacuumSource.Stop();
return;
}
bool isCleaning = controller.running && controller.currentState == CleaningController.RobotState.Cleaning;
if (vacuumSource != null)
{
if (isCleaning && !vacuumSource.isPlaying) vacuumSource.Play();
else if (!isCleaning && vacuumSource.isPlaying) vacuumSource.Stop();
}
if (alertSource != null)
{
if (battery.IsLow && !lowAlertPlayed)
{
lowAlertPlayed = true;
fullAlertPlayed = false;
alertSource.PlayOneShot(lowBeepClip);
}
else if (battery.IsFull && !fullAlertPlayed && controller.currentState == CleaningController.RobotState.Resuming)
{
fullAlertPlayed = true;
lowAlertPlayed = false;
alertSource.PlayOneShot(fullBeepClip);
}
else if (!battery.IsLow)
{
lowAlertPlayed = false;
}
}
}
    void LateUpdate()
    {
        if (mainCamera == null || !camSaved) return;

        if (!droneCameraMode)
        {
            mainCamera.nearClipPlane = defaultNearClip;
            return;
        }

        // Angle exact façon jeu de nettoyage (plongée derrière le robot)
        mainCamera.nearClipPlane = 0.05f;
        Vector3 pivot = transform.position + Vector3.up * 0.20f;
        Vector3 desiredOffset = -transform.forward * 1.05f + Vector3.up * 0.85f;
        float dist = desiredOffset.magnitude;

        if (Physics.SphereCast(pivot, 0.10f, desiredOffset.normalized, out RaycastHit hit, dist))
        {
            dist = Mathf.Max(0.25f, hit.distance - 0.08f);
        }

        Vector3 targetPos = pivot + desiredOffset.normalized * dist;
        mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, targetPos, Time.unscaledDeltaTime * 8f);
        mainCamera.transform.LookAt(transform.position + transform.forward * 0.25f);
    }

void OnGUI()
{
float totalW = 310f;
float startX = (Screen.width - totalW) * 0.5f;
GUILayout.BeginArea(new Rect(startX, 10f, totalW, 28f));
GUILayout.BeginHorizontal();
if (GUILayout.Button(droneCameraMode ? "Cam : Plafond" : "Cam : Drone", GUILayout.Height(24)))
{
droneCameraMode = !droneCameraMode;
if (!droneCameraMode && mainCamera != null && camSaved)
{
mainCamera.nearClipPlane = defaultNearClip;
mainCamera.transform.SetPositionAndRotation(defaultCamPos, defaultCamRot);
}
}
if (GUILayout.Button(showSensorLasers ? "Lasers : ON" : "Lasers : OFF", GUILayout.Height(24)))
showSensorLasers = !showSensorLasers;
if (GUILayout.Button(enableSoundEffects ? "Son : ON" : "Son : OFF", GUILayout.Height(24)))
enableSoundEffects = !enableSoundEffects;
GUILayout.EndHorizontal();
GUILayout.EndArea();
}
}