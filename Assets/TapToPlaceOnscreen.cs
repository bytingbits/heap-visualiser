using UnityEngine;
using System.Collections.Generic;
// Add other AR-specific using statements if you're using the plane-based version

public class TapToPlaceOnscreen : MonoBehaviour
{
    public GameObject objectToPlace;
    public Camera arCamera;
    public float distanceFromCamera = 1.0f;
    private GameObject spawnedObject;
    public AppManager appManager;

    void Start()
    {
        if (appManager == null) appManager = FindObjectOfType<AppManager>();
        if (arCamera == null) arCamera = Camera.main;
    }

    void Update()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                Vector3 touchPosition = touch.position;
                touchPosition.z = distanceFromCamera;
                Vector3 worldPosition = arCamera.ScreenToWorldPoint(touchPosition);
                
                if (spawnedObject == null)
                {
                    spawnedObject = Instantiate(objectToPlace, worldPosition, Quaternion.identity);
                    appManager.OnVisualizerPlaced(spawnedObject.GetComponent<HeapTutorController>());
                    this.enabled = false; 
                }
            }
        }
    }
}