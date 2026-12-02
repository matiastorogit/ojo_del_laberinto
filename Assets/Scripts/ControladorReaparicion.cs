using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class ControladorReaparicion : MonoBehaviour
{
    [Header("Tiempos desde la muerte")]
    public float tiempoDesaparicion = 60f;
    public float tiempoReaparicion = 72f;
    public float tiempoDesaparicionRapida = 3.5f;
    public float tiempoReaparicionRapida = 5f;

    [Header("Desaparicion")]
    public float profundidadHundimiento = 0.8f;
    public float duracionHundimiento = 1.5f;

    [Header("Reaparicion")]
    public float distanciaMinimaJugador = 12f;
    public float esperaSiJugadorCerca = 2f;

    [Header("Referencias")]
    public MobController mob;
    public DemoControladorEstadisticas estadisticas;
    public DemoObjetivo objetivo;
    public DemoInventario inventario;
    public RayCastDetector detector;
    public Collider colliderCuerpo;

    public UnityEvent alDesaparecer;
    public UnityEvent alReaparecer;

    private Renderer[] renderers;
    private bool[] estadoRenderers;
    private Coroutine rutina;
    private Transform jugador;
    private bool muerteRapida = false;

    void Awake()
    {
        if(mob == null) mob = GetComponent<MobController>();
        if(estadisticas == null) estadisticas = GetComponent<DemoControladorEstadisticas>();
        if(objetivo == null) objetivo = GetComponent<DemoObjetivo>();
        if(inventario == null) inventario = GetComponent<DemoInventario>();
        if(detector == null) detector = GetComponent<RayCastDetector>();
        if(colliderCuerpo == null) colliderCuerpo = GetComponent<Collider>();

        renderers = GetComponentsInChildren<Renderer>(true);
    }

    public void MarcarMuerteRapida()
    {
        muerteRapida = true;
    }

    public void IniciarReaparicion()
    {
        if(rutina != null)
            StopCoroutine(rutina);
        rutina = StartCoroutine(_Reaparicion());
    }

    IEnumerator _Reaparicion()
    {
        float inicio = Time.time;
        float desaparicion = muerteRapida == true ? tiempoDesaparicionRapida : tiempoDesaparicion;
        float reaparicion = muerteRapida == true ? tiempoReaparicionRapida : tiempoReaparicion;
        muerteRapida = false;

        yield return new WaitForSeconds(Mathf.Max(0f, desaparicion - duracionHundimiento));

        if(mob.agente != null)
            mob.agente.enabled = false;

        Vector3 desde = transform.position;
        Vector3 hasta = desde + Vector3.down * profundidadHundimiento;
        float tiempo = 0f;
        while(tiempo < duracionHundimiento)
        {
            tiempo += Time.deltaTime;
            transform.position = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, tiempo / duracionHundimiento));
            yield return null;
        }
        MostrarCuerpo(false);
        alDesaparecer.Invoke();

        yield return new WaitForSeconds(Mathf.Max(0f, reaparicion - (Time.time - inicio)));

        int indice = IndicePuntoMasLejano();
        while(indice >= 0 && DistanciaAlJugador(mob.posPatrulla[indice].position) < distanciaMinimaJugador)
        {
            yield return new WaitForSeconds(esperaSiJugadorCerca);
            indice = IndicePuntoMasLejano();
        }

        Revivir(indice);
        rutina = null;
    }

    private void Revivir(int indice)
    {
        Vector3 posicion = indice >= 0 ? mob.posPatrulla[indice].position : transform.position + Vector3.up * profundidadHundimiento;

        estadisticas.Revivir();
        objetivo.danioRecibido = 0f;
        objetivo.esGolpeado = false;

        foreach(DemoItem item in inventario.listaInventario)
        {
            if(item == null) continue;

            item.DesactivarItem();
            DemoArma arma = item as DemoArma;
            if(arma != null)
                arma.SetDanioActivo(false);
            Collider colliderArma = item.GetComponent<Collider>();
            if(colliderArma != null)
                colliderArma.enabled = true;
        }

        if(colliderCuerpo != null)
            colliderCuerpo.enabled = true;
        if(detector != null)
        {
            detector.enabled = true;
            detector.objetoDetectado = null;
        }

        transform.position = posicion;
        if(indice >= 0 && mob.posPatrulla.Count > 1)
        {
            Vector3 direccion = mob.posPatrulla[(indice + 1) % mob.posPatrulla.Count].position - posicion;
            direccion.y = 0f;
            if(direccion.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(direccion);
        }

        mob.animatorMob.Rebind();
        mob.animatorMob.Update(0f);
        MostrarCuerpo(true);

        mob.Reaparecer(posicion, indice);
        alReaparecer.Invoke();
    }

    private int IndicePuntoMasLejano()
    {
        if(mob.posPatrulla == null || mob.posPatrulla.Count == 0) return -1;

        int mejor = 0;
        float mejorDistancia = -1f;
        for(int i = 0; i < mob.posPatrulla.Count; i++)
        {
            float distancia = DistanciaAlJugador(mob.posPatrulla[i].position);
            if(distancia > mejorDistancia)
            {
                mejorDistancia = distancia;
                mejor = i;
            }
        }
        return mejor;
    }

    private float DistanciaAlJugador(Vector3 punto)
    {
        if(jugador == null)
        {
            ControladorJugador controlador = FindFirstObjectByType<ControladorJugador>();
            if(controlador == null) return float.MaxValue;
            jugador = controlador.transform;
        }

        NavMeshPath camino = new NavMeshPath();
        if(NavMesh.CalculatePath(jugador.position, punto, NavMesh.AllAreas, camino) && camino.status == NavMeshPathStatus.PathComplete)
        {
            float largo = 0f;
            for(int i = 1; i < camino.corners.Length; i++)
                largo += Vector3.Distance(camino.corners[i - 1], camino.corners[i]);
            return largo;
        }
        return Vector3.Distance(jugador.position, punto);
    }

    private void MostrarCuerpo(bool mostrar)
    {
        if(mostrar == false)
        {
            estadoRenderers = new bool[renderers.Length];
            for(int i = 0; i < renderers.Length; i++)
            {
                if(renderers[i] == null) continue;
                estadoRenderers[i] = renderers[i].enabled;
                renderers[i].enabled = false;
            }
            return;
        }

        for(int i = 0; i < renderers.Length; i++)
        {
            if(renderers[i] == null) continue;
            renderers[i].enabled = estadoRenderers == null || estadoRenderers[i];
        }
    }
}
