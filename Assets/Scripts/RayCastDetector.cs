using UnityEngine;
using UnityEngine.Events;

public class RayCastDetector : MonoBehaviour
{
    public Transform origen;
    public float distanciaRayo = 10f;
    public LayerMask layerDeteccion;
    public float anguloVision = 120f;
    public float radioCercania = 2.5f;
    public LayerMask layerObstaculos = ~0;
    public float intervaloDeteccion = 0.1f;

    [SerializeField]
    private Transform _objetoDetectado;
    public Transform objetoDetectado
    {
        get{return _objetoDetectado;}
        set
        {
            if(value == _objetoDetectado) return;

            _objetoDetectado = value;

            if(_objetoDetectado != null)
                alDetectarObjeto.Invoke(_objetoDetectado);
        }
    }

    public Transform ultimoDetectado;

    public UnityEvent<Transform> alDetectarObjeto;

    private float siguienteDeteccion = 0f;
    private readonly Collider[] encontrados = new Collider[8];

    void Update()
    {
        if(Time.time < siguienteDeteccion) return;
        siguienteDeteccion = Time.time + intervaloDeteccion;

        Vector3 posOrigen = origen.position;
        Transform detectado = null;

        int cantidad = Physics.OverlapSphereNonAlloc(posOrigen, distanciaRayo, encontrados, layerDeteccion, QueryTriggerInteraction.Ignore);
        for(int i = 0; i < cantidad; i++)
        {
            Collider col = encontrados[i];
            if(col.transform.IsChildOf(transform)) continue;

            Vector3 punto = col.bounds.center;
            Vector3 direccion = punto - posOrigen;
            float distanciaObjeto = direccion.magnitude;
            if(distanciaObjeto < 0.01f) continue;

            Vector3 direccionPlana = Vector3.ProjectOnPlane(direccion, Vector3.up);
            bool estaCerca = distanciaObjeto <= radioCercania;
            if(estaCerca == false && Vector3.Angle(transform.forward, direccionPlana) > anguloVision * 0.5f) continue;

            if(Physics.Raycast(posOrigen, direccion / distanciaObjeto, distanciaObjeto, layerObstaculos, QueryTriggerInteraction.Ignore))
            {
                Debug.DrawLine(posOrigen, punto, Color.green, intervaloDeteccion);
                continue;
            }

            Debug.DrawLine(posOrigen, punto, Color.red, intervaloDeteccion);
            detectado = col.transform;
            break;
        }

        objetoDetectado = detectado;
        if(detectado != null)
            ultimoDetectado = detectado;
    }

    public void Log(string mensaje)
    {
        Debug.Log(mensaje);
    }
}
