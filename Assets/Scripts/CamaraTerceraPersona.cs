using UnityEngine;
using UnityEngine.InputSystem;

public class CamaraTerceraPersona : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Transform target;
    [SerializeField] private InputActionReference actionLook;

    [Header("CameraRagdoll")]
    [SerializeField] private Transform hips;
    [SerializeField] private PlayerMovement pMovement;

    [Header("Config Camera")]
    [SerializeField] private float distance = 4.5f;
    [SerializeField] private float height = 1.5f;
    [SerializeField] private float sensibility = 0.12f;

    float yaw;
    float pitch = 15;

    void Start()
    {
        actionLook.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
    }

    void LateUpdate()
    {
        Vector2 mouse = actionLook.action.ReadValue<Vector2>();

        yaw += mouse.x * sensibility;
        pitch -= mouse.y * sensibility;
        pitch = Mathf.Clamp(pitch, -30, 70);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        
        Vector3 activeTarget;
        if (pMovement.state == PlayerState.Ragdoll || pMovement.state == PlayerState.GettingUp) 
        {
            activeTarget = hips.position + Vector3.up * 0.3f;
        }
        else
        {
            activeTarget = target.position + Vector3.up * height;

        }

        transform.position = activeTarget - rotation * Vector3.forward * distance;
        transform.rotation = rotation;
    }
}
