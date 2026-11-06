using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10)]
public class FirstPersonCameraController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private PlayerInputReader playerInputReader;

    [Header("Look Settings")]
    [SerializeField, Min(0f)] private float lookSensitivity = 0.1f;
    [SerializeField, Range(-90f, 0f)] private float pitchMin = -70f;
    [SerializeField, Range(0f, 90f)] private float pitchMax = 70f;
    [SerializeField, Min(0f)] private float rotationSmoothing = 12f;

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform playerBody;

    private Vector2 lookInput;
    private float targetPitch;
    private float targetYaw;

    // Using OnEnable instead of Start to subscribe to events, it ensures that subscription happens before any Update calls.
    private void OnEnable()
    {
        if(!playerInputReader || !cameraPivot || !playerBody)
        {
            Debug.LogError("Assign the reader, pivot, and player body.", this);
            enabled = false;
            return;
        }

        SyncRotationTargets();
        playerInputReader.LookEvent += OnLook;
        SetCursorLocked(false);
    }

    // Using OnDisable to unsubscribe from events and reset look input, ensuring that the camera doesn't continue to respond to input when the script is disabled.
    private void OnDisable()
    {
        if (playerInputReader)
        {
            playerInputReader.LookEvent -= OnLook;
        }

        SetCursorLocked(false);
    }

    // OnApplicationFocus is called when the application gains or loses focus. It ensures that the cursor is unlocked when the application loses focus, allowing the user to interact with other applications without being constrained by the game window.
    private void OnApplicationFocus(bool focus)
    {
        if(!focus && isActiveAndEnabled)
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

            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                SetCursorLocked(true);
            }

            return;
        }

        HandleRotation();
    }

    // OnLook is called when the LookEvent is invoked, it updates the lookInput variable with the new input value.
    private void OnLook(Vector2 input)
    {
        lookInput = input;
    }

    // HandleRotation processes the look input to update the camera's yaw and pitch. It applies sensitivity and smoothing to create a smooth camera movement experience. The yaw is applied to the player body, while the pitch is applied to the camera pivot.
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

    // SyncRotationTargets synchronizes the target yaw and pitch with the current rotation of the player body and camera pivot. It ensures that when the cursor is locked, the camera starts from its current orientation, preventing sudden jumps in view direction.
    private void SyncRotationTargets()
    {
        targetYaw = playerBody.eulerAngles.y;
        targetPitch = Mathf.DeltaAngle(0f, cameraPivot.localEulerAngles.x);
        targetPitch = Mathf.Clamp(targetPitch, pitchMin, pitchMax);
    }

    // SetCursorLocked manages the cursor's lock state and visibility. When locked, the cursor is hidden and locked to the center of the screen, allowing for uninterrupted camera control. When unlocked, the cursor is visible and free to move, enabling interaction with other UI elements or applications.
    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        lookInput = Vector2.zero;

        if(locked)
        {
            SyncRotationTargets();
        }
    }
}
