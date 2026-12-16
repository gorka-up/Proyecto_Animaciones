using UnityEngine;
using UnityEngine.UIElements;

public class InteractableObject : MonoBehaviour
{
    [SerializeField] public Transform gripL;
    [SerializeField] public Transform gripR;

    [SerializeField] public Rigidbody rigibody;
    [SerializeField] public Collider col;
    [SerializeField] public Transform origin;


    public void Grab(Transform hand)
    {
        rigibody.isKinematic = true;
        col.enabled = false;

        transform.SetParent(hand, true);
    }

    public void MoveTo(Transform point)
    {
        transform.SetParent(point);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void PositionReset()
    {
        transform.SetParent(origin);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        rigibody.isKinematic = false;
        rigibody.linearVelocity = Vector3.zero;
        col.enabled = true;
    }

}
