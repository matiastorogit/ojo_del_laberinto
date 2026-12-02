using UnityEngine;

public class ControladorNieblaSuelo : MonoBehaviour
{
    public Transform objetivo;
    public float alturaSuelo = 0.15f;
    public float distanciaSalto = 15f;
    public float tiempoRelleno = 12f;

    private ParticleSystem[] sistemas;
    private Vector3 ultimaPosicion;

    void Start()
    {
        if(objetivo == null)
        {
            ControladorJugador jugador = FindFirstObjectByType<ControladorJugador>();
            if(jugador != null)
                objetivo = jugador.transform;
        }

        sistemas = GetComponentsInChildren<ParticleSystem>();
        Seguir();
        ultimaPosicion = transform.position;
        Rellenar();
    }

    void LateUpdate()
    {
        Seguir();

        if(Vector3.Distance(transform.position, ultimaPosicion) > distanciaSalto)
            Rellenar();
        ultimaPosicion = transform.position;
    }

    private void Seguir()
    {
        if(objetivo == null) return;

        transform.position = new Vector3(objetivo.position.x, alturaSuelo, objetivo.position.z);
    }

    private void Rellenar()
    {
        if(sistemas == null) return;

        foreach(ParticleSystem sistema in sistemas)
        {
            sistema.Simulate(tiempoRelleno, false, true);
            sistema.Play(false);
        }
    }
}
