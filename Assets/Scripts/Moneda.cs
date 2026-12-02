using UnityEngine;

public class Moneda : MonoBehaviour
{
    public int puntos = 10;
    [SerializeField]
    private float velocidadGiro = 1f;

    public Animator animatorMoneda;
    public string tagBuscado;
    public AudioSource sonido;
    public ControladorPuntaje controladorPuntaje;
    public bool obtenida = false;
    public float tiempoDestruccion = 3f;

    void Start()
    {
    }

    void Update()
    {
    }
    
    void OnCollisionEnter(Collision collision)
    {
        Debug.Log("UN OBJETO COLISIONO CONMIGO: " + collision.gameObject.name);

        if(collision.gameObject.GetComponent<ControladorBolaPeso>() != null)
        {
            Debug.Log("Es el objeto que buscaba! ✅");
            Debug.Log("Me hace una cantidad de daño: -" + collision.gameObject.GetComponent<ControladorBolaPeso>().danio);
        }
        else
            Debug.Log("NO es el objeto que buscaba! ❌");
    }

    void OnCollisionStay(Collision collision)
    {
        Debug.Log("OnCollisionStay -> UN OBJETO COLISIONO CONMIGO: " + collision.gameObject.name);
    }

    void OnCollisionExit(Collision collision)
    {
        Debug.Log("OnCollisionEXIT -> UN OBJETO DEJO DE COLISIONAR CONMIGO: " + collision.gameObject.name);
    }

    void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == tagBuscado)
        {
            Debug.Log("ME OBTUVO EL OBJETO " + other.gameObject.name);
            ObtenerMoneda();
        }
    }

    public void ObtenerMoneda()
    {
        if(obtenida == true) return;

        obtenida = true;
        animatorMoneda.SetTrigger("obtencion");

        if(controladorPuntaje == null)
            controladorPuntaje = FindFirstObjectByType<ControladorPuntaje>();

        if(controladorPuntaje != null)
        {
            controladorPuntaje.SumarPuntos(puntos);
            controladorPuntaje.ContarMoneda();
        }

        Destroy(this.gameObject, tiempoDestruccion);
    }

    public void ReproduceSonido(AudioClip clipSonido)
    {
        sonido.clip = clipSonido;
        sonido.Play();
    }
}
