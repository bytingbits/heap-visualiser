using UnityEngine;
using UnityEngine.SceneManagement; // Needed if you want to add a restart button later

public class AppManager : MonoBehaviour
{
    public GameObject homeScreenCanvas;
    public TapToPlaceOnscreen tapToPlaceScript; // Use your placement script's class name
    public HeapTutorController heapVisualizerInstance;

    private HeapTutorController.OperationMode currentMode;

    void Start()
    {
        // Start on the home screen
        homeScreenCanvas.SetActive(true);
        tapToPlaceScript.enabled = false;
        if(heapVisualizerInstance) heapVisualizerInstance.gameObject.SetActive(false);
    }

    // --- Functions called by the Home Screen buttons ---
    public void StartBuildHeapMode()
    {
        currentMode = HeapTutorController.OperationMode.BuildHeap;
        BeginPlacement();
    }

    public void StartInsertMode()
    {
        currentMode = HeapTutorController.OperationMode.Insert;
        BeginPlacement();
    }

    public void StartDeleteMode()
    {
        currentMode = HeapTutorController.OperationMode.DeleteMax;
        BeginPlacement();
    }

    private void BeginPlacement()
    {
        homeScreenCanvas.SetActive(false);
        tapToPlaceScript.enabled = true;
    }

    // This function is called by the placement script once an object is on the ground
    public void OnVisualizerPlaced(HeapTutorController visualizer)
    {
        heapVisualizerInstance = visualizer;
        heapVisualizerInstance.PrepareForOperation(currentMode);
    }
    
    // This function is called by the Back Button
    public void ReturnToHomeScreen()
    {
        if (heapVisualizerInstance != null)
        {
            Destroy(heapVisualizerInstance.gameObject);
        }
        homeScreenCanvas.SetActive(true);
        // Do not re-enable tapToPlaceScript here, it will be enabled when a mode is chosen.
    }
}