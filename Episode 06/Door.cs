using UnityEngine;

public class Door : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    [SerializeField] private float openAngle = -90f;

    private bool isOpen;
    private Quaternion closedRotation;
    private Quaternion openRotation;

    // Awake method initializes the door's closed and open rotations based on the specified open angle. It calculates the open rotation by applying a rotation around the Y-axis to the closed rotation.
    private void Awake()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
    }

    // Interact method toggles the door's open state and updates its rotation accordingly. It also logs a message indicating whether the door was opened or closed.
    public void Interact()
    {
        isOpen = !isOpen;
        transform.localRotation = isOpen ? openRotation : closedRotation;
        Debug.Log(isOpen ? "Door opened." : "Door closed.", this);
    }

    // GetInteractionText method returns a string indicating the current interaction state of the door. It provides feedback to the player, showing whether they can open or close the door based on its current state.
    public string GetInteractionText()
    {
        return isOpen ? "Close Door" : "Open Door";
    }
}
