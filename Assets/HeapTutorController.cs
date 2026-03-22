using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;

public enum HeapAction { Compare, Swap, Highlight, Log, AddNode, RemoveNode }

[System.Serializable]
public struct HeapStep
{
    public HeapAction Action;
    public int index1;
    public int index2;
    public string logMessage;
    public int value; // Used for AddNode action
}

public class HeapTutorController : MonoBehaviour
{
    public enum OperationMode { BuildHeap, Insert, DeleteMax }

    [Header("Asset Prefabs")]
    public GameObject treeNodePrefab;
    public GameObject arrayElementPrefab;
    public GameObject edgePrefab;

    [Header("UI References")]
    public GameObject visualizationUIGroup;
    public Transform arrayContainer;
    public TextMeshProUGUI logText;
    public UnityEngine.UI.Button playPauseButton;
    public UnityEngine.UI.Button nextButton;
    public UnityEngine.UI.Button prevButton;

    [Header("Scene References")]
    public Transform treeContainer;

    [Header("Settings")]
    public Color defaultColor = Color.white;
    public Color compareColor = Color.yellow;
    public Color swapColor = Color.green;
    public float animationSpeed = 1.0f;

    private int[] initialNumbers = { 4, 10, 3, 5, 1, 8, 7 };
    private List<HeapStep> animationSteps = new List<HeapStep>();
    private Dictionary<int, GameObject> treeNodes = new Dictionary<int, GameObject>();
    private List<TextMeshProUGUI> arrayElements = new List<TextMeshProUGUI>();
    private Dictionary<int, Vector3> finalNodePositions;
    private int currentStep = -1;
    private bool isPlaying = false;
    private Coroutine playCoroutine;
    private bool isAnimating = false;
    private OperationMode currentOperationMode;

    public void PrepareForOperation(OperationMode mode)
    {
        currentOperationMode = mode;
        visualizationUIGroup.SetActive(true);
        switch(mode)
        {
            case OperationMode.BuildHeap:
                InitializeAndGenerate(GenerateBuildHeapSteps, initialNumbers);
                break;
            case OperationMode.Insert:
                finalNodePositions = CalculateNodePositions(initialNumbers.Length);
                InitializeAndGenerate(GenerateInsertSteps, null);
                break;
            case OperationMode.DeleteMax:
                // FIX: Create the correctly heapified array FIRST.
                int[] heapifiedArray = (int[])initialNumbers.Clone();
                int n = heapifiedArray.Length;
                for (int i = n / 2 - 1; i >= 0; i--) { Heapify(heapifiedArray, n, i, true); }
                // THEN, initialize the visuals using this CORRECT array.
                InitializeAndGenerate(GenerateDeleteMaxSteps, heapifiedArray);
                break;
        }
    }

    void InitializeAndGenerate(System.Action<int[]> generateStepsFunction, int[] numbersToDisplay)
    {
        ClearAll();
        if (numbersToDisplay != null)
        {
            DisplayInitialArray(numbersToDisplay);
            CreateInitialTree(numbersToDisplay);
            PositionTreeNodes();
            DrawTreeEdges();
        }
        else
        {
            if (logText != null) logText.text = "Preparing Insert operation...";
        }
        generateStepsFunction(numbersToDisplay);
        UpdateUI();
    }
    
    void ClearAll()
    {
        if(arrayContainer != null) foreach(Transform child in arrayContainer) Destroy(child.gameObject);
        ClearAllTreeElements();
        animationSteps.Clear();
        arrayElements.Clear();
        currentStep = -1;
    }

    void DisplayInitialArray(int[] numbersToDisplay)
    {
        for (int i = 0; i < numbersToDisplay.Length; i++)
        {
            GameObject arrayUI = Instantiate(arrayElementPrefab, arrayContainer);
            TextMeshProUGUI text = arrayUI.GetComponentInChildren<TextMeshProUGUI>();
            text.text = numbersToDisplay[i].ToString();
            arrayElements.Add(text);
        }
    }

    void CreateInitialTree(int[] numbersToDisplay)
    {
        for (int i = 0; i < numbersToDisplay.Length; i++)
        {
            GameObject node = Instantiate(treeNodePrefab, treeContainer);
            node.name = $"Node_{i}_{numbersToDisplay[i]}";
            node.GetComponentInChildren<TextMeshPro>().text = numbersToDisplay[i].ToString();
            treeNodes[i] = node;
        }
    }
    
    Dictionary<int, Vector3> CalculateNodePositions(int nodeCount)
    {
        var positions = new Dictionary<int, Vector3>();
        if (nodeCount == 0) return positions;
        
        Queue<int> queue = new Queue<int>();
        queue.Enqueue(0);
        int level = 0;
        float horizontalSpacing = 0.4f;
        float verticalSpacing = 0.4f;
        while(queue.Count > 0)
        {
            int levelSize = queue.Count;
            float levelWidth = (levelSize - 1) * horizontalSpacing;
            float startX = -levelWidth / 2f;
            for(int i = 0; i < levelSize; i++)
            {
                int index = queue.Dequeue();
                float x = startX + i * horizontalSpacing;
                float y = -level * verticalSpacing;
                positions[index] = new Vector3(x, y, 0);
                int leftChild = 2 * index + 1;
                int rightChild = 2 * index + 2;
                if (leftChild < nodeCount) queue.Enqueue(leftChild);
                if (rightChild < nodeCount) queue.Enqueue(rightChild);
            }
            level++;
        }
        return positions;
    }

    void PositionTreeNodes()
    {
        if (finalNodePositions == null || finalNodePositions.Count != treeNodes.Count)
        {
            finalNodePositions = CalculateNodePositions(treeNodes.Count);
        }
        foreach(var pair in finalNodePositions)
        {
            if (treeNodes.ContainsKey(pair.Key)) { treeNodes[pair.Key].transform.localPosition = pair.Value; }
        }
    }

    void DrawTreeEdges()
    {
        if (edgePrefab == null) return;
        ClearAllEdges();
        foreach(var pair in treeNodes)
        {
            int i = pair.Key;
            if (i == 0) continue;
            int parentIndex = (i - 1) / 2;
            if (treeNodes.ContainsKey(parentIndex))
            {
                GameObject edgeObj = Instantiate(edgePrefab, treeContainer);
                edgeObj.name = $"Edge_{parentIndex}-{i}";
                LineRenderer line = edgeObj.GetComponent<LineRenderer>();
                Vector3 childPos = treeNodes[i].transform.localPosition;
                Vector3 parentPos = treeNodes[parentIndex].transform.localPosition;
                line.SetPosition(0, parentPos);
                line.SetPosition(1, childPos);
            }
        }
    }
    
    void GenerateBuildHeapSteps(int[] numbers)
    {
        animationSteps.Clear();
        animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = "Building Max-Heap from the last non-leaf node upwards." });
        int n = numbers.Length;
        int[] tempArray = (int[])numbers.Clone();
        for (int i = n / 2 - 1; i >= 0; i--)
        {
            Heapify(tempArray, n, i);
        }
    }
    
    void GenerateInsertSteps(int[] numbers)
    {
        animationSteps.Clear();
        int[] currentHeap = { };
        animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = "Building heap one node at a time via insertion..."});
        foreach (int numberToInsert in initialNumbers)
        {
            int newIndex = currentHeap.Length;
            animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Adding new element {numberToInsert}."});
            animationSteps.Add(new HeapStep { Action = HeapAction.AddNode, value = numberToInsert, index1 = newIndex });
            List<int> tempList = new List<int>(currentHeap);
            tempList.Add(numberToInsert);
            currentHeap = tempList.ToArray();
            int currentIndex = newIndex;
            while (currentIndex > 0)
            {
                int parentIndex = (currentIndex - 1) / 2;
                if (currentHeap[currentIndex] > currentHeap[parentIndex])
                {
                    animationSteps.Add(new HeapStep { Action = HeapAction.Compare, index1 = currentIndex, index2 = parentIndex });
                    animationSteps.Add(new HeapStep { Action = HeapAction.Swap, index1 = currentIndex, index2 = parentIndex });
                    int temp = currentHeap[currentIndex];
                    currentHeap[currentIndex] = currentHeap[parentIndex];
                    currentHeap[parentIndex] = temp;
                    currentIndex = parentIndex;
                }
                else { break; }
            }
        }
    }

    void GenerateDeleteMaxSteps(int[] heapifiedArray)
    {
        animationSteps.Clear();
        int n = heapifiedArray.Length;
        int[] tempArray = (int[])heapifiedArray.Clone(); 
        
        animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Deleting max element: {tempArray[0]}."});
        int lastIndex = n - 1;
        animationSteps.Add(new HeapStep { Action = HeapAction.Swap, index1 = 0, index2 = lastIndex });
        animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Removing {tempArray[lastIndex]} from the heap."});
        animationSteps.Add(new HeapStep { Action = HeapAction.RemoveNode, index1 = lastIndex });
        int temp = tempArray[0]; tempArray[0] = tempArray[lastIndex]; tempArray[lastIndex] = temp;
        n--; 
        Heapify(tempArray, n, 0);
    }

    void Heapify(int[] arr, int n, int i, bool isSilent = false)
    {
        if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Checking subtree rooted at {arr[i]} (index {i})." });
        if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Highlight, index1 = i });
        int largest = i;
        int left = 2 * i + 1;
        int right = 2 * i + 2;
        int largerChild = -1;
        if (left < n && right < n)
        {
            if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Comparing left child {arr[left]} with right child {arr[right]}." });
            if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Compare, index1 = left, index2 = right });
            largerChild = (arr[left] > arr[right]) ? left : right;
        }
        else if (left < n) { largerChild = left; }
        else { if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Node {arr[i]} is a leaf node." }); return; }
        if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Comparing parent {arr[i]} with its largest child {arr[largerChild]}." });
        if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Compare, index1 = i, index2 = largerChild });
        if (arr[largerChild] > arr[i]) { largest = largerChild; }
        if (largest != i)
        {
            if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Child {arr[largest]} is larger than parent {arr[i]}. Swapping them." });
            if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Swap, index1 = i, index2 = largest });
            int swap = arr[i]; arr[i] = arr[largest]; arr[largest] = swap;
            Heapify(arr, n, largest, isSilent);
        }
        else { if(!isSilent) animationSteps.Add(new HeapStep { Action = HeapAction.Log, logMessage = $"Node {arr[i]} is correctly positioned." }); }
    }
    
    public void OnBackButtonClicked() { FindObjectOfType<AppManager>().ReturnToHomeScreen(); }

    public void TogglePlayPause()
    {
        if(isAnimating) return;
        isPlaying = !isPlaying;
        if (isPlaying) { playCoroutine = StartCoroutine(PlayAnimation()); }
        else { if (playCoroutine != null) StopCoroutine(playCoroutine); }
        UpdateUI();
    }

    public void DoNextStep()
    {
        if(isAnimating || isPlaying) return;
        if (currentStep < animationSteps.Count - 1)
        {
            currentStep++;
            ProcessStep(currentStep);
        }
    }

    public void DoPrevStep()
    {
        if(isAnimating || isPlaying) return;
        if (currentStep > -1)
        {
            currentStep--;
            ResetToInitialState();
            for (int i = 0; i <= currentStep; i++) { ProcessStep(i, false); }
        }
    }
    
    void ResetToInitialState()
    {
        ClearAll();
        if(currentOperationMode != OperationMode.Insert)
        {
            DisplayInitialArray(initialNumbers);
            CreateInitialTree(initialNumbers);
            PositionTreeNodes();
            DrawTreeEdges();
        }
        if (logText) logText.text = "State has been reset.";
        UpdateUI();
    }
    
    void ClearAllTreeElements()
    {
        foreach (var pair in treeNodes) { if (pair.Value != null) Destroy(pair.Value); }
        foreach(Transform child in treeContainer) { if (child.GetComponent<LineRenderer>() != null) Destroy(child.gameObject); }
        treeNodes.Clear();
    }
    
    private void UpdateUI()
    {
        if(playPauseButton)
        {
            playPauseButton.interactable = !isAnimating && currentStep < animationSteps.Count - 1;
            playPauseButton.GetComponentInChildren<TextMeshProUGUI>().text = isPlaying ? "Pause" : "Play";
        }
        if(prevButton) prevButton.interactable = currentStep > -1 && !isAnimating && !isPlaying;
        if(nextButton) nextButton.interactable = currentStep < animationSteps.Count - 1 && !isAnimating && !isPlaying;
    }

    IEnumerator PlayAnimation()
    {
        UpdateUI();
        while (currentStep < animationSteps.Count - 1 && isPlaying)
        {
            currentStep++;
            ProcessStep(currentStep);
            yield return new WaitUntil(() => !isAnimating);
            if (isPlaying) yield return new WaitForSeconds(animationSpeed);
        }
        if(logText) logText.text = "Operation complete!";
        isPlaying = false;
        UpdateUI();
    }

    void ProcessStep(int stepIndex, bool animate = true)
    {
        if (stepIndex < 0 || stepIndex >= animationSteps.Count) return;
        HeapStep step = animationSteps[stepIndex];
        ResetAllNodeColors(); 
        switch (step.Action)
        {
            case HeapAction.Log: if (logText) logText.text = step.logMessage; break;
            case HeapAction.Compare:
                if(treeNodes.ContainsKey(step.index1)) treeNodes[step.index1].GetComponentInChildren<Renderer>().material.color = compareColor;
                if(treeNodes.ContainsKey(step.index2)) treeNodes[step.index2].GetComponentInChildren<Renderer>().material.color = compareColor;
                break;
            case HeapAction.Highlight:
                if(treeNodes.ContainsKey(step.index1)) treeNodes[step.index1].GetComponentInChildren<Renderer>().material.color = swapColor;
                break;
            case HeapAction.AddNode:
                GameObject newArrayUI = Instantiate(arrayElementPrefab, arrayContainer);
                newArrayUI.GetComponentInChildren<TextMeshProUGUI>().text = step.value.ToString();
                arrayElements.Add(newArrayUI.GetComponentInChildren<TextMeshProUGUI>());
                GameObject newNode = Instantiate(treeNodePrefab, treeContainer);
                newNode.name = $"Node_{step.index1}_{step.value}";
                newNode.GetComponentInChildren<TextMeshPro>().text = step.value.ToString();
                treeNodes[step.index1] = newNode;
                newNode.transform.localPosition = finalNodePositions[step.index1];
                DrawTreeEdges();
                break;
            case HeapAction.RemoveNode:
                if (animate) { StartCoroutine(AnimateNodeVanish(step.index1)); }
                else
                {
                    if(treeNodes.ContainsKey(step.index1)) treeNodes[step.index1].SetActive(false);
                    if(step.index1 < arrayElements.Count) arrayElements[step.index1].transform.parent.gameObject.SetActive(false);
                }
                break;
            case HeapAction.Swap:
                if (animate) { StartCoroutine(AnimateSwap(step.index1, step.index2)); }
                else { ApplySwapInstantly(step.index1, step.index2); }
                break;
        }
        UpdateUI();
    }

    void ApplySwapInstantly(int index1, int index2)
    {
        string tempUiText = arrayElements[index1].text;
        arrayElements[index1].text = arrayElements[index2].text;
        arrayElements[index2].text = tempUiText;
        
        GameObject tempNode = treeNodes[index1];
        treeNodes[index1] = treeNodes[index2];
        treeNodes[index2] = tempNode;
    }

    IEnumerator AnimateNodeVanish(int index)
    {
        isAnimating = true;
        UpdateUI();
        GameObject nodeToVanish = treeNodes.ContainsKey(index) ? treeNodes[index] : null;
        Transform arrayElToVanish = arrayElements[index].transform.parent;
        int parentIndex = (index - 1) / 2;
        GameObject edgeToVanish = GameObject.Find($"Edge_{parentIndex}-{index}");

        Vector3 initialNodeScale = nodeToVanish != null ? nodeToVanish.transform.localScale : Vector3.one;
        Vector3 initialArrayScale = arrayElToVanish.localScale;
        
        float elapsedTime = 0f;
        float duration = animationSpeed / 2f; 
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = 1.0f - (elapsedTime / duration);
            if(nodeToVanish) nodeToVanish.transform.localScale = initialNodeScale * progress;
            arrayElToVanish.localScale = initialArrayScale * progress;
            yield return null;
        }
        if(nodeToVanish) nodeToVanish.SetActive(false);
        arrayElToVanish.gameObject.SetActive(false);
        if(edgeToVanish) Destroy(edgeToVanish);
        
        isAnimating = false;
        UpdateUI();
    }

    void ClearAllEdges()
    {
        foreach(Transform child in treeContainer)
        {
            if (child.GetComponent<LineRenderer>() != null) Destroy(child.gameObject);
        }
    }

    IEnumerator AnimateSwap(int index1, int index2)
    {
        isAnimating = true;
        UpdateUI();
        GameObject node1 = treeNodes[index1];
        GameObject node2 = treeNodes[index2];

        Vector3 startPos1 = node1.transform.localPosition;
        Vector3 startPos2 = node2.transform.localPosition;
        float elapsedTime = 0f;
        float duration = animationSpeed / 2f; 
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            node1.transform.localPosition = Vector3.Lerp(startPos1, startPos2, progress);
            node2.transform.localPosition = Vector3.Lerp(startPos2, startPos1, progress);
            yield return null;
        }
        node1.transform.localPosition = startPos2;
        node2.transform.localPosition = startPos1;

        // THE ULTIMATE FIX: Swap references in the dictionary
        GameObject tempNode = treeNodes[index1];
        treeNodes[index1] = treeNodes[index2];
        treeNodes[index2] = tempNode;
        
        // THEN swap the UI text to match the new logical state
        string tempUiText = arrayElements[index1].text;
        arrayElements[index1].text = arrayElements[index2].text;
        arrayElements[index2].text = tempUiText;
        
        isAnimating = false;
        UpdateUI();
    }
    
    void ResetAllNodeColors()
    {
        foreach (var node in treeNodes.Values)
        {
            if(node != null && node.activeSelf)
                node.GetComponentInChildren<Renderer>().material.color = defaultColor;
        }
    }
}