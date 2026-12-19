using UnityEngine;

[DefaultExecutionOrder(10)]
public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputReader inputReader;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private Transform interactionOrigin;

    [Header("Interaction Settings")]
    [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
    [SerializeField] private LayerMask queryMask;

    private const float SURFACE_PADDING = 0.01f;
    private MonoBehaviour currentTarget;
    private bool interactRequested;

    public IInteractable CurrentInteractable
    {
        get
        {
            if (!currentTarget || !currentTarget.isActiveAndEnabled) return null;

            return currentTarget as IInteractable;
        }
    }

    // OnEnable method subscribes to the InteractEvent from the PlayerInputReader. It checks if the required references (inputReader, viewCamera, and interactionOrigin) are assigned. If any of them are missing, it logs an error and disables the script to prevent further execution.
    private void OnEnable()
    {
        if(!inputReader || !viewCamera || !interactionOrigin)
        {
            Debug.LogError("Assign the reader, camera, and eye pivot.", this);
            enabled = false;
            return;
        }

        inputReader.InteractEvent += RequestInteraction;
    }

    // OnDisable method unsubscribes from the InteractEvent from the PlayerInputReader. It also resets the currentTarget and interactRequested variables to ensure that no interaction is processed when the script is disabled.
    private void OnDisable()
    {
        if (inputReader)
        {
            inputReader.InteractEvent -= RequestInteraction;
        }

        currentTarget = null;
        interactRequested = false;
    }

    // RequestInteraction method is called when the player performs an interact action. It checks if the application is focused and the cursor is locked before setting the interactRequested flag to true, indicating that an interaction request has been made.
    private void RequestInteraction()
    {
        interactRequested = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
    }

    // LateUpdate method is called once per frame after all Update methods have been called. It checks if the application is focused, the viewCamera is active and enabled, and the cursor is locked. If any of these conditions are not met, it resets the currentTarget and interactRequested variables. If an interaction request has been made, it attempts to find a valid interactable target and invokes its Interact method if found.
    private void LateUpdate()
    {
        if(!Application.isFocused || !viewCamera.isActiveAndEnabled || Cursor.lockState != CursorLockMode.Locked)
        {
            currentTarget = null;
            interactRequested = false;
            return;
        }

        currentTarget = FindTarget();

        if (!interactRequested)
        {
            return;
        }

        interactRequested = false;

        IInteractable interactable = CurrentInteractable;

        if (interactable == null)
        {
            return;
        }

        interactable.Interact();
        Physics.SyncTransforms();
        currentTarget = FindTarget();
    }

    // FindTarget method performs a raycast from the center of the viewCamera's viewport to detect potential interactable targets within the specified interactionDistance. It checks if the raycast hits an object with an IInteractable component and verifies that the target is active and enabled. If a valid target is found, it returns the corresponding MonoBehaviour; otherwise, it returns null.
    private MonoBehaviour FindTarget()
    {
        Vector3 eyePosition = interactionOrigin.position;

        Ray aimRay = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        float aimDistance = Vector3.Distance(aimRay.origin, eyePosition);

        aimDistance += interactionDistance;

        bool hasAimHit = Physics.Raycast(aimRay, out RaycastHit aimHit, aimDistance, queryMask, QueryTriggerInteraction.Ignore);

        if (!hasAimHit) return null;

        IInteractable candidate = aimHit.collider.GetComponentInParent<IInteractable>();

        MonoBehaviour candidateBehavior = candidate as MonoBehaviour;

        if (!candidateBehavior || !candidateBehavior.isActiveAndEnabled) return null;

        Vector3 toTarget = aimHit.point - eyePosition;

        float targetDistance = toTarget.magnitude;

        if (targetDistance > interactionDistance || targetDistance < 0.001f) return null;

        bool hasReachHit = Physics.Raycast(eyePosition, toTarget / targetDistance, out RaycastHit reachHit, targetDistance + SURFACE_PADDING, queryMask, QueryTriggerInteraction.Ignore);

        if (!hasReachHit) return null;

        IInteractable visibleTarget = reachHit.collider.GetComponentInParent<IInteractable>();

        if (!ReferenceEquals(candidate, visibleTarget)) return null;

        return candidateBehavior;
    }
}
