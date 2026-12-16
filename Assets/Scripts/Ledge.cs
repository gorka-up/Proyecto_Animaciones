using UnityEngine;

public class Ledge : MonoBehaviour
{
    [SerializeField] public Transform leftLimit;
    [SerializeField] public Transform rightLimit;

    //Da la direccion de mi borde D ---> I
    public Vector3 BorderDirection
    {
        get { return (rightLimit.position - leftLimit.position).normalized; }
    }

    //Saco el punto mas cercado de una posicion sin pasarme de los limites
    public Vector3 ClosestPoint(Vector3 position)
    {
        Vector3 edgeStart = leftLimit.position;
        Vector3 edge = rightLimit.position - edgeStart;

        //cuanto estoy respecto al los bordes (0 Izquierda / 1 Derecha)
        float edgePos = Vector3.Dot(position - edgeStart, edge) / edge.sqrMagnitude;
        edgePos = Mathf.Clamp01(edgePos);

        return edgeStart + edge * edgePos;
    }
}