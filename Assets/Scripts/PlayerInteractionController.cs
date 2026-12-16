using UnityEditor.ShaderGraph.Internal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

public class PlayerInteractionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InputActionReference actionInteract;
    [SerializeField] private InputActionReference actionDrop;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private Transform backPoint;

    [Header("Settings")]
    [SerializeField] private float pickRadius = 0.7f;
    [SerializeField] private float pickForward = 0.5f;
    [SerializeField] private float pickHeight = 0.7f;
    [SerializeField] private LayerMask objectMask;
    [SerializeField] private float grabTime = 0.29f;

    //Player
    PlayerMovement pMovement;
    CharacterController characterController;
    Transform rightHand;

    //Coger objetos
    InteractableObject target;
    InteractableObject ownObject;
    Vector3 reachPoint;
    bool picking;

    //Animator
    float pickUpWeight;
    float textingWeight;

    //Debug
    float debugTimer;

    void Start()
    {
        pMovement = GetComponent<PlayerMovement>();
        characterController = GetComponent<CharacterController>();
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        actionInteract.action.Enable();
        actionDrop.action.Enable();
    }

    void Update()
    {
        //Si estoy cogiendo el objeto, actualizo mi animacion de coger objeto
        if (picking)
        {
            UpdatePickUp();
        }
        //Si pulso coger y no tengo objeto, intento coger objeto
        else if (actionInteract.action.WasPressedThisFrame() && ownObject == null)
        {
            TryPickUp();
        }
        //Si pulso drop y tengo objeto, este vuelve a la posicion inicial
        else if (actionDrop.action.WasPressedThisFrame() && ownObject != null)
        {
            DropObject();
        }
        //Si etsoy con objeto, actualizo animacion texting
        else if (ownObject != null)
        {
            UpdateTexting();
        }

        debugTimer -= Time.deltaTime;
    }

    void TryPickUp()
    {
        debugTimer = 2f;

        if (pMovement.state != PlayerState.Ground)
        {
            return;
        }
        //Busco objetos cercanos que llegue
        Vector3 center = transform.position + transform.forward * pickForward + Vector3.up * pickHeight;
        Collider[] hits = Physics.OverlapSphere(center, pickRadius, objectMask);
        if (hits.Length == 0)
        {
            return;
        } 

        //Selecciono el primer objeto interactuable cercano
        target = hits[0].GetComponentInParent<InteractableObject>();
        if (target == null)
        {
            return;
        }

        //Giro el personaje en direccion al objeto
        Vector3 dir = target.transform.position - transform.position;
        dir.y = 0;
        transform.forward = dir;

        reachPoint = target.transform.position;

        //Empieza la animacion y quito control al player
        animator.SetFloat("Speed", 0);
        animator.SetTrigger("PickUp");
        pMovement.state = PlayerState.PickingUp;
        picking = true;
    }

    void DropObject()
    {
        ownObject.PositionReset();

        ownObject = null;
        textingWeight = 0;
        animator.SetBool("Texting", false);
    }

    void UpdatePickUp()
    {
        //saco informacion de la animacion actual
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        float time = info.normalizedTime;

        if (target != null)
        {
            if (!info.IsName("Picking Up"))
            {
                return;
            }

            //miro cuanta distancia esta de la tablet
            pickUpWeight = Mathf.Clamp01(time / grabTime);

            //Si estoy agarro el objeto
            if (time >= grabTime)
            {
                target.Grab(rightHand);
                ownObject = target;
                target = null;
            }
            return;
        }

        //Vuevlo la mano a la animacion
        pickUpWeight = Mathf.MoveTowards(pickUpWeight, 0, Time.deltaTime * 1f);

        //devuelvo el control al player cuando termino la animacion
        if (!info.IsName("Picking Up"))
        {
            picking = false;
            pMovement.ResumeGround();
        }
    }

    void UpdateTexting()
    {
        Vector3 velocity = characterController.velocity;
        velocity.y = 0;

        bool canText = false;

        
        if (pMovement.state == PlayerState.Ground && velocity.magnitude < 2.5f)
        {
            canText = true;
        }

        //Si no estoy corriendo y estoy en e suelo, pongo la animacion de texting
        if (canText)
        {
            ownObject.MoveTo(holdPoint);
            //muevo las manos y cabeza hacia el objeto
            textingWeight = Mathf.MoveTowards(textingWeight, 1, Time.deltaTime * 3f);
        }
        else
        {
            ownObject.MoveTo(backPoint);
            textingWeight = 0;
        }

        animator.SetBool("Texting", canText);
    }

    void OnAnimatorIK(int layer)
    {
        //mientras estoy cogiendo el objeto indico la posicion y cuanto tiene que moverse
        if (picking)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, pickUpWeight);
            animator.SetIKPosition(AvatarIKGoal.RightHand, reachPoint);
            return;
        }

        //si no tengo objeto o no lo estoy usando -> no hago nada
        if (ownObject == null || textingWeight <= 0)
        {
            return;
        }

        //muevo las manos hasta las posiciones y la cabeza hacia mirar el objeto
        SetHandIK(AvatarIKGoal.LeftHand, ownObject.gripL);
        SetHandIK(AvatarIKGoal.RightHand, ownObject.gripR);

        animator.SetLookAtWeight(textingWeight);
        animator.SetLookAtPosition(ownObject.transform.position);
    }

    //muevo y roto las manos para un punto
    void SetHandIK(AvatarIKGoal hand, Transform grip)
    {
        animator.SetIKPositionWeight(hand, textingWeight);
        animator.SetIKRotationWeight(hand, textingWeight);
        animator.SetIKPosition(hand, grip.position);
        animator.SetIKRotation(hand, grip.rotation);
    }


    void OnDrawGizmos()
    {
        if (debugTimer >= 0)
        {
            Gizmos.color = Color.yellow;

            Vector3 center = transform.position + transform.forward * pickForward + Vector3.up * pickHeight;
            Gizmos.DrawWireSphere(center, pickRadius);
        }
    }
}

