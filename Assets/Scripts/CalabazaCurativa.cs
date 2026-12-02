using System.Collections;
using UnityEngine;

public class CalabazaCurativa : MonoBehaviour
{
    public float curacion = 35f;
    [Tooltip("Distancia a la que el jugador recoge la calabaza si se quedo esperando en el cofre.")]
    public float radioRecoger = 2f;
    public Animator animator;
    public AudioSource audioCuracion;
    public AudioClip sonidoCuracion;
    public Light brillo;
    public float tiempoDestruccion = 3.5f;
    [Tooltip("Altura (local, sobre el punto del cofre) a la que sube mientras espera a que el jugador la necesite.")]
    public float alturaEsperando = 0.3f;

    public bool Consumida { get; private set; }

    private bool disponible;
    private ControladorJugador jugador;
    private DemoControladorEstadisticas estadisticas;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (audioCuracion == null) audioCuracion = GetComponent<AudioSource>();
        if (brillo == null) brillo = GetComponentInChildren<Light>(true);
    }

    public void Aparecer()
    {
        if (Consumida) return;

        gameObject.SetActive(true);
        disponible = true;
        BuscarJugador();

        if (PuedeCurar())
        {
            Consumir();
        }
        else
        {
            StartCoroutine(_Asomar());
            if (estadisticas != null && estadisticas.SaludCompleta)
                Avisar("Tienes la vida al máximo. La calabaza verde te esperará en el cofre.");
        }
    }

    private IEnumerator _Asomar()
    {
        Vector3 inicio = transform.localPosition;
        Vector3 destino = new Vector3(inicio.x, alturaEsperando, inicio.z);
        for (float t = 0f; t < 0.5f && Consumida == false; t += Time.deltaTime)
        {
            transform.localPosition = Vector3.Lerp(inicio, destino, Mathf.SmoothStep(0f, 1f, t / 0.5f));
            yield return null;
        }
        if (Consumida == false) transform.localPosition = destino;
    }

    private void Update()
    {
        if (disponible == false || Consumida) return;
        if (jugador == null) BuscarJugador();
        if (jugador == null) return;

        Vector3 diferencia = jugador.transform.position - transform.position;
        diferencia.y = 0f;
        if (diferencia.magnitude <= radioRecoger && PuedeCurar()) Consumir();
    }

    private void BuscarJugador()
    {
        jugador = FindFirstObjectByType<ControladorJugador>();
        if (jugador == null) return;

        estadisticas = jugador.estadisticas != null ? jugador.estadisticas : jugador.GetComponent<DemoControladorEstadisticas>();
    }

    private bool PuedeCurar()
    {
        return jugador != null && jugador.estaMuerto == false && estadisticas != null
               && estadisticas.estaVivo && estadisticas.SaludCompleta == false;
    }

    private void Consumir()
    {
        Consumida = true;
        float curado = estadisticas.Curar(curacion);

        if (animator != null) animator.SetTrigger("obtencion");
        if (audioCuracion != null && sonidoCuracion != null) audioCuracion.PlayOneShot(sonidoCuracion);
        Avisar($"+{Mathf.RoundToInt(curado)} de vida");

        if (brillo != null) StartCoroutine(_ApagarBrillo());
        Destroy(gameObject, tiempoDestruccion);
    }

    private IEnumerator _ApagarBrillo()
    {
        float inicial = brillo.intensity;
        for (float t = 0f; t < tiempoDestruccion; t += Time.deltaTime)
        {
            float k = t / tiempoDestruccion;
            brillo.intensity = inicial * (k < 0.15f ? 1f + k / 0.15f : 2f * (1f - (k - 0.15f) / 0.85f));
            yield return null;
        }
        brillo.intensity = 0f;
    }

    public void ReproduceSonido(AudioClip clip)
    {
    }

    private static void Avisar(string texto)
    {
        if (MenuJuego.Instancia != null) MenuJuego.Instancia.MostrarAviso(texto);
    }
}
