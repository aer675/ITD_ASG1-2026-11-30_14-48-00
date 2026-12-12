using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTracker : MonoBehaviour
{
    [Header("AR Setup")]
    public ARTrackedImageManager trackedImageManager;
    public GameObject[] placeablePrefabs;

    [Header("Safeguards")]
    [Tooltip("Spawns Element 0 if an image name does not match any prefab name.")]
    public bool fallbackToFirstPrefab = true;

    [Tooltip("Locks the spawned station upright (X=0, Z=0) even if the tracked image is tilted or on a wall.")]
    public bool lockUpright = true;

    [Header("Juice")]
    [Tooltip("Station bounces in when the receipt is first detected.")]
    public bool popInOnAppear = true;
    public float popInDuration = 0.35f;

    [Header("Debug (turn OFF before submitting)")]
    [Tooltip("Shows AR / tracking status on screen so you can debug on the phone without adb.")]
    public bool showDebugOverlay = true;

    private Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
    private Dictionary<GameObject, Vector3> baseScales = new Dictionary<GameObject, Vector3>();
    private GameObject firstSpawnedPrefab;
    private GameObject activeStation;
    private string activeImageName;
    private bool loggedFallbackWarning = false;
    private BrewingManager brewingManager;

    // Debug counters
    private int addedEvents, updatedEvents, removedEvents;
    private string lastEvent = "none yet";
    private GUIStyle debugStyle;

    void Awake()
    {
        if (trackedImageManager == null)
        {
            trackedImageManager = GetComponent<ARTrackedImageManager>();
        }
        if (trackedImageManager == null)
        {
            trackedImageManager = FindFirstObjectByType<ARTrackedImageManager>();
        }

        foreach (GameObject prefab in placeablePrefabs)
        {
            if (prefab == null) continue;

            GameObject instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            instance.name = prefab.name;
            baseScales[instance] = instance.transform.localScale;
            instance.SetActive(false);

            spawnedPrefabs[prefab.name] = instance;

            if (firstSpawnedPrefab == null)
            {
                firstSpawnedPrefab = instance;
            }
        }
    }

    void Start()
    {
        brewingManager = FindFirstObjectByType<BrewingManager>();
        RunSetupChecks();
    }

    // Logs the most common reasons image tracking silently does nothing on a phone.
    private void RunSetupChecks()
    {
        if (trackedImageManager == null)
        {
            Debug.LogError("[ImageTracker] No ARTrackedImageManager found. Add one to the XR Origin and assign it.");
            return;
        }

        if (!trackedImageManager.enabled)
        {
            Debug.LogWarning("[ImageTracker] ARTrackedImageManager was disabled. Enabling it.");
            trackedImageManager.enabled = true;
        }

        if (trackedImageManager.referenceLibrary == null)
        {
            Debug.LogError("[ImageTracker] Reference Image Library is NOT assigned on the ARTrackedImageManager (Serialized Library is empty).");
        }
        else if (trackedImageManager.referenceLibrary.count == 0)
        {
            Debug.LogError("[ImageTracker] Reference Image Library is assigned but contains 0 images.");
        }
        else
        {
            Debug.Log($"[ImageTracker] Reference library OK: {trackedImageManager.referenceLibrary.count} image(s).");
        }

        if (placeablePrefabs == null || placeablePrefabs.Length == 0)
        {
            Debug.LogError("[ImageTracker] placeablePrefabs is empty, nothing can be spawned.");
        }
    }

    void OnEnable()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackablesChanged.AddListener(OnTrackablesChanged);
        }
    }

    void OnDisable()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackablesChanged.RemoveListener(OnTrackablesChanged);
        }
    }

    private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
    {
        foreach (ARTrackedImage trackedImage in eventArgs.added)
        {
            addedEvents++;
            lastEvent = $"added '{trackedImage.referenceImage.name}' ({trackedImage.trackingState})";
            Debug.Log($"[ImageTracker] Detected image: '{trackedImage.referenceImage.name}' (GUID: {trackedImage.referenceImage.guid})");
            UpdateTrackedObject(trackedImage);
        }

        foreach (ARTrackedImage trackedImage in eventArgs.updated)
        {
            updatedEvents++;
            UpdateTrackedObject(trackedImage);
        }

        foreach (var removedPair in eventArgs.removed)
        {
            removedEvents++;
            ARTrackedImage trackedImage = removedPair.Value;
            if (trackedImage == null) continue;

            GameObject obj = ResolvePrefab(trackedImage);
            if (obj != null)
            {
                obj.SetActive(false);
                if (activeStation == obj)
                {
                    activeStation = null;
                    activeImageName = null;
                }
            }
        }
    }

    private void UpdateTrackedObject(ARTrackedImage trackedImage)
    {
        if (trackedImage.trackingState != TrackingState.Tracking) return;

        GameObject spawnedObj = ResolvePrefab(trackedImage);
        if (spawnedObj == null) return;

        string imageName = trackedImage.referenceImage.name ?? string.Empty;

        if (brewingManager == null) brewingManager = FindFirstObjectByType<BrewingManager>();
        bool inScanner = brewingManager == null || brewingManager.uiManager == null || brewingManager.uiManager.IsScannerActive();

        // While brewing or viewing result panels for one image, ignore other images
        if (!inScanner && !string.IsNullOrEmpty(activeImageName) &&
            !string.Equals(imageName, activeImageName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        bool startedNewRound = false;
        if (inScanner && brewingManager != null)
        {
            brewingManager.OnReceiptScanned(imageName);
            startedNewRound = brewingManager.uiManager != null && !brewingManager.uiManager.IsScannerActive();
        }

        bool switchedImage = !string.Equals(imageName, activeImageName, StringComparison.OrdinalIgnoreCase);

        if (startedNewRound || activeStation == null)
        {
            if (activeStation != null && activeStation != spawnedObj)
            {
                activeStation.SetActive(false);
            }

            activeStation = spawnedObj;
            activeImageName = imageName;
        }
        else if (switchedImage)
        {
            // Stay locked on the current station during cooldown or when looking at an already-collected image
            return;
        }

        Quaternion targetRotation = lockUpright
            ? Quaternion.Euler(0f, trackedImage.transform.eulerAngles.y, 0f)
            : trackedImage.transform.rotation;

        spawnedObj.transform.SetPositionAndRotation(
            trackedImage.transform.position,
            targetRotation
        );

        bool wasInactive = !spawnedObj.activeSelf;
        if (wasInactive)
        {
            spawnedObj.SetActive(true);
        }

        if (wasInactive || (startedNewRound && switchedImage))
        {
            AudioManager.PlaySfx(SfxType.StationAppear);
            if (popInOnAppear) StartCoroutine(PopIn(spawnedObj));
        }
    }

    // Overshoot ("ease out back") scale-in so the station feels like it pops onto the table.
    private IEnumerator PopIn(GameObject obj)
    {
        Transform t = obj.transform;
        Vector3 target = baseScales.TryGetValue(obj, out Vector3 s) ? s : t.localScale;

        float elapsed = 0f;
        while (elapsed < popInDuration)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / popInDuration);
            float x = k - 1f;
            float ease = 1f + 2.70158f * x * x * x + 1.70158f * x * x;
            t.localScale = target * ease;
            yield return null;
        }
        t.localScale = target;
    }

    private GameObject ResolvePrefab(ARTrackedImage trackedImage)
    {
        string imageName = trackedImage.referenceImage.name ?? string.Empty;

        if (!string.IsNullOrEmpty(imageName) && spawnedPrefabs.TryGetValue(imageName, out GameObject matchedObj))
        {
            return matchedObj;
        }

        if (fallbackToFirstPrefab && firstSpawnedPrefab != null)
        {
            if (!loggedFallbackWarning)
            {
                Debug.LogWarning($"[ImageTracker] Image name '{imageName}' did not match a prefab key. Falling back to '{firstSpawnedPrefab.name}'.");
                loggedFallbackWarning = true;
            }
            return firstSpawnedPrefab;
        }

        return null;
    }

    // On-screen status so you can see what the phone is doing without logcat.
    void OnGUI()
    {
        if (!showDebugOverlay) return;

        if (debugStyle == null)
        {
            debugStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
        }
        debugStyle.fontSize = Mathf.Max(18, Screen.height / 55);

        var sb = new StringBuilder();
        sb.AppendLine($"AR session: {ARSession.state}");

        if (trackedImageManager == null)
        {
            sb.AppendLine("NO ARTrackedImageManager!");
        }
        else
        {
            var lib = trackedImageManager.referenceLibrary;
            sb.AppendLine($"Manager enabled: {trackedImageManager.enabled}");
            sb.AppendLine($"Library images: {(lib == null ? "NULL (not assigned)" : lib.count.ToString())}");
            sb.AppendLine($"Subsystem running: {(trackedImageManager.subsystem != null && trackedImageManager.subsystem.running)}");
            sb.AppendLine($"Tracked now: {trackedImageManager.trackables.count}");
            foreach (ARTrackedImage img in trackedImageManager.trackables)
            {
                sb.AppendLine($" - {img.referenceImage.name}: {img.trackingState}");
            }
        }

        sb.AppendLine($"Events added/updated/removed: {addedEvents}/{updatedEvents}/{removedEvents}");
        sb.AppendLine($"Last: {lastEvent}");
        sb.AppendLine($"Active station: {(activeStation != null ? activeStation.name : "none")}");

        float w = Screen.width * 0.6f;
        GUI.Box(new Rect(10, 10, w, Screen.height * 0.3f), sb.ToString(), debugStyle);
    }
}