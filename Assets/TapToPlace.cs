using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// This script requires an ARRaycastManager component on the same GameObject.
[RequireComponent(typeof(ARRaycastManager))]
public class TapToPlace : MonoBehaviour
{
    // The prefab to be instantiated when a plane is tapped.
    public GameObject objectToPlace;

    // A reference to the AR Raycast Manager.
    private ARRaycastManager arRaycastManager;

    // A list to store raycast hits.
    private static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    // A reference to the instantiated object.
    private GameObject spawnedObject;

    void Awake()
    {
        // Get the ARRaycastManager component.
        arRaycastManager = GetComponent<ARRaycastManager>();
    }

    void Update()
    {
        // Check for any screen touches.
        if (Input.touchCount > 0)
        {
            // Get the first touch.
            Touch touch = Input.GetTouch(0);

            // Only act on the beginning phase of a touch.
            if (touch.phase == TouchPhase.Began)
            {
                // Perform a raycast from the touch position against detected planes.
                if (arRaycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
                {
                    // Get the pose (position and rotation) of the first hit.
                    Pose hitPose = hits[0].pose;

                    // If an object hasn't been spawned yet...
                    if (spawnedObject == null)
                    {
                        // ...instantiate the prefab at the hit position and rotation.
                        spawnedObject = Instantiate(objectToPlace, hitPose.position, hitPose.rotation);
                        this.enabled = false; 
                    }
                    else
                    {
                        // ...if an object already exists, move it to the new tap position.
                        spawnedObject.transform.position = hitPose.position;
                        spawnedObject.transform.rotation = hitPose.rotation;
                    }
                }
            }
        }
    }
}
