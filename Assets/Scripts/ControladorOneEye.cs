using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class ControladorOneEye : MonoBehaviour
{
    public enum Estado { esperando, caminando, embistiendo, enojado, cansado, rabieta, muerto }

    [Header("Estado")]
    public Estado estado = Estado.esperando;
    public bool embestidaDeAcercamiento = false;
    public float velocidadActual = 0f;
    public float distanciaAlJugador = 0f;
    public bool jugadorVisible = false;

    [Header("Referencias")]
    public Animator animator;
    public Transform jugador;
    public ControladorJugador controladorJugador;
    public Transform ojos;
    public AudioSource audioVoz;
    public AudioSource audioPasos;
    public AudioSource audioLejano;
    public CinemachineImpulseSource impulso;

    [Header("Laberinto")]
    public int filas = 20;
    public int columnas = 20;
    public float tamanoCelda = 5.85f;
    public Vector3 centroLaberinto = Vector3.zero;
    public Transform puntoSalida;
    public float radioSalida = 3.5f;
    public LayerMask capaParedes = 1;
    public bool aparecerCercaDelJugador = true;
    public float distanciaAparicion = 40f;
    public float margenAparicion = 1.15f;
    public float distanciaAparicionUsada = 0f;
    public float distanciaMinimaSalida = 15f;

    [Header("Tiempos")]
    public float tiempoGraciaInicial = 30f;
    public float tiempoGraciaReaparicion = 10f;
    public float tiempoEnojo = 3f;
    public float tiempoCansancio = 1.5f;
    public float tiempoParaPerderlo = 2f;
    public float tiempoRecargaTrasPerderlo = 5f;
    public float tiempoExtraEmbestida = 2f;
    public float tiempoMaximoEmbestida = 10f;

    [Header("Movimiento")]
    public float velocidadCaminarCerca = 1.2f;
    public float velocidadCaminarLejos = 2.5f;
    public float distanciaLejos = 60f;
    public float velocidadEmbestida = 7f;
    public float aceleracionEmbestida = 14f;
    public float giroCaminando = 180f;
    public float giroEmbistiendo = 540f;
    public float distanciaActivarEmbestida = 20f;
    public float distanciaDetenerAcercamiento = 5f;
    public float distanciaParaDetenerse = 2.2f;

    [Header("Golpe")]
    public float danioJugador = 50f;
    public float anchoMaximoGolpe = 3f;
    public float anchoMinimoGolpe = 1.2f;
    public float huecoPared = 0.7f;
    public float largoGolpe = 3.4f;
    public float altoGolpe = 2.6f;
    public float distanciaEmpuje = 3f;
    public float duracionEmpuje = 0.3f;
    public float tiempoAturdimiento = 0.5f;
    public float tiempoInvulnerable = 1.5f;
    public float radioContactoGoblins = 1.6f;

    [Header("Presencia")]
    public List<AudioClip> sonidosPisada;
    public List<AudioClip> sonidosPasoEmbestida;
    public List<AudioClip> sonidosAmbiente;
    public List<AudioClip> sonidosRabieta;
    public AudioClip sonidoEnojo;
    public AudioClip sonidoGritoEmbestida;
    public float distanciaZancada = 0.9f;
    public float distanciaZancadaEmbestida = 1.7f;
    public float distanciaTemblorMaxima = 30f;
    public float fuerzaTemblorPisada = 0.35f;
    public float fuerzaTemblorEmbestida = 0.6f;
    public float fuerzaTemblorGolpe = 1.6f;
    public float esperaMinimaAmbiente = 6f;
    public float esperaMaximaAmbiente = 12f;

    [Header("Animacion")]
    public float velocidadClipCaminar = 1.27f;
    public float velocidadClipCorrer = 1.88f;
    public float multiplicadorMaximoEmbestida = 2.4f;

    public UnityEvent alDespertar;
    public UnityEvent alEmbestir;
    public UnityEvent alGolpearJugador;
    public UnityEvent alMorir;

    private Vector3[] centros;
    private bool[] celdaValida;
    private bool[,] conexiones;
    private static readonly int[] desplazamientoFila = { -1, 0, 1, 0 };
    private static readonly int[] desplazamientoColumna = { 0, 1, 0, -1 };

    private List<Vector3> ruta = new List<Vector3>();
    private int indiceRuta = 0;
    private float siguienteRuta = 0f;
    private float graciaHasta = 0f;
    private float puedeEmbestirDesde = 0f;
    private float ultimaVezVisto = -999f;
    private float siguienteVision = 0f;
    private float siguienteDistancia = 0f;
    private float distanciaDesdePaso = 0f;
    private float siguienteAmbiente = 0f;
    private bool golpeoJugador = false;
    private bool choco = false;
    private string estadoAnimacion = "";
    private int multiplicadorId;
    private readonly HashSet<DemoObjetivo> golpeados = new HashSet<DemoObjetivo>();

    void Awake()
    {
        if(animator == null) animator = GetComponentInChildren<Animator>();
        if(controladorJugador == null) controladorJugador = FindFirstObjectByType<ControladorJugador>();
        if(jugador == null && controladorJugador != null) jugador = controladorJugador.transform;
        if(ojos == null && animator != null && animator.isHuman) ojos = animator.GetBoneTransform(HumanBodyBones.Head);
        multiplicadorId = Animator.StringToHash("multiplicador");
        ConstruirRiel();
    }

    void Start()
    {
        if(controladorJugador != null)
            controladorJugador.alReaparecer.AddListener(AlReaparecerJugador);

        if(aparecerCercaDelJugador == true)
            AparecerCercaDelJugador();

        siguienteAmbiente = Time.time + Random.Range(esperaMinimaAmbiente, esperaMaximaAmbiente);
        StartCoroutine(_Cerebro());
    }

    void Update()
    {
        if(estado == Estado.muerto || jugador == null) return;

        if(Time.time >= siguienteVision)
        {
            siguienteVision = Time.time + 0.1f;
            jugadorVisible = PuedeVerJugador();
            if(jugadorVisible == true)
                ultimaVezVisto = Time.time;
        }

        if(puntoSalida != null && Plano(jugador.position - puntoSalida.position).magnitude <= radioSalida)
        {
            Morir();
            return;
        }

        if((estado == Estado.caminando || estado == Estado.esperando) && Time.time >= siguienteAmbiente)
        {
            siguienteAmbiente = Time.time + Random.Range(esperaMinimaAmbiente, esperaMaximaAmbiente);
            if(audioVoz != null && audioVoz.isPlaying == false && sonidosAmbiente != null && sonidosAmbiente.Count > 0)
            {
                AudioClip clip = sonidosAmbiente[Random.Range(0, sonidosAmbiente.Count)];
                audioVoz.clip = clip;
                audioVoz.Play();
                siguienteAmbiente += clip.length;
            }
        }
    }

    IEnumerator _Cerebro()
    {
        estado = Estado.esperando;
        Animar("Quieto", 0.3f);
        yield return new WaitForSeconds(tiempoGraciaInicial);
        Despertar();

        while(estado != Estado.muerto)
        {
            if(JugadorDisponible() == false)
            {
                estado = Estado.esperando;
                velocidadActual = 0f;
                Animar("Quieto", 0.3f);
                yield return null;
                continue;
            }

            yield return StartCoroutine(_Caminar());
            if(JugadorDisponible() == false) continue;

            if(DistanciaRiel(transform.position, jugador.position) > distanciaDetenerAcercamiento + 0.5f)
            {
                yield return StartCoroutine(_Embestir(true));
                if(choco == true)
                    yield return StartCoroutine(_Cansarse());
            }

            bool sigueViendolo = true;
            while(sigueViendolo == true && JugadorDisponible() == true)
            {
                yield return StartCoroutine(_Enojarse());
                if(JugadorDisponible() == false) break;
                if(EstaPerdido() == true)
                {
                    sigueViendolo = false;
                    break;
                }

                yield return StartCoroutine(_Embestir(false));
                yield return StartCoroutine(_Cansarse());

                while(JugadorDisponible() == true && jugadorVisible == false && EstaPerdido() == false)
                {
                    velocidadActual = 0f;
                    Animar("Quieto", 0.3f);
                    MirarHacia(jugador.position, giroCaminando);
                    yield return null;
                }
                if(EstaPerdido() == true)
                    sigueViendolo = false;
            }

            if(JugadorDisponible() == true && sigueViendolo == false)
            {
                yield return StartCoroutine(_Rabieta());
                puedeEmbestirDesde = Time.time + tiempoRecargaTrasPerderlo;
            }
        }
    }

    IEnumerator _Caminar()
    {
        estado = Estado.caminando;
        siguienteRuta = 0f;

        while(JugadorDisponible() == true)
        {
            float distancia = DistanciaRielCacheada();
            if(distancia <= distanciaActivarEmbestida && Time.time >= puedeEmbestirDesde && Time.time >= graciaHasta)
                yield break;

            if(Time.time >= siguienteRuta)
            {
                ruta = RutaCaminando(transform.position, jugador.position);
                indiceRuta = 0;
                siguienteRuta = Time.time + 0.5f;
            }

            float mezcla = Mathf.InverseLerp(distanciaLejos - 20f, distanciaLejos, distancia);
            float velocidad = Mathf.Lerp(velocidadCaminarCerca, velocidadCaminarLejos, mezcla);

            if(Plano(jugador.position - transform.position).magnitude < distanciaParaDetenerse)
            {
                velocidadActual = 0f;
                Animar("Quieto", 0.3f);
                MirarHacia(jugador.position, giroCaminando);
            }
            else if(Avanzar(velocidad, giroCaminando) == true)
            {
                velocidadActual = velocidad;
                AnimarLocomocion(velocidad);
            }
            else
            {
                velocidadActual = 0f;
                Animar("Quieto", 0.3f);
            }

            MatarGoblinsCercanos();
            yield return null;
        }
    }

    IEnumerator _Embestir(bool acercamiento)
    {
        estado = Estado.embistiendo;
        embestidaDeAcercamiento = acercamiento;
        golpeados.Clear();
        golpeoJugador = false;
        choco = false;

        int indiceObjetivo;
        ruta = RutaEmbestida(transform.position, jugador.position, out indiceObjetivo);
        indiceRuta = 0;
        if(ruta.Count == 0) yield break;

        if(audioVoz != null && sonidoGritoEmbestida != null)
            audioVoz.PlayOneShot(sonidoGritoEmbestida);
        alEmbestir.Invoke();
        Animar("Embestida", 0.15f);

        float velocidad = 0f;
        float tiempoTrasCruzar = 0f;
        bool cruzo = false;
        float inicio = Time.time;

        while(true)
        {
            velocidad = Mathf.MoveTowards(velocidad, velocidadEmbestida, aceleracionEmbestida * Time.deltaTime);
            velocidadActual = velocidad;
            animator.SetFloat(multiplicadorId, Mathf.Clamp(velocidad / velocidadClipCorrer, 1f, multiplicadorMaximoEmbestida));

            bool sigue = Avanzar(velocidad, giroEmbistiendo);
            RevisarGolpe();

            if(indiceRuta > indiceObjetivo)
                cruzo = true;

            float distanciaFrenado = velocidad * velocidad / (2f * (velocidadEmbestida / 0.4f));
            if(acercamiento == true && JugadorDisponible() == true && DistanciaRiel(transform.position, jugador.position) <= distanciaDetenerAcercamiento + distanciaFrenado)
                break;

            if(acercamiento == true && cruzo == true)
                break;

            if(acercamiento == false && cruzo == true)
            {
                tiempoTrasCruzar += Time.deltaTime;
                if(tiempoTrasCruzar >= tiempoExtraEmbestida) break;
            }

            if(sigue == false)
            {
                choco = acercamiento == false;
                break;
            }

            if(Time.time - inicio > tiempoMaximoEmbestida) break;
            yield return null;
        }

        if(choco == true)
        {
            Temblor(fuerzaTemblorGolpe * 0.6f);
            if(audioPasos != null && sonidosPasoEmbestida != null && sonidosPasoEmbestida.Count > 0)
                audioPasos.PlayOneShot(sonidosPasoEmbestida[Random.Range(0, sonidosPasoEmbestida.Count)], 1f);
        }
        else
        {
            float frenado = 0f;
            while(velocidad > 0.2f && frenado < 0.6f)
            {
                velocidad = Mathf.MoveTowards(velocidad, 0f, velocidadEmbestida / 0.4f * Time.deltaTime);
                velocidadActual = velocidad;
                if(Avanzar(velocidad, giroEmbistiendo) == false) break;
                RevisarGolpe();
                frenado += Time.deltaTime;
                yield return null;
            }
        }

        velocidadActual = 0f;
    }

    IEnumerator _Enojarse()
    {
        estado = Estado.enojado;
        velocidadActual = 0f;
        Animar("Enojado", 0.2f);
        if(audioVoz != null && sonidoEnojo != null)
        {
            audioVoz.Stop();
            audioVoz.PlayOneShot(sonidoEnojo);
        }
        Temblor(fuerzaTemblorPisada * 1.5f);

        float tiempo = 0f;
        while(tiempo < tiempoEnojo)
        {
            if(JugadorDisponible() == false || EstaPerdido() == true) yield break;

            MirarHacia(jugador.position, 220f);
            tiempo += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator _Cansarse()
    {
        estado = Estado.cansado;
        velocidadActual = 0f;
        Animar("Cansado", 0.25f);
        yield return new WaitForSeconds(tiempoCansancio);
    }

    IEnumerator _Rabieta()
    {
        estado = Estado.rabieta;
        velocidadActual = 0f;
        Animar("Rabieta", 0.2f);

        if(audioVoz != null && sonidosRabieta != null && sonidosRabieta.Count > 0)
        {
            audioVoz.Stop();
            audioVoz.PlayOneShot(sonidosRabieta[Random.Range(0, sonidosRabieta.Count)]);
        }

        float duracion = 2.9f;
        float tiempo = 0f;
        float siguienteSalto = 0.45f;
        while(tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            if(tiempo >= siguienteSalto)
            {
                siguienteSalto += 0.7f;
                Temblor(fuerzaTemblorPisada);
            }
            yield return null;
        }
    }

    private void AparecerCercaDelJugador()
    {
        if(jugador == null) return;

        int celdaJugador = Celda(jugador.position);
        float velocidadMaxima = 0f;
        if(controladorJugador != null && controladorJugador.controladorMovimiento != null)
            velocidadMaxima = Mathf.Max(controladorJugador.controladorMovimiento.MoveSpeed, controladorJugador.controladorMovimiento.SprintSpeed);
        float objetivoDistancia = Mathf.Max(distanciaAparicion, velocidadMaxima * tiempoGraciaInicial * margenAparicion);
        distanciaAparicionUsada = objetivoDistancia;
        Vector3 ojosJugador = jugador.position + Vector3.up * 1.5f;
        List<int> candidatas = new List<int>();
        int mejor = -1;
        float mejorDiferencia = float.MaxValue;
        for(int celda = 0; celda < celdaValida.Length; celda++)
        {
            if(celdaValida[celda] == false) continue;
            if(puntoSalida != null && Plano(centros[celda] - puntoSalida.position).magnitude < distanciaMinimaSalida) continue;

            float distancia = DistanciaCaminando(jugador.position, centros[celda]);
            if(distancia == float.MaxValue) continue;

            if(distancia < objetivoDistancia) continue;
            if(Physics.Linecast(centros[celda] + Vector3.up * 2.4f, ojosJugador, capaParedes, QueryTriggerInteraction.Ignore) == false) continue;

            float diferencia = distancia - objetivoDistancia;
            if(diferencia < 10f) candidatas.Add(celda);
            if(diferencia < mejorDiferencia)
            {
                mejorDiferencia = diferencia;
                mejor = celda;
            }
        }

        int elegida = candidatas.Count > 0 ? candidatas[Random.Range(0, candidatas.Count)] : mejor;
        if(elegida < 0) return;

        transform.position = centros[elegida];
        List<int> camino = RutaCeldas(elegida, celdaJugador);
        if(camino.Count >= 2)
        {
            Vector3 direccion = Plano(centros[camino[1]] - centros[elegida]);
            if(direccion.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(direccion);
        }
    }

    private float DistanciaCaminando(Vector3 desde, Vector3 hasta)
    {
        NavMeshHit golpeDesde;
        NavMeshHit golpeHasta;
        if(NavMesh.SamplePosition(desde, out golpeDesde, 2f, NavMesh.AllAreas) == false) return float.MaxValue;
        if(NavMesh.SamplePosition(hasta, out golpeHasta, 2f, NavMesh.AllAreas) == false) return float.MaxValue;

        NavMeshPath camino = new NavMeshPath();
        if(NavMesh.CalculatePath(golpeDesde.position, golpeHasta.position, NavMesh.AllAreas, camino) == false) return float.MaxValue;
        if(camino.status != NavMeshPathStatus.PathComplete) return float.MaxValue;
        return LargoCamino(camino);
    }

    private void Despertar()
    {
        if(audioLejano != null && sonidoEnojo != null)
            audioLejano.PlayOneShot(sonidoEnojo);
        alDespertar.Invoke();
    }

    public void Morir()
    {
        if(estado == Estado.muerto) return;

        StopAllCoroutines();
        estado = Estado.muerto;
        velocidadActual = 0f;
        Animar("Muerte", 0.25f);

        if(audioVoz != null)
        {
            audioVoz.Stop();
            if(sonidosRabieta != null && sonidosRabieta.Count > 0)
                audioVoz.PlayOneShot(sonidosRabieta[sonidosRabieta.Count - 1]);
        }
        alMorir.Invoke();
    }

    private void AlReaparecerJugador()
    {
        graciaHasta = Time.time + tiempoGraciaReaparicion;
        ultimaVezVisto = -999f;
    }

    private bool JugadorDisponible()
    {
        return jugador != null && (controladorJugador == null || controladorJugador.estaMuerto == false);
    }

    private bool EstaPerdido()
    {
        return Time.time - ultimaVezVisto > tiempoParaPerderlo;
    }

    private bool PuedeVerJugador()
    {
        Vector3 origen = ojos != null ? ojos.position : transform.position + Vector3.up * 2.2f;
        Vector3 destino = jugador.position + Vector3.up * 1.1f;
        return Physics.Linecast(origen, destino, capaParedes, QueryTriggerInteraction.Ignore) == false;
    }

    private void RevisarGolpe()
    {
        float ancho = Mathf.Clamp(AnchoPasillo() - huecoPared * 2f, anchoMinimoGolpe, anchoMaximoGolpe);
        Vector3 centro = transform.position + transform.forward * (largoGolpe * 0.2f) + Vector3.up * (altoGolpe * 0.5f);
        Vector3 medio = new Vector3(ancho * 0.5f, altoGolpe * 0.5f, largoGolpe * 0.5f);

        foreach(Collider col in Physics.OverlapBox(centro, medio, transform.rotation, ~0, QueryTriggerInteraction.Collide))
        {
            if(col.transform.IsChildOf(transform)) continue;

            if(jugador != null && col.transform.IsChildOf(jugador))
            {
                if(golpeoJugador == false)
                    GolpearJugador();
                continue;
            }

            MatarGoblin(col);
        }
    }

    private float AnchoPasillo()
    {
        Vector3 origen = transform.position + Vector3.up * 1.2f;
        float derecha = 3.5f;
        float izquierda = 3.5f;
        RaycastHit golpe;
        if(Physics.Raycast(origen, transform.right, out golpe, 3.5f, capaParedes, QueryTriggerInteraction.Ignore))
            derecha = golpe.distance;
        if(Physics.Raycast(origen, -transform.right, out golpe, 3.5f, capaParedes, QueryTriggerInteraction.Ignore))
            izquierda = golpe.distance;
        return derecha + izquierda;
    }

    private void GolpearJugador()
    {
        golpeoJugador = true;
        if(controladorJugador == null || controladorJugador.EsInvulnerable() == true) return;

        DemoObjetivo objetivo = jugador.GetComponent<DemoObjetivo>();
        if(objetivo != null)
        {
            objetivo.danioRecibido = danioJugador;
            objetivo.esGolpeado = false;
            objetivo.esGolpeado = true;
            objetivo.esGolpeado = false;
        }

        Vector3 derecha = transform.right;
        float lado = Vector3.Dot(Plano(jugador.position - transform.position), derecha);
        float signo = Mathf.Abs(lado) < 0.2f ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(lado);
        Vector3 direccion = (derecha * signo + transform.forward * 0.3f).normalized;
        float distancia = distanciaEmpuje;
        RaycastHit golpe;
        if(Physics.Raycast(jugador.position + Vector3.up * 1f, direccion, out golpe, distanciaEmpuje + 0.5f, capaParedes, QueryTriggerInteraction.Ignore))
            distancia = Mathf.Max(0f, golpe.distance - 0.35f);

        controladorJugador.Empujar(direccion * distancia, duracionEmpuje);
        controladorJugador.Aturdir(tiempoAturdimiento);
        controladorJugador.HacerInvulnerable(tiempoInvulnerable);
        if(impulso != null)
            impulso.GenerateImpulseWithForce(fuerzaTemblorGolpe);
        alGolpearJugador.Invoke();
    }

    private void MatarGoblinsCercanos()
    {
        foreach(Collider col in Physics.OverlapSphere(transform.position + Vector3.up, radioContactoGoblins, ~0, QueryTriggerInteraction.Collide))
            MatarGoblin(col);
    }

    private void MatarGoblin(Collider col)
    {
        if(col.GetComponent<MobController>() == null) return;

        DemoObjetivo objetivo = col.GetComponent<DemoObjetivo>();
        DemoControladorEstadisticas estadisticas = col.GetComponent<DemoControladorEstadisticas>();
        if(objetivo == null || estadisticas == null || estadisticas.estaVivo == false) return;
        if(golpeados.Contains(objetivo)) return;
        golpeados.Add(objetivo);

        ControladorReaparicion reaparicion = col.GetComponent<ControladorReaparicion>();
        if(reaparicion != null)
            reaparicion.MarcarMuerteRapida();

        ControladorFeedbackGolpe feedback = col.GetComponent<ControladorFeedbackGolpe>();
        if(feedback != null)
        {
            feedback.atacante = transform;
            feedback.MostrarGolpeSinPausa();
            feedback.atacante = null;
        }

        estadisticas.CalcularDanio(estadisticas.estadisticasActuales.salud + 1f);
    }

    private bool Avanzar(float velocidad, float giro)
    {
        while(indiceRuta < ruta.Count && Plano(ruta[indiceRuta] - transform.position).magnitude < 0.2f)
            indiceRuta++;
        if(indiceRuta >= ruta.Count) return false;

        Vector3 objetivo = ruta[indiceRuta];
        Vector3 direccion = Plano(objetivo - transform.position);
        float paso = velocidad * Time.deltaTime;
        Vector3 nueva = direccion.magnitude <= paso ? new Vector3(objetivo.x, transform.position.y, objetivo.z) : transform.position + direccion.normalized * paso;
        nueva.y = AlturaSuelo(nueva);

        float recorrido = Plano(nueva - transform.position).magnitude;
        transform.position = nueva;
        if(direccion.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direccion), giro * Time.deltaTime);

        ContarPasos(recorrido);
        return true;
    }

    private float AlturaSuelo(Vector3 posicion)
    {
        NavMeshHit golpe;
        if(NavMesh.SamplePosition(posicion + Vector3.up * 0.5f, out golpe, 2f, NavMesh.AllAreas))
            return Mathf.MoveTowards(transform.position.y, golpe.position.y, 2f * Time.deltaTime);
        return transform.position.y;
    }

    private void MirarHacia(Vector3 punto, float giro)
    {
        Vector3 direccion = Plano(punto - transform.position);
        if(direccion.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direccion), giro * Time.deltaTime);
    }

    private void ContarPasos(float recorrido)
    {
        distanciaDesdePaso += recorrido;
        float zancada = estado == Estado.embistiendo ? distanciaZancadaEmbestida : distanciaZancada;
        if(distanciaDesdePaso < zancada) return;
        distanciaDesdePaso = 0f;

        List<AudioClip> lista = estado == Estado.embistiendo ? sonidosPasoEmbestida : sonidosPisada;
        if(audioPasos != null && lista != null && lista.Count > 0)
        {
            audioPasos.pitch = Random.Range(0.92f, 1.05f);
            audioPasos.PlayOneShot(lista[Random.Range(0, lista.Count)]);
        }
        Temblor(estado == Estado.embistiendo ? fuerzaTemblorEmbestida : fuerzaTemblorPisada);
    }

    private void Temblor(float fuerza)
    {
        if(impulso == null || jugador == null) return;

        float distancia = Vector3.Distance(transform.position, jugador.position);
        float factor = 1f - Mathf.Clamp01(distancia / distanciaTemblorMaxima);
        if(factor <= 0f) return;

        impulso.GenerateImpulseWithForce(fuerza * factor * factor);
    }

    private void Animar(string nombreEstado, float transicion)
    {
        if(animator == null || estadoAnimacion == nombreEstado) return;

        estadoAnimacion = nombreEstado;
        animator.CrossFadeInFixedTime(nombreEstado, transicion);
    }

    private void AnimarLocomocion(float velocidad)
    {
        if(velocidad > 1.9f)
        {
            Animar("Correr", 0.25f);
            animator.SetFloat(multiplicadorId, velocidad / velocidadClipCorrer);
        }
        else
        {
            Animar("Caminar", 0.25f);
            animator.SetFloat(multiplicadorId, velocidad / velocidadClipCaminar);
        }
    }

    private float DistanciaRielCacheada()
    {
        if(Time.time >= siguienteDistancia)
        {
            siguienteDistancia = Time.time + 0.25f;
            distanciaAlJugador = DistanciaRiel(transform.position, jugador.position);
        }
        return distanciaAlJugador;
    }

    private void ConstruirRiel()
    {
        int total = filas * columnas;
        centros = new Vector3[total];
        celdaValida = new bool[total];
        conexiones = new bool[total, 4];

        for(int i = 0; i < filas; i++)
        {
            for(int j = 0; j < columnas; j++)
            {
                int celda = i * columnas + j;
                Vector3 teorico = CentroTeorico(i, j);
                NavMeshHit golpe;
                if(NavMesh.SamplePosition(teorico, out golpe, 1.5f, NavMesh.AllAreas) && golpe.position.y < teorico.y + 1f && Plano(golpe.position - teorico).magnitude < 1.5f)
                {
                    centros[celda] = golpe.position;
                    celdaValida[celda] = true;
                }
                else
                    centros[celda] = teorico;
            }
        }

        NavMeshPath camino = new NavMeshPath();
        for(int i = 0; i < filas; i++)
        {
            for(int j = 0; j < columnas; j++)
            {
                int celda = i * columnas + j;
                if(celdaValida[celda] == false) continue;

                for(int direccion = 1; direccion <= 2; direccion++)
                {
                    int fila = i + desplazamientoFila[direccion];
                    int columna = j + desplazamientoColumna[direccion];
                    if(fila < 0 || fila >= filas || columna < 0 || columna >= columnas) continue;

                    int vecina = fila * columnas + columna;
                    if(celdaValida[vecina] == false) continue;
                    if(NavMesh.CalculatePath(centros[celda], centros[vecina], NavMesh.AllAreas, camino) == false) continue;
                    if(camino.status != NavMeshPathStatus.PathComplete) continue;
                    if(LargoCamino(camino) > tamanoCelda * 1.3f) continue;

                    conexiones[celda, direccion] = true;
                    conexiones[vecina, (direccion + 2) % 4] = true;
                }
            }
        }
    }

    private Vector3 CentroTeorico(int fila, int columna)
    {
        return centroLaberinto + new Vector3((columna - (columnas - 1) * 0.5f) * tamanoCelda, 0f, ((filas - 1) * 0.5f - fila) * tamanoCelda);
    }

    private int Celda(Vector3 posicion)
    {
        int columna = Mathf.Clamp(Mathf.RoundToInt((posicion.x - centroLaberinto.x) / tamanoCelda + (columnas - 1) * 0.5f), 0, columnas - 1);
        int fila = Mathf.Clamp(Mathf.RoundToInt((filas - 1) * 0.5f - (posicion.z - centroLaberinto.z) / tamanoCelda), 0, filas - 1);
        int celda = fila * columnas + columna;
        if(celdaValida[celda] == true) return celda;

        int mejor = celda;
        float mejorDistancia = float.MaxValue;
        for(int k = 0; k < celdaValida.Length; k++)
        {
            if(celdaValida[k] == false) continue;
            float d = Plano(centros[k] - posicion).sqrMagnitude;
            if(d < mejorDistancia)
            {
                mejorDistancia = d;
                mejor = k;
            }
        }
        return mejor;
    }

    private int Vecina(int celda, int direccion)
    {
        int fila = celda / columnas + desplazamientoFila[direccion];
        int columna = celda % columnas + desplazamientoColumna[direccion];
        return fila * columnas + columna;
    }

    private int DireccionEntre(int desde, int hasta)
    {
        for(int direccion = 0; direccion < 4; direccion++)
            if(conexiones[desde, direccion] == true && Vecina(desde, direccion) == hasta)
                return direccion;
        return 0;
    }

    private Vector3 VectorDireccion(int direccion)
    {
        switch(direccion)
        {
            case 0: return Vector3.forward;
            case 1: return Vector3.right;
            case 2: return Vector3.back;
            default: return Vector3.left;
        }
    }

    private int DireccionCardinal(Vector3 vector)
    {
        vector = Plano(vector);
        if(Mathf.Abs(vector.x) > Mathf.Abs(vector.z))
            return vector.x > 0f ? 1 : 3;
        return vector.z > 0f ? 0 : 2;
    }

    private List<int> RutaCeldas(int desde, int hasta)
    {
        List<int> lista = new List<int>();
        if(desde == hasta)
        {
            lista.Add(desde);
            return lista;
        }

        int total = filas * columnas;
        int[] previa = new int[total];
        for(int k = 0; k < total; k++) previa[k] = -1;
        Queue<int> cola = new Queue<int>();
        cola.Enqueue(desde);
        previa[desde] = desde;

        while(cola.Count > 0)
        {
            int celda = cola.Dequeue();
            if(celda == hasta) break;

            for(int direccion = 0; direccion < 4; direccion++)
            {
                if(conexiones[celda, direccion] == false) continue;
                int vecina = Vecina(celda, direccion);
                if(previa[vecina] != -1) continue;
                previa[vecina] = celda;
                cola.Enqueue(vecina);
            }
        }

        if(previa[hasta] == -1) return lista;

        for(int celda = hasta; celda != desde; celda = previa[celda])
            lista.Add(celda);
        lista.Add(desde);
        lista.Reverse();
        return lista;
    }

    public float DistanciaRiel(Vector3 desde, Vector3 hasta)
    {
        List<int> celdas = RutaCeldas(Celda(desde), Celda(hasta));
        if(celdas.Count == 0) return float.MaxValue;
        if(celdas.Count == 1) return Plano(hasta - desde).magnitude;

        float total = Plano(centros[celdas[1]] - desde).magnitude;
        total += (celdas.Count - 2) * tamanoCelda;
        total += Plano(hasta - centros[celdas[celdas.Count - 1]]).magnitude;
        return total;
    }

    private List<Vector3> RutaCaminando(Vector3 desde, Vector3 hasta)
    {
        List<Vector3> puntos = new List<Vector3>();
        List<int> celdas = RutaCeldas(Celda(desde), Celda(hasta));
        if(celdas.Count == 0) return puntos;

        int inicio = 0;
        if(celdas.Count >= 2 && Vector3.Dot(Plano(desde - centros[celdas[0]]), Plano(centros[celdas[1]] - centros[celdas[0]])) > 0f)
            inicio = 1;
        for(int k = inicio; k < celdas.Count; k++)
            puntos.Add(centros[celdas[k]]);
        return puntos;
    }

    private List<Vector3> RutaEmbestida(Vector3 desde, Vector3 objetivo, out int indiceObjetivo)
    {
        List<Vector3> puntos = new List<Vector3>();
        indiceObjetivo = -1;
        int celdaDesde = Celda(desde);
        int celdaHasta = Celda(objetivo);
        List<int> celdas = RutaCeldas(celdaDesde, celdaHasta);
        if(celdas.Count == 0) return puntos;

        int direccion = celdas.Count >= 2 ? DireccionEntre(celdas[celdas.Count - 2], celdas[celdas.Count - 1]) : DireccionCardinal(objetivo - desde);
        Vector3 vector = VectorDireccion(direccion);

        int inicio = 0;
        if(celdas.Count >= 2 && Vector3.Dot(Plano(desde - centros[celdas[0]]), Plano(centros[celdas[1]] - centros[celdas[0]])) > 0f)
            inicio = 1;
        for(int k = inicio; k < celdas.Count - 1; k++)
            puntos.Add(centros[celdas[k]]);

        Vector3 centroFinal = centros[celdaHasta];
        float proyeccion = Mathf.Clamp(Vector3.Dot(Plano(objetivo - centroFinal), vector), -tamanoCelda * 0.5f, tamanoCelda * 0.5f);
        Vector3 puntoObjetivo = centroFinal + vector * proyeccion;
        if(proyeccion > 0.05f)
            puntos.Add(centroFinal);
        puntos.Add(puntoObjetivo);
        indiceObjetivo = puntos.Count - 1;
        if(proyeccion < -0.05f)
            puntos.Add(centroFinal);

        int celda = celdaHasta;
        int guarda = 0;
        while(conexiones[celda, direccion] == true && guarda < 30)
        {
            celda = Vecina(celda, direccion);
            puntos.Add(centros[celda]);
            guarda++;
        }
        return puntos;
    }

    private static Vector3 Plano(Vector3 vector)
    {
        vector.y = 0f;
        return vector;
    }

    private static float LargoCamino(NavMeshPath camino)
    {
        float largo = 0f;
        for(int k = 1; k < camino.corners.Length; k++)
            largo += Vector3.Distance(camino.corners[k - 1], camino.corners[k]);
        return largo;
    }

    void OnDrawGizmosSelected()
    {
        if(conexiones == null) return;

        Gizmos.color = Color.cyan;
        for(int celda = 0; celda < centros.Length; celda++)
        {
            if(celdaValida[celda] == false) continue;
            for(int direccion = 1; direccion <= 2; direccion++)
                if(conexiones[celda, direccion] == true)
                    Gizmos.DrawLine(centros[celda] + Vector3.up * 0.2f, centros[Vecina(celda, direccion)] + Vector3.up * 0.2f);
        }
    }
}
