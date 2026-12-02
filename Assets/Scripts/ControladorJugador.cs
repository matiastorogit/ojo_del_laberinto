using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using StarterAssets;
using Unity.Cinemachine;

public class ControladorJugador : MonoBehaviour
{
    public InputActionReference inputAtaque;
    [SerializeField]
    private DemoArma _armaActual;
    public DemoArma armaActual
    {
        get{return _armaActual;}
        set
        {
            if(value != _armaActual)
            {
                _armaActual = value;
            }
        }
    }

    public ThirdPersonController controladorMovimiento;
    public bool estaAtacando = false;
    private float velocidadMovimiento;
    private float velocidadSprint;

    [Header("Combate")]
    public bool ataquePendiente = false;
    public int pasoCombo = 0;
    public int pasosCombo = 2;
    public float distanciaApuntado = 3.5f;
    public float anguloApuntado = 110f;
    public float duracionGiroApuntado = 0.15f;
    public float alcanceAtaque = 1.2f;
    public float distanciaEmbestida = 0.6f;
    public float tiempoMaximoAtaque = 2f;
    public AudioSource audioAtaque;
    public float radioGolpeCercano = 1.1f;
    public float anguloGolpeCercano = 80f;
    private float tiempoAtaque = 0f;

    [Header("Vida")]
    public DemoControladorEstadisticas estadisticas;
    public DemoObjetivo objetivoJugador;
    public Graphic fundidoPantalla;
    public float duracionFundido = 0.6f;
    public float tiempoEnNegro = 0.6f;
    public float invulnerabilidadAlReaparecer = 2f;
    public bool estaMuerto = false;
    public UnityEvent alReaparecer;
    private Vector3 posicionInicio;
    private Quaternion rotacionInicio;
    private float aturdidoHasta = 0f;
    private float invulnerableHasta = 0f;
    private float saltoBase;
    private bool aturdidoAntes = false;

    public UnityEvent<float> alActualizarSaludActual;
    void Start()
    {
        if(audioAtaque != null && armaActual != null)
            audioAtaque.generator = armaActual.audioItem.definition;

        if(estadisticas == null) estadisticas = GetComponent<DemoControladorEstadisticas>();
        if(objetivoJugador == null) objetivoJugador = GetComponent<DemoObjetivo>();

        velocidadMovimiento = controladorMovimiento.MoveSpeed;
        velocidadSprint = controladorMovimiento.SprintSpeed;
        saltoBase = controladorMovimiento.JumpHeight;
        posicionInicio = transform.position;
        rotacionInicio = transform.rotation;

        if(fundidoPantalla != null)
        {
            Color color = fundidoPantalla.color;
            color.a = 0f;
            fundidoPantalla.color = color;
        }
    }

    void Update()
    {
        if(estaAtacando == true)
        {
            tiempoAtaque += Time.deltaTime;
            if(tiempoAtaque > tiempoMaximoAtaque)
            {
                ataquePendiente = false;
                TerminaAtaque();
            }
        }

        if(objetivoJugador != null && objetivoJugador.invulnerable == true && estaMuerto == false && Time.time >= invulnerableHasta)
            objetivoJugador.invulnerable = false;

        bool aturdido = EstaAturdido();
        if(aturdido != aturdidoAntes)
        {
            aturdidoAntes = aturdido;
            ActualizarBloqueo();
        }
    }

    public bool EstaAturdido()
    {
        return Time.time < aturdidoHasta;
    }

    private void ActualizarBloqueo()
    {
        bool bloqueado = estaAtacando == true || estaMuerto == true || EstaAturdido() == true;
        controladorMovimiento.MoveSpeed = bloqueado ? 0f : velocidadMovimiento;
        controladorMovimiento.SprintSpeed = bloqueado ? 0f : velocidadSprint;
        controladorMovimiento.JumpHeight = (estaMuerto == true || EstaAturdido() == true) ? 0f : saltoBase;
    }

    public void HacerInvulnerable(float duracion)
    {
        invulnerableHasta = Mathf.Max(invulnerableHasta, Time.time + duracion);
        if(objetivoJugador != null)
            objetivoJugador.invulnerable = true;
    }

    public bool EsInvulnerable()
    {
        return estaMuerto == true || Time.time < invulnerableHasta;
    }

    public void Aturdir(float duracion)
    {
        aturdidoHasta = Mathf.Max(aturdidoHasta, Time.time + duracion);
        ataquePendiente = false;
        aturdidoAntes = true;
        ActualizarBloqueo();
    }

    public void Empujar(Vector3 desplazamiento, float duracion)
    {
        StartCoroutine(_Empujar(desplazamiento, duracion));
    }

    IEnumerator _Empujar(Vector3 desplazamiento, float duracion)
    {
        CharacterController controlador = GetComponent<CharacterController>();
        float tiempo = 0f;
        while(tiempo < duracion && controlador != null)
        {
            float paso = Mathf.Min(Time.deltaTime, duracion - tiempo);
            float avance = Mathf.Sin(Mathf.PI * 0.5f * (tiempo + paso) / duracion) - Mathf.Sin(Mathf.PI * 0.5f * tiempo / duracion);
            tiempo += paso;
            controlador.Move(desplazamiento * avance);
            yield return null;
        }
    }

    public void MorirJugador()
    {
        if(estaMuerto == true) return;

        StartCoroutine(_MorirJugador());
    }

    IEnumerator _MorirJugador()
    {
        estaMuerto = true;
        if(objetivoJugador != null)
            objetivoJugador.invulnerable = true;
        ActualizarBloqueo();

        yield return StartCoroutine(_Fundir(0f, 1f));
        yield return new WaitForSecondsRealtime(tiempoEnNegro);

        if(MenuJuego.Instancia != null)
            yield return MenuJuego.Instancia.EsperarDecisionMuerte();

        CharacterController controlador = GetComponent<CharacterController>();
        Vector3 desplazamiento = posicionInicio - transform.position;
        if(controlador != null) controlador.enabled = false;
        transform.SetPositionAndRotation(posicionInicio, rotacionInicio);
        if(controlador != null) controlador.enabled = true;
        foreach(CinemachineCamera camara in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            if(camara.Follow != null)
                camara.OnTargetObjectWarped(camara.Follow, desplazamiento);

        estaAtacando = false;
        ataquePendiente = false;
        pasoCombo = 0;
        aturdidoHasta = 0f;
        if(estadisticas != null)
            estadisticas.Revivir();

        yield return StartCoroutine(_Fundir(1f, 0f));

        estaMuerto = false;
        HacerInvulnerable(invulnerabilidadAlReaparecer);
        ActualizarBloqueo();
        alReaparecer.Invoke();
    }

    IEnumerator _Fundir(float desde, float hasta)
    {
        if(fundidoPantalla == null) yield break;

        Color color = fundidoPantalla.color;
        float tiempo = 0f;
        while(tiempo < duracionFundido)
        {
            tiempo += Time.unscaledDeltaTime;
            color.a = Mathf.Lerp(desde, hasta, tiempo / duracionFundido);
            fundidoPantalla.color = color;
            yield return null;
        }
        color.a = hasta;
        fundidoPantalla.color = color;
    }

    void OnEnable()
    {
        inputAtaque.action.started += Atacar;
    }

    void OnDisable()
    {
        inputAtaque.action.started -= Atacar;
    }

    public void ActivaArma()
    {
        if(armaActual == null) return;

        armaActual.SetDanioActivo(true);
        GolpeCercano();

        if(audioAtaque != null)
            audioAtaque.Play();
    }

    public void DesactivaArma()
    {
        if(armaActual == null) return;

        armaActual.SetDanioActivo(false);
    }

    private void Atacar(InputAction.CallbackContext context)
    {
        if(estaMuerto == true || EstaAturdido() == true) return;
        if(MenuJuego.MenuAbierto == true || PantallaCarga.Cargando == true) return;

        if(estaAtacando == true)
        {
            ataquePendiente = true;
            return;
        }

        IniciarAtaque();
    }

    private void IniciarAtaque()
    {
        estaAtacando = true;
        ataquePendiente = false;
        tiempoAtaque = 0f;
        ActualizarBloqueo();
        ApuntarObjetivoCercano();

        Animator animator = this.gameObject.GetComponent<Animator>();
        animator.SetBool("puedeCancelar", false);
        animator.SetInteger("pasoCombo", pasoCombo);
        animator.SetTrigger("ataque");
        pasoCombo = (pasoCombo + 1) % pasosCombo;
    }

    public void TerminaAtaque()
    {
        if(estaAtacando == false) return;

        if(ataquePendiente == true)
        {
            IniciarAtaque();
            return;
        }

        estaAtacando = false;
        pasoCombo = 0;
        this.gameObject.GetComponent<Animator>().SetBool("puedeCancelar", true);
        ActualizarBloqueo();
    }

    private void GolpeCercano()
    {
        Vector3 centro = transform.position + Vector3.up * 1f;
        DemoObjetivo propio = GetComponent<DemoObjetivo>();
        DemoObjetivo masCercano = null;
        float menorDistancia = float.MaxValue;

        foreach(Collider col in Physics.OverlapSphere(centro, radioGolpeCercano, ~0, QueryTriggerInteraction.Collide))
        {
            if(col.transform.root == transform.root) continue;

            DemoObjetivo objetivo = col.GetComponent<DemoObjetivo>();
            if(objetivo == null || objetivo == propio) continue;

            Vector3 direccion = col.transform.position - transform.position;
            direccion.y = 0f;
            if(direccion.sqrMagnitude > 0.0025f && Vector3.Angle(transform.forward, direccion) > anguloGolpeCercano) continue;

            if(direccion.magnitude < menorDistancia)
            {
                menorDistancia = direccion.magnitude;
                masCercano = objetivo;
            }
        }

        if(masCercano != null)
            armaActual.GolpearObjetivo(masCercano);
    }

    private void ApuntarObjetivoCercano()
    {
        DemoObjetivo propio = GetComponent<DemoObjetivo>();
        Transform mejorObjetivo = null;
        float mejorDistancia = distanciaApuntado;

        foreach(DemoObjetivo objetivo in FindObjectsByType<DemoObjetivo>(FindObjectsSortMode.None))
        {
            if(objetivo == propio) continue;

            DemoControladorEstadisticas estadisticas = objetivo.GetComponent<DemoControladorEstadisticas>();
            if(estadisticas != null && estadisticas.estaVivo == false) continue;

            Vector3 direccion = objetivo.transform.position - transform.position;
            direccion.y = 0f;
            float distancia = direccion.magnitude;
            if(distancia > mejorDistancia) continue;
            if(Vector3.Angle(transform.forward, direccion) > anguloApuntado) continue;

            mejorObjetivo = objetivo.transform;
            mejorDistancia = distancia;
        }

        if(mejorObjetivo != null)
            StartCoroutine(_GirarHacia(mejorObjetivo.position));
    }

    IEnumerator _GirarHacia(Vector3 punto)
    {
        Vector3 direccion = punto - transform.position;
        direccion.y = 0f;
        if(direccion.sqrMagnitude < 0.0001f) yield break;

        CharacterController controlador = GetComponent<CharacterController>();
        float avance = Mathf.Clamp(direccion.magnitude - alcanceAtaque, 0f, distanciaEmbestida);
        Vector3 pasoAvance = direccion.normalized * avance;
        Quaternion inicio = transform.rotation;
        Quaternion destino = Quaternion.LookRotation(direccion);
        float tiempo = 0f;
        while(tiempo < duracionGiroApuntado)
        {
            float paso = Mathf.Min(Time.deltaTime, duracionGiroApuntado - tiempo);
            tiempo += paso;
            transform.rotation = Quaternion.Slerp(inicio, destino, tiempo / duracionGiroApuntado);
            if(controlador != null)
                controlador.Move(pasoAvance * paso / duracionGiroApuntado);
            yield return null;
        }
        transform.rotation = destino;
    }

    public void MensajeSalud()
    {
    }

    public void Metodo(Collider col)
    {
    }
}
