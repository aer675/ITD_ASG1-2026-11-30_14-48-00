using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTracker : MonoBehaviour
{
[Header("AR Setup (Matches Lesson 2)")]
public ARTrackedImageManager trackedImageManager;
public GameObject[] placeablePrefabs;

private Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();

void Awake()
{
    if (trackedImageManager ==s null)
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
    }

    // Pre-instantiate prefabs as hidden so they appear instantly on scan
    foreach (GameObject prefab in placeablePrefabs)
    {
        if (prefab == null) continue;
        GameObject instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        instance.name = prefab.name;
        instance.SetActive(false);
        spawnedPrefabs[prefab.name] = instance;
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
        UpdateTrackedObject(trackedImage);
    }

    foreach (ARTrackedImage trackedImage in eventArgs.updated)
    {
        UpdateTrackedObject(trackedImage);
    }

    foreach (var removedPair in eventArgs.removed)
    {
        ARTrackedImage trackedImage = removedPair.Value;
        if (trackedImage != null && spawnedPrefabs.TryGetValue(trackedImage.referenceImage.name, out GameObject obj))
        {
            obj.SetActive(false);
        }
    }
}

private void UpdateTrackedObject(ARTrackedImage trackedImage)
{
    string imageName = trackedImage.referenceImage.name;

    if (!spawnedPrefabs.TryGetValue(imageName, out GameObject spawnedObj))
    {
        return;
    }

    if (trackedImage.trackingState == TrackingState.Tracking)
    {
        spawnedObj.transform.SetPositionAndRotation(trackedImage.transform.position, trackedImage.transform.rotation);
        spawnedObj.SetActive(true);

        // Start a mystery recipe session if the player is on the Scanner HUD
        FindFirstObjectByType<BrewingManager>()?.OnReceiptScanned();
    }
    else
    {
        spawnedObj.SetActive(false);
    }
}
}