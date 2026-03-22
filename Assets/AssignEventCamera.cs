using UnityEngine;

// This script should be attached to a World Space Canvas.
[RequireComponent(typeof(Canvas))]
public class AssignEventCamera : MonoBehaviour
{
    void Start()
    {
        // Get the Canvas component on this GameObject.
        Canvas canvas = GetComponent<Canvas>();

        // Find the main camera in the scene and assign it.
        // For this to work, your AR Camera must have the "MainCamera" tag.
        canvas.worldCamera = Camera.main;
    }
}
