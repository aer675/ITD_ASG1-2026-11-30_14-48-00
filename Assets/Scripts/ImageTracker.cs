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

    private Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();
    private GameObject firstSpawnedPrefab;
    private bool loggedFallbackWarning = false;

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
            instance.SetActive(false);

            spawnedPrefabs[prefab.name] = instance;

            if (firstSpawnedPrefab == null)
            {
                firstSpawnedPrefab = instance;
            }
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
            }

            FindFirstObjectByType<BrewingManager>()?.OnReceiptScanned();
        }
        // Intentionally leave spawnedObj active during Limited tracking so taps do not flicker out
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