using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTracker : MonoBehaviour
{
    [Header("AR Setup")]
    public ARTrackedImageManager trackedImageManager;
    public GameObject[] placeablePrefabs;

    [Header("Safeguards")]
    [Tooltip("Spawns Element 0 if XR Simulator reports a GUID instead of the Reference Image name.")]
    public bool fallbackToFirstPrefab = true;

    [Tooltip("Locks the spawned station upright (X=0, Z=0) even if the tracked image is tilted or on a wall.")]
    public bool lockUpright = true;

    [Header("Juice")]
    [Tooltip("Station bounces in when the receipt is first detected.")]
    public bool popInOnAppear = true;
    public float popInDuration = 0.35f;

    private Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();
    private Dictionary<GameObject, Vector3> baseScales = new Dictionary<GameObject, Vector3>();
    private GameObject firstSpawnedPrefab;
    private bool loggedFallbackWarning = false;
    private BrewingManager brewingManager;

    void Awake()
    {
        if (trackedImageManager == null)
        {
            trackedImageManager = GetComponent<ARTrackedImageManager>();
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
            Debug.Log($"[ImageTracker] Detected image: '{trackedImage.referenceImage.name}' (GUID: {trackedImage.referenceImage.guid})");
            UpdateTrackedObject(trackedImage);
        }

        foreach (ARTrackedImage trackedImage in eventArgs.updated)
        {
            UpdateTrackedObject(trackedImage);
        }

        foreach (var removedPair in eventArgs.removed)
        {
            ARTrackedImage trackedImage = removedPair.Value;
            if (trackedImage == null) continue;

            GameObject obj = ResolvePrefab(trackedImage);
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
    }

    private void UpdateTrackedObject(ARTrackedImage trackedImage)
    {
        GameObject spawnedObj = ResolvePrefab(trackedImage);
        if (spawnedObj == null) return;

        if (trackedImage.trackingState == TrackingState.Tracking)
        {
            Quaternion targetRotation = lockUpright
                ? Quaternion.Euler(0f, trackedImage.transform.eulerAngles.y, 0f)
                : trackedImage.transform.rotation;

            spawnedObj.transform.SetPositionAndRotation(
                trackedImage.transform.position,
                targetRotation
            );

            if (!spawnedObj.activeSelf)
            {
                spawnedObj.SetActive(true);
                AudioManager.PlaySfx(SfxType.StationAppear);
                if (popInOnAppear) StartCoroutine(PopIn(spawnedObj));
            }

            // BrewingManager enforces the scan cooldown and only reacts while the scanner HUD is showing.
            if (brewingManager == null) brewingManager = FindFirstObjectByType<BrewingManager>();
            if (brewingManager != null) brewingManager.OnReceiptScanned();
        }
        // Intentionally leave spawnedObj active during Limited tracking so taps do not flicker out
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
}
