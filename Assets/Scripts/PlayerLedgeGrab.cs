using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLedgeGrab : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InputActionReference actionMove;
    [SerializeField] private InputActionReference actionJump;
    [SerializeField] private Animator animator;

    [Header("Settings")]
    [SerializeField] private float detectHeight = 1.9f;
    [SerializeField] private float detectForward = 0.4f;
    [SerializeField] private float detectRadius = 0.3f;
    [SerializeField] private LayerMask ledgeMask;

    [Header("Hanging")]
    [SerializeField] private float hangHeight = 2f;
    [SerializeField] private float wallDistance = 0.35f;
    [SerializeField] private float moveSpeed = 1f;
    //distancia qu ese ponene las manos desde mi edgePoint
    [SerializeField] private float handSpacing = 0.25f;
    //Para no agarrarme el mismo frame
    [SerializeField] private float regrabDelay = 0.5f;

    PlayerMovement pMovement;
    Ledge ledge;

    //Mi agarre actual
    Vector3 edgePoint;

    float regrabTimer;
    float handWeight;

    //Si mi animacion se machado con el punto de salida de la subida
    bool climbMatched;

    void Start()
    {
        pMovement = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        regrabTimer -= Time.deltaTime;

        //Si estoy en el aire y ha pasado el timer me puedo agarrar
        if (pMovement.state == PlayerState.Airborne && regrabTimer <= 0)
        {
            TryGrab();
        }
        //Si estoy haging actualizo la animacion de haging
        else if (pMovement.state == PlayerState.Hanging)
        {
            UpdateHanging();
        }
        //Si estoy climbing actualizo la animacion de climbing
        else if (pMovement.state == PlayerState.Climbing)
        {
            UpdateClimbing();
        }
    }

    void TryGrab()
    {
        //Busco objetos cercanos que llegue
        Vector3 center = transform.position + Vector3.up * detectHeight + transform.forward * detectForward;
        Collider[] hits = Physics.OverlapSphere(center, detectRadius, ledgeMask);
        if (hits.Length == 0)
        {
            return;
        }

        //Selecciono el primer borde
        Ledge found = hits[0].GetComponentInParent<Ledge>();
        if (found == null)
        {
            return;
        }

        //Me agarro y empiezo la animacion
        ledge = found;
        edgePoint = ledge.ClosestPoint(center);
        pMovement.StartHanging();
        animator.SetBool("Hanging", true);
        PlaceOnLedge();
        handWeight = 1;
    }

    void UpdateHanging()
    {
        //A = -1 / D = 1
        Vector2 input = actionMove.action.ReadValue<Vector2>();

        //Si estoy colgdao y salto, subo
        if (actionJump.action.WasPressedThisFrame())
        {
            climbMatched = false;
            pMovement.state = PlayerState.Climbing;
            animator.applyRootMotion = true;
            animator.SetBool("Hanging", false);
            animator.SetTrigger("Climb");
            return;
        }

        //Si pulso S me bajo
        if (Keyboard.current.sKey.wasPressedThisFrame)
        {
            animator.SetBool("Hanging", false);
            handWeight = 0;
            regrabTimer = regrabDelay;

            pMovement.ResumeAir();
            return;
        }

        //Miro hacia donde me quiero mover
        Vector3 moveDir = edgePoint + ledge.BorderDirection * input.x * moveSpeed * Time.deltaTime;

        //compruebo que no se salga y si se sale lo igualo al limite
        Vector3 limited = ledge.ClosestPoint(moveDir);
        bool inLimit = false;
        if (Vector3.Distance(moveDir, limited) > 0.001f)
        {
            inLimit = true;
        }

        //Muevo el personaje
        edgePoint = limited;
        PlaceOnLedge();

        //aplico la animacion de la direccion correspondiente
        //Si estoy en el limite me quedo Hanging Idle
        float shimmy = input.x;
        if (inLimit)
        {
            shimmy = 0;
        }
        animator.SetFloat("ShimmyDir", shimmy, 0.1f, Time.deltaTime);
    }

    void UpdateClimbing()
    {
        //Las manos se van soltando del borde
        handWeight = Mathf.MoveTowards(handWeight, 0, Time.deltaTime * 2f);

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

        //Compruebo si todavia estoy en la transicion de subri y ya he hecho el ajute
        if (!climbMatched && info.IsName("Braced Hang To Crouch") && !animator.IsInTransition(0))
        {
            Vector3 targetPos = edgePoint + ledge.transform.forward * 0.3f;

            animator.MatchTarget(
                targetPos,                                  //posicion objetivo
                transform.rotation,                         //rotacion objetivo
                AvatarTarget.Root,                          //que parta del cuerpo tiene que acabar ahi
                new MatchTargetWeightMask(Vector3.one, 0f), //que vamos a ajustar 
                info.normalizedTime,                        //desde este momento
                0.9f);                                      //Hasta que porcentaje de animacion (90%)

            climbMatched = true;
        }

        //si se termina la animacion paso a andar o idle
        if (info.IsName("Locomotion"))
        {
            animator.applyRootMotion = false;
            pMovement.ResumeGround();
        }
    }

    void OnAnimatorIK(int layer)
    {
        if (ledge == null || handWeight <= 0)
        {
            return;
        }

        //Si no estoy en lass animaciones que lo requieran me salgo
        if (pMovement.state != PlayerState.Hanging && pMovement.state != PlayerState.Climbing)
        {
            return;
        }

        //Una mano a cada lado del punto de agarre
        Vector3 leftHand = edgePoint - ledge.BorderDirection * handSpacing;
        Vector3 rightHand = edgePoint + ledge.BorderDirection * handSpacing;

        SetHandIK(AvatarIKGoal.LeftHand, leftHand);
        SetHandIK(AvatarIKGoal.RightHand, rightHand);
    }

    //muevo las manos para un punto
    void SetHandIK(AvatarIKGoal hand, Vector3 position)
    {
        animator.SetIKPositionWeight(hand, handWeight);
        animator.SetIKPosition(hand, position);
    }

    void PlaceOnLedge()
    {
        transform.rotation = Quaternion.LookRotation(ledge.transform.forward);
        transform.position = edgePoint - ledge.transform.forward * wallDistance - Vector3.up * hangHeight;
    }

    void OnDrawGizmos()
    {
            Gizmos.color = Color.yellow;

        Vector3 center = transform.position + Vector3.up * detectHeight + transform.forward * detectForward;
        Gizmos.DrawWireSphere(center, detectRadius);
    }
}
