using UnityEngine;
using UnityEngine.UI;

public class RagdollController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform hips;
    [SerializeField] private Transform head;

    [Header("Settings")]
    [SerializeField] private float blendDuration = 0.4f;

    PlayerMovement player;
    CharacterController characterController;
    Rigidbody[] bodies;
    Transform[] bones;
    Quaternion[] savedRotation;
    Vector3 savedHipsPosition;
    Quaternion savedHipsRotation;

    bool blending;
    float timerOnFloor;
    float blendTimer;
    string getUpState;
    private int maskLayer;

    void Awake()
    {
        player = GetComponent<PlayerMovement>();
        characterController = GetComponent<CharacterController>();
        bodies = hips.GetComponentsInChildren<Rigidbody>();
        bones = hips.GetComponentsInChildren<Transform>();
        savedRotation = new Quaternion[bones.Length];
        maskLayer = ~LayerMask.GetMask("Ragdoll");
        SetPhysics(false);
    }

    //Activo mi Ragdoll
    public void Activate(Vector3 velocity)
    {
        animator.enabled = false;
        characterController.enabled = false;
        SetPhysics(true);

        foreach (Rigidbody rb in bodies)
        {
            rb.linearVelocity = velocity;
        }

        player.state = PlayerState.Ragdoll;

        timerOnFloor = 0;
        blendTimer = 0;
    }

    void Update()
    {
        if (player.state == PlayerState.Ragdoll)
        {
            //Si estoy muy cerca del suelo y mi velocidades muy baja sumo contador de tiempo en suelo
            if (Physics.Raycast(hips.position, Vector3.down, 0.6f, maskLayer) && bodies[0].linearVelocity.magnitude < 0.25f)
            {
                timerOnFloor += Time.deltaTime;
            }
            else
            {
                timerOnFloor = 0;
            }

            if (timerOnFloor > 0.8f)
            {
                StartGetUp();
            }
        }

        //Compruebo que estoy levantado y devuelvo control
        else if (player.state == PlayerState.GettingUp && !blending)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

            if (info.IsName("Locomotion"))
            {
                player.ResumeGround();
            }
        }
    }

    //Mezclo mi Ragdoll con la animacion
    void LateUpdate()
    {
        if (!blending) return;

        blendTimer += Time.deltaTime;
        float amount = Mathf.Clamp01(blendTimer / blendDuration);
        float amountSmooth = Mathf.SmoothStep(0, 1, amount);

        //Muevo los huesos a la posicion y rotacion guardada
        hips.position = Vector3.Lerp(savedHipsPosition, hips.position, amountSmooth);
        hips.rotation = Quaternion.Slerp(savedHipsRotation, hips.rotation, amountSmooth);

        //Roto el resto de huesso en base a su local
        for (int i = 1; i < bones.Length; i++)
        {
            bones[i].localRotation = Quaternion.Slerp(savedRotation[i], bones[i].localRotation, amountSmooth);
        }

        if (amountSmooth >= 1)
        {
            blending = false;
            animator.speed = 1;
        }
    }

    void StartGetUp()
    {
        //Miro si esta de frente o de espaldas
        if (Vector3.Dot(hips.forward, Vector3.up) > 0)
        {
            getUpState = "Getting Up Back";
        }
        else
        {
            getUpState = "Getting Up Front";
        }

        //Gurado la pose del Ragdoll
        savedHipsPosition = hips.position;
        savedHipsRotation = hips.rotation;
        for (int i = 0; i < bones.Length; i++)
        {
            savedRotation[i] = bones[i].localRotation;
        }
        Vector3 fallDir = RemoveY(head.position - hips.position);

        //Desactivo las fiicas del Ragdoll y empiezo la animacion
        SetPhysics(false);
        animator.enabled = true;
        animator.SetFloat("Speed", 0);
        animator.SetFloat("VerticalSpeed", 0);
        animator.SetBool("Grounded", true);
        animator.ResetTrigger("Jump");
        animator.Play(getUpState, 0, 0);
        animator.Update(0);

        //alieno la rotacion de mi cabeza y cadera para que coincida con cuando estaba caido
        float angle = Vector3.SignedAngle(RemoveY(head.position - hips.position), fallDir, Vector3.up);
        transform.Rotate(0, angle, 0);
        animator.Update(0);

        //alineo las posiciones de mi player para coincidir con el ragdoll y este en el suelo
        transform.position += RemoveY(savedHipsPosition - hips.position);
        if (Physics.Raycast(savedHipsPosition + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 3f, maskLayer))
        {
            transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
        }

        animator.speed = 0;
        blendTimer = 0;
        blending = true;
        player.state = PlayerState.GettingUp;
    }

    void SetPhysics(bool state)
    {
        foreach (Rigidbody rb in bodies)
        {
            rb.isKinematic = !state;
            rb.useGravity = state;
            rb.GetComponent<Collider>().enabled = state;
        }
    }

    Vector3 RemoveY(Vector3 vec) 
    {
        vec.y = 0;

        return vec; 
    }
}