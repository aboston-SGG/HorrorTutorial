using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(Camera))]
public class ThirdPersonCameraController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private PlayerInputReader inputReader;

    [Header("Look Settings")]
    [SerializeField, Min(0f)] private float lookSensitivity = 0.1f;
    [SerializeField, Range(-90f, 0f)] private float pitchMin = -30f;
    [SerializeField, Range(0f, 90f)] private float pitchMax = 60f;
    [SerializeField, Min(0f)] private float rotationSmoothing = 12f;

    [Header("Camera Offset")]
    [SerializeField] private Vector3 shoulderOffset = new Vector3(0.4f, 0f, -3.2f);
    [SerializeField] private float positionSmoothing = 12f;

    [Header("References")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform playerBody;

    private Vector2 lookInput;
    private float targetPitch;
    private float targetYaw;

    // Using OnEnable instead of Start to subscribe to events, it ensures that subscription happens before any Update calls.
    private void OnEnable()
    {
        if(!inputReader || !cameraPivot || !playerBody)
        {
            Debug.LogError("Assign the reader, pivot, and player body.", this);
            enabled = false;
            return;
        }

        bool targetsSelf = playerBody == transform || cameraPivot == transform;

        if(targetsSelf || transform.parent)
        {
            Debug.LogError("Use a separate camera at the scene root", this);
            enabled = false;
            return;
        }

        SyncRotationTargets();

        cameraPivot.localRotation = Quaternion.Euler(targetPitch, 0f, 0f);

        SnapToTarget();

        inputReader.LookEvent += OnLook;

        SetCursorLocked(false);
    }

    // Using OnDisable to unsubscribe from events and reset look input, ensuring that the camera doesn't continue to respond to input when the script is disabled.
    private void OnDisable()
    {
        if (inputReader)
        {
            inputReader.LookEvent -= OnLook;
        }

        SetCursorLocked(false);
    }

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

        if (!Application.isFocused || releaseCursor)
        {
            SetCursorLocked(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            lookInput = Vector2.zero;

            if(Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                SetCursorLocked(true);
            }

            return;
        }

        HandleRotation();
    }

    // LateUpdate is called after all Update functions have been called, it ensures that the camera position is updated after the player has moved.
    private void LateUpdate()
    {
        HandlePosition();
    }

    // OnLook is called when the LookEvent is invoked, it updates the lookInput variable with the new input value.
    private void OnLook(Vector2 input)
    {
        lookInput = input;
    }

    // HandleRotation processes the look input to update the camera's yaw and pitch, applying sensitivity and smoothing. It ensures that the camera rotates smoothly based on player input while clamping the pitch to prevent unnatural angles.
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

    // HandlePosition updates the camera's position based on the shoulder offset and applies smoothing to create a smooth transition. It calculates the target position relative to the camera pivot and interpolates the camera's current position towards that target.
    private void HandlePosition()
    {
        Vector3 targetPosition = cameraPivot.TransformPoint(shoulderOffset);

        float blend = 1f;

        if(positionSmoothing > 0f)
        {
            blend = 1f - Mathf.Exp(-positionSmoothing * Time.deltaTime);
        }

        transform.position = Vector3.Lerp(transform.position, targetPosition, blend);

        transform.rotation = cameraPivot.rotation;
    }

    // SnapToTarget immediately sets the camera's position and rotation to the target position and rotation based on the shoulder offset and camera pivot. This is useful for initializing the camera's position without any smoothing.
    private void SnapToTarget()
    {
        Vector3 targetPosition = cameraPivot.TransformPoint(shoulderOffset);

        transform.SetPositionAndRotation(targetPosition, cameraPivot.rotation);
    }

    // SyncRotationTargets synchronizes the target yaw and pitch with the current rotation of the player body and camera pivot. It ensures that the camera's rotation targets are aligned with the player's orientation when locking the cursor or initializing the camera.
    private void SyncRotationTargets()
    {
        targetYaw = playerBody.eulerAngles.y;
        targetPitch = Mathf.DeltaAngle(0f, cameraPivot.localEulerAngles.x);
        targetPitch = Mathf.Clamp(targetPitch, pitchMin, pitchMax);
    }

    // SetCursorLocked manages the cursor's lock state and visibility. When locked, it hides the cursor and locks it to the center of the screen, allowing for uninterrupted camera control. When unlocked, it makes the cursor visible and allows free movement. It also resets the look input and synchronizes rotation targets when locking the cursor.
    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;

        Cursor.visible = !locked;

        lookInput = Vector2.zero;

        if (locked)
        {
            SyncRotationTargets();
        }
    }
}
