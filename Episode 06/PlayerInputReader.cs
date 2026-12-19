using UnityEngine;
using System;
using UnityEngine.InputSystem;

[CreateAssetMenu(menuName = "Input/Player Input Reader")]
public class PlayerInputReader : ScriptableObject
{
    public event Action<Vector2> MoveEvent;
    public event Action<Vector2> LookEvent;
    public event Action ToggleCameraEvent;
    public event Action InteractEvent;

    private InputSystem_Actions actions;

    // EnableInput and DisableInput methods are used to manage the input actions for the player. They ensure that the input system is properly initialized and cleaned up when the scriptable object is enabled or disabled.
    public void EnableInput()
    {
        if (actions == null)
        {
            actions = new InputSystem_Actions();
            actions.Player.Move.performed += OnMove;
            actions.Player.Move.canceled += OnMove;
            actions.Player.Look.performed += OnLook;
            actions.Player.Look.canceled += OnLook;
            actions.Player.CameraToggle.performed += OnCameraToggle;
            actions.Player.Interact.performed += OnInteract;
        }

        actions.Player.Enable();
    }

    // DisableInput method disables the input actions for the player, preventing further input events from being processed. It is called when the scriptable object is disabled or when input needs to be temporarily disabled.
    public void DisableInput()
    {
        if (actions == null) return;
        actions.Player.Disable();
    }

    // OnDisable is called when the scriptable object is disabled. It ensures that the input actions are properly cleaned up and unsubscribed from events to prevent memory leaks or unexpected behavior.
    private void OnDisable()
    {
        if (actions == null) return;

        DisableInput();
        actions.Player.Move.performed -= OnMove;
        actions.Player.Move.canceled -= OnMove;
        actions.Player.Look.performed -= OnLook;
        actions.Player.Look.canceled -= OnLook;
        actions.Player.CameraToggle.performed -= OnCameraToggle;
        actions.Player.Interact.performed -= OnInteract;
        actions.Dispose();
        actions = null;
    }

    // OnMove is a callback method that is invoked when the player performs or cancels a move action. It reads the input value and invokes the MoveEvent with the input vector, allowing other scripts to respond to player movement.
    private void OnMove(InputAction.CallbackContext context)
    {
        Vector2 input = context.ReadValue<Vector2>();
        MoveEvent?.Invoke(input);
    }

    // OnLook is a callback method that is invoked when the player performs or cancels a look action. It reads the input value and invokes the LookEvent with the input vector, allowing other scripts to respond to player looking around.
    private void OnLook(InputAction.CallbackContext context)
    {
        Vector2 input = context.ReadValue<Vector2>();
        LookEvent?.Invoke(input);
    }

    // OnCameraToggle is a callback method that is invoked when the player performs a camera toggle action. It invokes the ToggleCameraEvent, allowing other scripts to respond to the camera toggle input.
    private void OnCameraToggle(InputAction.CallbackContext context)
    {
        ToggleCameraEvent?.Invoke();
    }

    // OnInteract is a callback method that is invoked when the player performs an interact action. It invokes the InteractEvent, allowing other scripts to respond to the interaction input.
    private void OnInteract(InputAction.CallbackContext context)
    {
        InteractEvent?.Invoke();
    }
}
