using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.Events;

public class MobController : MonoBehaviour
{
    public NavMeshAgent agente;
    public Estado estado = Estado.idle;
    public Comportamiento comportamiento = Comportamiento.APuntoObjetivo;
    [SerializeField]
    private Transform _target;
    public Transform target
    {
        get{return _target;}
        set
        {
            if(value != null && value != _target)
            {
                _target = value;

                alCambiarObjetivo.Invoke(_target);

                switch(comportamiento)
                {
                    case Comportamiento.APuntoObjetivo:
                        MandarAPuntoObjetivo();
                        break;
                    case Comportamiento.Seguidor:
                        SeguirObjetivo();
                        break;
                }
            }
        }
    }
    public Animator animatorMob;
    public float velocidad = 0f;
    public float distancia = 100f;
    public float toleranciaDist = 1f;
    public bool patrullarEnStart = false;
    [SerializeField]
    private bool _llegoDestino;
    public bool llegoDestino
    {
        get{return _llegoDestino;}
        set
        {
            if(value != _llegoDestino)
            {
                _llegoDestino = value;

                if(_llegoDestino == true)
                    alLlegarDestino.Invoke(target);
            }
        }
    }

    public AudioSource audioAtaque;
    public float velocidadGiro = 540f;
    public float velocidadPersecucion = 3.5f;
    public float distanciaFrenado = 1.5f;
    public float tiempoRecuperacion = 0.6f;
    public float faseGiroAtaque = 0.28f;

    [Header("Patrulla")]
    public float velocidadPatrulla = 1.8f;
    public float esperaMinimaPatrulla = 1.5f;
    public float esperaMaximaPatrulla = 3.5f;
    public float anguloVistazo = 60f;
    public float tiempoMaximoTramo = 20f;
    public int indicePatrulla = 0;

    [Header("Deteccion")]
    public RayCastDetector detector;
    public float tiempoAlerta = 0.45f;
    public float tiempoOlvido = 4f;
    public float distanciaMaximaPersecucion = 18f;
    public float tiempoBusqueda = 3f;
    public float tiempoIgnorarTrasAbandonar = 3f;
    public TMP_Text indicadorAlerta;
    public float alturaIndicador = 0.6f;
    public Vector3 ultimaPosicionConocida;

    public List<Transform> posPatrulla;

    public UnityEvent<Transform> alCambiarObjetivo;
    public UnityEvent<Transform> alLlegarDestino;
    public UnityEvent alAlertarse;
    public UnityEvent alPerderObjetivo;

    private Vector3 centroPatrulla;
    private Vector3 destinoActual;
    private float ignorarHasta = 0f;
    private bool perdioObjetivo = false;
    private Coroutine rutinaIndicador;
    private Vector3 escalaIndicador = Vector3.one;

    void Start()
    {
        if(detector == null)
            detector = GetComponent<RayCastDetector>();
        if(indicadorAlerta != null)
            escalaIndicador = indicadorAlerta.transform.localScale;

        centroPatrulla = CalcularCentroPatrulla();
        MostrarIndicador("");

        if(comportamiento == Comportamiento.Hostil)
            StartCoroutine(_Cerebro());
        else if(patrullarEnStart == true)
            Patrullar();
    }

    void Update()
    {
        velocidad = agente.velocity.magnitude;
        animatorMob.SetFloat("Speed", velocidad, 0.1f, Time.deltaTime);

        if(target != null)
            distancia = DistanciaPlana(target.position);

        if(estado == Estado.atacando && target != null && PuedeGirarEnAtaque() == true)
            MirarObjetivo();
    }

    void LateUpdate()
    {
        if(indicadorAlerta == null || indicadorAlerta.gameObject.activeSelf == false) return;
        if(Camera.main == null) return;

        if(detector != null && detector.origen != null)
            indicadorAlerta.transform.position = detector.origen.position + Vector3.up * alturaIndicador;
        indicadorAlerta.transform.rotation = Quaternion.LookRotation(indicadorAlerta.transform.position - Camera.main.transform.position);
    }

    IEnumerator _Cerebro()
    {
        yield return null;

        while(true)
        {
            if(target == null)
                yield return StartCoroutine(_Patrullar());

            if(target == null)
            {
                yield return null;
                continue;
            }

            yield return StartCoroutine(_Alertarse());
            yield return StartCoroutine(_Combatir());

            if(target == null && perdioObjetivo == true)
                yield return StartCoroutine(_Buscar());

            if(target == null)
                indicePatrulla = IndicePatrullaMasCercano();
        }
    }

    private bool BuscarObjetivoVisible()
    {
        if(comportamiento != Comportamiento.Hostil) return false;
        if(target != null) return true;
        if(detector == null || detector.objetoDetectado == null) return false;
        if(Time.time < ignorarHasta) return false;
        if(EstaVivo(detector.objetoDetectado) == false) return false;

        target = detector.objetoDetectado;
        return true;
    }

    private bool EstaVivo(Transform objetivo)
    {
        DemoControladorEstadisticas estadisticas = objetivo.GetComponent<DemoControladorEstadisticas>();
        return estadisticas == null || estadisticas.estaVivo == true;
    }

    IEnumerator _Alertarse()
    {
        estado = Estado.alerta;
        ultimaPosicionConocida = target.position;
        agente.isStopped = true;
        agente.velocity = Vector3.zero;
        MostrarIndicador("!", 1.2f);
        alAlertarse.Invoke();

        float tiempo = 0f;
        while(tiempo < tiempoAlerta && target != null)
        {
            MirarObjetivo();
            tiempo += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator _Combatir()
    {
        perdioObjetivo = false;
        float tiempoSinVer = 0f;
        agente.stoppingDistance = Mathf.Max(0.1f, toleranciaDist - 0.15f);

        while(target != null)
        {
            if(EstaVivo(target) == false)
            {
                OlvidarObjetivo();
                yield break;
            }

            bool visible = detector == null || detector.objetoDetectado == target;
            if(visible == true)
            {
                tiempoSinVer = 0f;
                ultimaPosicionConocida = target.position;
            }
            else
                tiempoSinVer += Time.deltaTime;

            if(DistanciaAPatrulla() > distanciaMaximaPersecucion && distancia > toleranciaDist * 2f)
            {
                ignorarHasta = Time.time + tiempoIgnorarTrasAbandonar;
                OlvidarObjetivo();
                yield break;
            }

            if(tiempoSinVer > tiempoOlvido || (visible == false && DistanciaPlana(ultimaPosicionConocida) < 1.2f))
            {
                perdioObjetivo = true;
                OlvidarObjetivo();
                yield break;
            }

            if(distancia <= toleranciaDist && Mathf.Abs(target.position.y - transform.position.y) < 1.5f)
            {
                yield return StartCoroutine(_AtaqueUnico());
                continue;
            }

            estado = Estado.siguiendo;
            agente.isStopped = false;
            float factorFrenado = Mathf.Clamp((distancia - toleranciaDist) / distanciaFrenado, 0.25f, 1f);
            agente.speed = velocidadPersecucion * factorFrenado;
            IrA(visible == true ? target.position : ultimaPosicionConocida);
            yield return null;
        }
    }

    IEnumerator _AtaqueUnico()
    {
        estado = Estado.atacando;
        agente.isStopped = true;
        agente.velocity = Vector3.zero;

        animatorMob.SetBool("atacando", true);
        float espera = 0f;
        while(EstaEnAnimacionAtaque() == false && espera < 0.5f)
        {
            espera += Time.deltaTime;
            yield return null;
        }
        while(EstaEnAnimacionAtaque() == true && animatorMob.GetCurrentAnimatorStateInfo(0).normalizedTime < 0.92f)
            yield return null;
        animatorMob.SetBool("atacando", false);

        yield return new WaitForSeconds(tiempoRecuperacion);
    }

    IEnumerator _Buscar()
    {
        estado = Estado.buscando;
        MostrarIndicador("?");
        alPerderObjetivo.Invoke();

        agente.isStopped = false;
        agente.stoppingDistance = 0.3f;
        agente.speed = velocidadPatrulla * 1.4f;
        IrA(ultimaPosicionConocida);

        float limite = Time.time + 8f;
        while(agente.pathPending == true || agente.remainingDistance > 0.4f)
        {
            if(BuscarObjetivoVisible() == true)
            {
                MostrarIndicador("");
                yield break;
            }
            if(Time.time > limite) break;
            yield return null;
        }

        float orientacionBase = transform.eulerAngles.y;
        float[] giros = { 70f, -70f, 0f };
        float tramo = tiempoBusqueda / giros.Length;
        foreach(float giro in giros)
        {
            Quaternion inicio = transform.rotation;
            Quaternion destino = Quaternion.Euler(0f, orientacionBase + giro, 0f);
            float tiempo = 0f;
            while(tiempo < tramo)
            {
                if(BuscarObjetivoVisible() == true)
                {
                    MostrarIndicador("");
                    yield break;
                }
                tiempo += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(inicio, destino, Mathf.SmoothStep(0f, 1f, tiempo / tramo));
                yield return null;
            }
        }

        MostrarIndicador("");
    }

    private bool EstaEnAnimacionAtaque()
    {
        return animatorMob.GetCurrentAnimatorStateInfo(0).IsName("AtaqueSimple1M");
    }

    private bool PuedeGirarEnAtaque()
    {
        if(EstaEnAnimacionAtaque() == false) return true;

        return animatorMob.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f < faseGiroAtaque;
    }

    public void MirarObjetivo()
    {
        Vector3 direccion = target.position - transform.position;
        direccion.y = 0f;
        if(direccion.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direccion), velocidadGiro * Time.deltaTime);
    }

    public void Provocar()
    {
        if(comportamiento != Comportamiento.Hostil || enabled == false) return;

        ignorarHasta = 0f;
        if(target != null) return;

        ControladorJugador jugador = FindFirstObjectByType<ControladorJugador>();
        if(jugador != null)
            target = jugador.transform;
    }

    public void OlvidarObjetivo()
    {
        _target = null;
        estado = Estado.idle;
        animatorMob.SetBool("atacando", false);
    }

    public void Morir()
    {
        StopAllCoroutines();
        calculandoDistancia = false;
        estado = Estado.idle;
        animatorMob.SetBool("atacando", false);
        if(indicadorAlerta != null)
            indicadorAlerta.gameObject.SetActive(false);
        if(agente.isOnNavMesh == true)
            agente.isStopped = true;
        enabled = false;
    }

    public void Reaparecer(Vector3 posicion, int indice)
    {
        StopAllCoroutines();
        _target = null;
        estado = Estado.idle;
        perdioObjetivo = false;
        ignorarHasta = 0f;
        calculandoDistancia = false;
        enabled = true;
        MostrarIndicador("");

        agente.enabled = true;
        agente.Warp(posicion);
        agente.isStopped = false;
        agente.ResetPath();

        if(posPatrulla != null && posPatrulla.Count > 0)
            indicePatrulla = (Mathf.Max(indice, 0) + 1) % posPatrulla.Count;
        centroPatrulla = CalcularCentroPatrulla();

        if(comportamiento == Comportamiento.Hostil)
            StartCoroutine(_Cerebro());
        else if(patrullarEnStart == true)
            Patrullar();
    }

    public void Patrullar()
    {
        if(posPatrulla == null) return;
        if(posPatrulla.Count == 0) return;

        StartCoroutine(_Patrullar());
    }

    IEnumerator _Patrullar()
    {
        estado = Estado.patrullando;
        agente.isStopped = false;
        agente.stoppingDistance = 0.2f;
        agente.speed = velocidadPatrulla;

        if(posPatrulla == null || posPatrulla.Count == 0)
        {
            estado = Estado.idle;
            while(BuscarObjetivoVisible() == false)
                yield return null;
            yield break;
        }

        indicePatrulla = Mathf.Clamp(indicePatrulla, 0, posPatrulla.Count - 1);

        while(true)
        {
            estado = Estado.patrullando;
            agente.isStopped = false;
            agente.stoppingDistance = 0.2f;
            agente.speed = velocidadPatrulla;
            IrA(posPatrulla[indicePatrulla].position);

            float limite = Time.time + tiempoMaximoTramo;
            while(agente.pathPending == true || agente.remainingDistance > 0.35f)
            {
                if(BuscarObjetivoVisible() == true) yield break;
                if(Time.time > limite) break;
                yield return null;
            }

            float espera = Random.Range(esperaMinimaPatrulla, esperaMaximaPatrulla);
            Quaternion inicio = transform.rotation;
            Quaternion vistazo = Quaternion.Euler(0f, transform.eulerAngles.y + Random.Range(-anguloVistazo, anguloVistazo), 0f);
            float tiempo = 0f;
            while(tiempo < espera)
            {
                if(BuscarObjetivoVisible() == true) yield break;
                tiempo += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(inicio, vistazo, Mathf.SmoothStep(0f, 1f, tiempo / espera));
                yield return null;
            }

            indicePatrulla = (indicePatrulla + 1) % posPatrulla.Count;
        }
    }

    private void IrA(Vector3 destino)
    {
        if(agente.hasPath == true && (destino - destinoActual).sqrMagnitude < 0.09f) return;

        destinoActual = destino;
        agente.SetDestination(destino);
    }

    private float DistanciaPlana(Vector3 punto)
    {
        Vector3 diferencia = punto - transform.position;
        diferencia.y = 0f;
        return diferencia.magnitude;
    }

    private float DistanciaAPatrulla()
    {
        if(posPatrulla == null || posPatrulla.Count == 0) return DistanciaPlana(centroPatrulla);

        return DistanciaPlana(posPatrulla[IndicePatrullaMasCercano()].position);
    }

    private Vector3 CalcularCentroPatrulla()
    {
        if(posPatrulla == null || posPatrulla.Count == 0) return transform.position;

        Vector3 suma = Vector3.zero;
        int cantidad = 0;
        foreach(Transform punto in posPatrulla)
        {
            if(punto == null) continue;
            suma += punto.position;
            cantidad++;
        }
        return cantidad > 0 ? suma / cantidad : transform.position;
    }

    private int IndicePatrullaMasCercano()
    {
        if(posPatrulla == null || posPatrulla.Count == 0) return 0;

        int mejor = 0;
        float mejorDistancia = float.MaxValue;
        for(int i = 0; i < posPatrulla.Count; i++)
        {
            float d = DistanciaPlana(posPatrulla[i].position);
            if(d < mejorDistancia)
            {
                mejorDistancia = d;
                mejor = i;
            }
        }
        return mejor;
    }

    private void MostrarIndicador(string texto, float duracion = 0f)
    {
        if(indicadorAlerta == null) return;

        if(rutinaIndicador != null)
            StopCoroutine(rutinaIndicador);
        rutinaIndicador = null;

        indicadorAlerta.text = texto;
        indicadorAlerta.gameObject.SetActive(texto != "");
        if(texto != "")
            rutinaIndicador = StartCoroutine(_AnimarIndicador(duracion));
    }

    IEnumerator _AnimarIndicador(float duracion)
    {
        float tiempo = 0f;
        while(tiempo < 0.15f)
        {
            tiempo += Time.deltaTime;
            indicadorAlerta.transform.localScale = escalaIndicador * Mathf.Lerp(1.6f, 1f, tiempo / 0.15f);
            yield return null;
        }
        indicadorAlerta.transform.localScale = escalaIndicador;

        if(duracion <= 0f) yield break;

        yield return new WaitForSeconds(duracion);
        indicadorAlerta.gameObject.SetActive(false);
        rutinaIndicador = null;
    }

    IEnumerator _MandarAPuntoObjetivo()
    {
        agente.SetDestination(target.position);
        yield return new WaitWhile(()=> distancia > toleranciaDist);
        llegoDestino = true;
    }

    public void SetTarget(Transform nuevoTarget)
    {
        if(comportamiento == Comportamiento.Hostil && Time.time < ignorarHasta) return;

        target = nuevoTarget;
    }

    public void ResetTarget(){OlvidarObjetivo();}

    public void MandarAPuntoObjetivo()
    {
        CalcularDistanciaPuntoTarget();
        StartCoroutine(_MandarAPuntoObjetivo());
    }

    public bool calculandoDistancia = false;

    IEnumerator _CalcularDistanciaPuntoTarget()
    {
        if(target != null && agente != null)
        {
            Vector3 puntoTarget = target.position;

            calculandoDistancia = true;
            while (calculandoDistancia == true)
            {
                distancia = (puntoTarget - agente.transform.position).magnitude;
                yield return null;
            }
        }
        yield return null;
    }

    public void CalcularDistanciaPuntoTarget(){StartCoroutine(_CalcularDistanciaPuntoTarget());}

    public void DetenerCalculoDistancia(){calculandoDistancia = false;}

    public void SeguirObjetivo()
    {
        CalcularDistanciaTR();
        StartCoroutine(_SeguirObjetivo());
    }

    IEnumerator _SeguirObjetivo()
    {
        estado = Estado.siguiendo;
        agente.isStopped = false;

        while(target != null && estado == Estado.siguiendo)
        {
            float factorFrenado = Mathf.Clamp((distancia - toleranciaDist) / distanciaFrenado, 0.25f, 1f);
            agente.speed = velocidadPersecucion * factorFrenado;

            if(distancia > toleranciaDist)
                IrA(target.position);
            yield return null;
        }
    }

    public void CalcularDistanciaTR()
    {
        StartCoroutine(_CalcularDistanciaTR());
    }

    IEnumerator _CalcularDistanciaTR()
    {
        yield return new WaitUntil(()=> target != null);
        calculandoDistancia = true;

        while(calculandoDistancia == true && target != null)
        {
            distancia = (target.position - agente.transform.position).magnitude;
            yield return null;
        }
    }

    public void Atacar()
    {
        StartCoroutine(_Atacar());
    }

    IEnumerator _Atacar()
    {
        yield return new WaitUntil(()=> target != null);

        while(target != null && EstaVivo(target) == true)
        {
            yield return new WaitUntil(()=> target == null || distancia <= toleranciaDist);
            if(target == null) break;

            yield return StartCoroutine(_AtaqueUnico());

            if(target != null && distancia > toleranciaDist)
                StartCoroutine(_SeguirObjetivo());
        }

        animatorMob.SetBool("atacando", false);
        estado = Estado.idle;
    }

    public void AsignarAudioAtaque(DemoItem nuevaArma)
    {
        audioAtaque.generator = nuevaArma.audioItem.definition;
    }

    public void ReproducirAudioAtaque()
    {
        if(enabled == false) return;

        audioAtaque.Play();
    }

    public enum Comportamiento {APuntoObjetivo, Seguidor, Patrulla, Hostil, Arranca};
    public enum Estado {idle, siguiendo, atacando, patrullando, alerta, buscando};
}
