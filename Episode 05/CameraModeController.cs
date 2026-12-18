using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(Camera))]
public class CameraModeController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private PlayerInputReader inputReader;

    [Header("Look Settings")]
    [SerializeField, Min(0f)] private float lookSensitivity = 0.1f;
    [SerializeField, Range(-89f, 0f)] private float pitchMin = -30f;
    [SerializeField, Range(0f, 89f)] private float pitchMax = 55f;
    [SerializeField, Min(0f)] private float rotationSmoothing = 10f;

    [Header("Camera Modes")]
    [SerializeField] private bool startInFirstPerson = false;
    [SerializeField, Min(0f)] private float transitionDuration = 0.4f;
    [SerializeField] private Vector3 shoulderOffset = new Vector3(0.4f, 0.1f, -3.2f);
    [SerializeField, Min(0f)] private float positionSmoothing = 12f;

    [Header("Player Visibility")]
    [SerializeField] private Renderer[] bodyRenderers = new Renderer[0];
    [SerializeField, Min(0.05f)] private float bodyHideDistance = 0.8f;

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform playerBody;

    private Vector2 lookInput;
    private float targetPitch;
    private float targetYaw;
    private bool firstPersonActive;
    private float cameraBlend;
    private Vector3 shoulderPosition;
    private bool initialized;
    private bool toggleRequested;

    public bool FirstPersonActive => firstPersonActive;

    // OnEnable is called when the script is enabled. It initializes the camera mode controller, sets up event subscriptions for input events, and ensures that the necessary references are assigned. It also handles the initial camera pose and cursor state.
    private void OnEnable()
    {
        if(!inputReader || !cameraPivot || !playerBody)
        {
            Debug.LogError("Assign the reader, pivot, and body.", this);
            enabled = false;
            return;
        }

        bool invalidRig = transform.parent != null || playerBody == transform;
        invalidRig |= cameraPivot.parent != playerBody;

        if (invalidRig)
        {
            Debug.LogError("Keep Camera at root and Pivot under Player.", this);
            enabled = false;
            return;
        }

        if (!initialized)
        {
            firstPersonActive = startInFirstPerson;
            initialized = true;
        }

        SyncRotationTargets();
        cameraPivot.localRotation = Quaternion.Euler(targetPitch, 0f, 0f);
        cameraBlend = firstPersonActive ? 1f : 0f;
        shoulderPosition = cameraPivot.TransformPoint(shoulderOffset);
        ApplyCameraPose();
        inputReader.LookEvent += OnLook;
        inputReader.ToggleCameraEvent += OnToggleCamera;
        SetCursorLocked(false);
    }

    // OnDisable is called when the script is disabled. It unsubscribes from input events, resets the camera pose and cursor state, and ensures that the player's body is visible again.
    private void OnDisable()
    {
        if (inputReader)
        {
            inputReader.LookEvent -= OnLook;
            inputReader.ToggleCameraEvent -= OnToggleCamera;
        }

        SetBodyHidden(false);
        SetCursorLocked(false);
    }

    // OnApplicationFocus is called when the application gains or loses focus. It checks if the application has lost focus and, if so, unlocks the cursor to allow the player to interact with other applications or the operating system.
    private void OnApplicationFocus(bool hasFocus)
    {
        if(!hasFocus && isActiveAndEnabled)
        {
            SetCursorLocked(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        bool releaseCursor = Keyboard.current?.escapeKey.wasPressedThisFrame == true;

        if(!Application.isFocused || releaseCursor)
        {
            SetCursorLocked(false);
            return;
        }

        if(Cursor.lockState != CursorLockMode.Locked)
        {
            lookInput = Vector2.zero;

            toggleRequested = false;

            if(Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                SetCursorLocked(true);
            }

            return;
        }

        if (toggleRequested)
        {
            firstPersonActive = !firstPersonActive;
            toggleRequested = false;
        }

        HandleRotation();
    }

    // LateUpdate is called after all Update methods have been called. It handles the camera's position and rotation updates based on the player's input and the current camera mode. It smoothly transitions between first-person and third-person views, applies position smoothing, and manages the visibility of the player's body based on the camera's distance.
    private void LateUpdate()
    {
        Vector3 targetPosition = cameraPivot.TransformPoint(shoulderOffset);
        float followBlend = 1f;

        if(positionSmoothing > 0f)
        {
            followBlend = 1f - Mathf.Exp(-positionSmoothing * Time.deltaTime);
        }

        shoulderPosition = Vector3.Lerp(shoulderPosition, targetPosition, followBlend);

        float targetBlend = firstPersonActive ? 1f : 0f;

        if(transitionDuration <= 0f)
        {
            cameraBlend = targetBlend;
        }
        else
        {
            cameraBlend = Mathf.MoveTowards(cameraBlend, targetBlend, Time.deltaTime / transitionDuration);
        }

        ApplyCameraPose();
    }

    // OnToggleCamera is a callback method that is invoked when the player performs a camera toggle action. It toggles the camera mode between first-person and third-person views by updating the toggleRequested flag, which is processed in the Update method.
    private void OnToggleCamera()
    {
        toggleRequested = !toggleRequested;
    }

    // ApplyCameraPose calculates the camera's position and rotation based on the current camera mode (first-person or third-person) and smoothly transitions between the two modes. It also checks the distance between the camera and the player's body to determine whether to hide or show the player's body renderers.
    private void ApplyCameraPose()
    {
        float easedBlend = Mathf.SmoothStep(0f, 1f, cameraBlend);
        Vector3 eyePosition = cameraPivot.position;
        Vector3 cameraPosition = Vector3.Lerp(shoulderPosition, eyePosition, easedBlend);
        transform.SetPositionAndRotation(cameraPosition, cameraPivot.rotation);
        float distanceSquared = (cameraPosition - eyePosition).sqrMagnitude;
        SetBodyHidden(distanceSquared <= bodyHideDistance * bodyHideDistance);
    }

    // SetBodyHidden enables or disables the rendering of the player's body based on the hidden parameter. It iterates through the bodyRenderers array and sets the forceRenderingOff property of each renderer to hide or show the player's body as needed.
    private void SetBodyHidden(bool hidden)
    {
        foreach(Renderer bodyRenderer in bodyRenderers)
        {
            if (bodyRenderer)
            {
                bodyRenderer.forceRenderingOff = hidden;
            }
        }
    }

    // OnLook is a callback method that is invoked when the player performs or cancels a look action. It reads the input value and updates the lookInput variable, which is used in the HandleRotation method to adjust the camera's rotation based on player input.
    private void OnLook(Vector2 input)
    {
        lookInput = input;
    }

    // HandleRotation processes the player's look input to adjust the camera's yaw and pitch angles. It applies sensitivity and smoothing to the rotation, ensuring smooth transitions between frames. The method updates the player's body rotation and the camera pivot's local rotation based on the calculated targetYaw and targetPitch values.
    private void HandleRotation()
    {
        Vector2 mouseDelta = lookInput;
        lookInput = Vector2.zero;
        targetYaw += mouseDelta.x * lookSensitivity;
        targetYaw = Mathf.Repeat(targetYaw, 360f);
        targetPitch -= mouseDelta.y * lookSensitivity;
        targetPitch = Mathf.Clamp(targetPitch, pitchMin, pitchMax);
        float blend = 1f;

        if(rotationSmoothing > 0f)
        {
            blend = 1f - Mathf.Exp(-rotationSmoothing * Time.deltaTime);
        }

        Quaternion yawRotation = Quaternion.Euler(0f, targetYaw, 0f);
        playerBody.rotation = Quaternion.Slerp(playerBody.rotation, yawRotation, blend);
        Quaternion pitchRotation = Quaternion.Euler(targetPitch, 0f, 0f);
        cameraPivot.localRotation = Quaternion.Slerp(cameraPivot.localRotation, pitchRotation, blend);
    }

    // SyncRotationTargets synchronizes the targetYaw and targetPitch values with the current rotation of the player's body and camera pivot. It ensures that the camera's rotation is consistent with the player's orientation, allowing for smooth transitions between first-person and third-person views.
    private void SyncRotationTargets()
    {
        targetYaw = playerBody.eulerAngles.y;
        targetPitch = Mathf.DeltaAngle(0f, cameraPivot.localEulerAngles.x);
        targetPitch = Mathf.Clamp(targetPitch, pitchMin, pitchMax);
    }

    // SetCursorLocked sets the cursor's lock state and visibility based on the locked parameter. When locked is true, the cursor is hidden and locked to the center of the screen, allowing for uninterrupted camera control. When locked is false, the cursor is visible and can be moved freely, enabling interaction with other applications or the operating system. The method also resets the lookInput and toggleRequested flags to prevent unintended camera movement or toggling when the cursor state changes.
    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        lookInput = Vector2.zero;
        toggleRequested = false;

        if (locked)
        {
            SyncRotationTargets();
        }
    }
}
