using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class ControladorFeedbackGolpe : MonoBehaviour
{
    [Header("Destello")]
    public Material materialDestello;
    public float duracionDestello = 0.1f;

    [Header("Pausa de golpe")]
    public float duracionPausa = 0.07f;
    public float escalaTiempoPausa = 0.05f;

    [Header("Sonido")]
    public AudioSource audioGolpe;
    public List<AudioClip> sonidosGolpe;

    [Header("Particulas")]
    public GameObject prefabParticulas;
    public Transform puntoParticulas;

    [Header("Retroceso")]
    public NavMeshAgent agente;
    public Transform atacante;
    public float distanciaRetroceso = 0.4f;
    public float duracionRetroceso = 0.12f;

    [Header("Camara")]
    public CinemachineImpulseSource impulso;
    public float fuerzaImpulso = 0.3f;

    [Header("Pantalla")]
    public Graphic imagenPantalla;
    public float alfaPantalla = 0.35f;
    public float duracionPantalla = 0.35f;

    private static bool pausaActiva = false;
    private Renderer[] renderers;
    private Material[][] materialesOriginales;
    private Material[][] materialesDestello;
    private bool destelloActivo = false;

    void Awake()
    {
        List<Renderer> lista = new List<Renderer>();
        foreach(Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if(r is ParticleSystemRenderer) continue;
            lista.Add(r);
        }
        renderers = lista.ToArray();

        materialesOriginales = new Material[renderers.Length][];
        materialesDestello = new Material[renderers.Length][];
        for(int i = 0; i < renderers.Length; i++)
        {
            materialesOriginales[i] = renderers[i].sharedMaterials;
            materialesDestello[i] = new Material[materialesOriginales[i].Length];
            for(int j = 0; j < materialesDestello[i].Length; j++)
                materialesDestello[i][j] = materialDestello;
        }

        if(imagenPantalla != null)
        {
            Color color = imagenPantalla.color;
            color.a = 0f;
            imagenPantalla.color = color;
        }
    }

    public void MostrarGolpeSinPausa()
    {
        float pausa = duracionPausa;
        duracionPausa = 0f;
        MostrarGolpe();
        duracionPausa = pausa;
    }

    public void MostrarGolpe()
    {
        if(materialDestello != null && destelloActivo == false)
            StartCoroutine(_Destello());

        if(duracionPausa > 0f && pausaActiva == false)
            StartCoroutine(_PausaGolpe());

        if(audioGolpe != null && sonidosGolpe != null && sonidosGolpe.Count > 0)
            audioGolpe.PlayOneShot(sonidosGolpe[Random.Range(0, sonidosGolpe.Count)]);

        if(prefabParticulas != null)
        {
            Transform punto = puntoParticulas != null ? puntoParticulas : transform;
            GameObject particulas = Instantiate(prefabParticulas, punto.position, Quaternion.LookRotation(DireccionRetroceso()));
            Destroy(particulas, 2f);
        }

        if(agente != null && atacante == null)
        {
            ControladorJugador jugador = FindFirstObjectByType<ControladorJugador>();
            if(jugador != null)
                atacante = jugador.transform;
        }

        if(agente != null && atacante != null)
            StartCoroutine(_Retroceso());

        if(impulso != null)
            impulso.GenerateImpulseWithForce(fuerzaImpulso);

        if(imagenPantalla != null)
            StartCoroutine(_DestelloPantalla());
    }

    private Vector3 DireccionRetroceso()
    {
        if(atacante == null) return -transform.forward;

        Vector3 direccion = transform.position - atacante.position;
        direccion.y = 0f;
        if(direccion.sqrMagnitude < 0.0001f) return -transform.forward;
        return direccion.normalized;
    }

    IEnumerator _Destello()
    {
        destelloActivo = true;
        for(int i = 0; i < renderers.Length; i++)
            if(renderers[i] != null) renderers[i].sharedMaterials = materialesDestello[i];

        yield return new WaitForSecondsRealtime(duracionDestello);

        for(int i = 0; i < renderers.Length; i++)
            if(renderers[i] != null) renderers[i].sharedMaterials = materialesOriginales[i];
        destelloActivo = false;
    }

    IEnumerator _PausaGolpe()
    {
        pausaActiva = true;
        Time.timeScale = escalaTiempoPausa;
        yield return new WaitForSecondsRealtime(duracionPausa);
        if(MenuJuego.MenuAbierto == false)
            Time.timeScale = 1f;
        pausaActiva = false;
    }

    IEnumerator _Retroceso()
    {
        Vector3 direccion = DireccionRetroceso();
        float tiempo = 0f;
        while(tiempo < duracionRetroceso)
        {
            float paso = Time.deltaTime;
            if(agente.enabled == true && agente.isOnNavMesh == true)
                agente.Move(direccion * distanciaRetroceso * paso / duracionRetroceso);
            tiempo += paso;
            yield return null;
        }
    }

    IEnumerator _DestelloPantalla()
    {
        Color color = imagenPantalla.color;
        float tiempo = 0f;
        while(tiempo < duracionPantalla)
        {
            color.a = Mathf.Lerp(alfaPantalla, 0f, tiempo / duracionPantalla);
            imagenPantalla.color = color;
            tiempo += Time.unscaledDeltaTime;
            yield return null;
        }
        color.a = 0f;
        imagenPantalla.color = color;
    }

    void OnDisable()
    {
        if(pausaActiva == true)
        {
            if(MenuJuego.MenuAbierto == false)
                Time.timeScale = 1f;
            pausaActiva = false;
        }
    }
}
