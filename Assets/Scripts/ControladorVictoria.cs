using System.Collections;
using StarterAssets;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class ControladorVictoria : MonoBehaviour
{
    private const float RetrasoPantalla = 1.2f;

    public static readonly bool AtajoPruebaActivo = false;
    private const float DistanciaAtajo = 3f;

    public enum Motivo { Calabazas, Salida }

    public static ControladorVictoria Instancia { get; private set; }

    public static bool Ganado => Instancia != null && Instancia.ganado;

    public int TotalCalabazas { get; private set; }
    public int CalabazasObtenidas => puntaje != null ? puntaje.monedasObtenidas : 0;

    public bool TieneTodas => TotalCalabazas > 0 && CalabazasObtenidas >= TotalCalabazas;

    private ControladorJugador jugador;
    private ControladorPuntaje puntaje;
    private Transform salida;
    private float radioSalida = 3f;
    private bool ganado;

    private void Awake()
    {
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        jugador = FindFirstObjectByType<ControladorJugador>();
        puntaje = FindFirstObjectByType<ControladorPuntaje>();

        TotalCalabazas = 0;
        foreach (ControladorCofre cofre in FindObjectsByType<ControladorCofre>(FindObjectsSortMode.None))
            if (cofre.prefabMoneda != null)
                TotalCalabazas++;

        ControladorOneEye monstruo = FindFirstObjectByType<ControladorOneEye>();
        if (monstruo != null && monstruo.puntoSalida != null)
        {
            salida = monstruo.puntoSalida;
            radioSalida = monstruo.radioSalida;
        }
        else
        {
            Debug.LogWarning("[Victoria] No se encontró el puntoSalida (ControladorOneEye): solo se podrá ganar con las calabazas.");
        }
    }

    private void Update()
    {
        if (ganado || jugador == null || jugador.estaMuerto) return;

        if (AtajoPruebaActivo && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame
            && MenuJuego.MenuAbierto == false && PantallaCarga.Cargando == false)
            TeletransportarCercaDeLaSalida();

        if (TieneTodas)
        {
            StartCoroutine(_Victoria(Motivo.Calabazas));
            return;
        }

        if (salida != null)
        {
            Vector3 diferencia = jugador.transform.position - salida.position;
            diferencia.y = 0f;
            if (diferencia.magnitude <= radioSalida)
                StartCoroutine(_Victoria(Motivo.Salida));
        }
    }

    private void TeletransportarCercaDeLaSalida()
    {
        if (salida == null) { Avisar("No hay salida en este nivel."); return; }

        Vector3 destino = BuscarPuntoCercaDeLaSalida();
        Transform t = jugador.transform;
        Vector3 desplazamiento = destino - t.position;

        Vector3 haciaSalida = salida.position - destino;
        haciaSalida.y = 0f;
        Quaternion rotacion = haciaSalida.sqrMagnitude > 0.01f ? Quaternion.LookRotation(haciaSalida) : t.rotation;

        CharacterController controlador = jugador.GetComponent<CharacterController>();
        if (controlador != null) controlador.enabled = false;
        t.SetPositionAndRotation(destino, rotacion);
        if (controlador != null) controlador.enabled = true;

        ThirdPersonController movimiento = jugador.GetComponent<ThirdPersonController>();
        var campoGiro = typeof(ThirdPersonController).GetField("_cinemachineTargetYaw",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (movimiento != null && campoGiro != null) campoGiro.SetValue(movimiento, rotacion.eulerAngles.y);

        foreach (CinemachineCamera camara in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            if (camara.Follow != null)
                camara.OnTargetObjectWarped(camara.Follow, desplazamiento);

        Avisar("Prueba: estás en el último tramo. Camina hacia el cráneo para ganar.");
    }

    private Vector3 BuscarPuntoCercaDeLaSalida()
    {
        float distancia = radioSalida + DistanciaAtajo;
        NavMeshPath camino = new NavMeshPath();

        if (NavMesh.SamplePosition(jugador.transform.position, out NavMeshHit origen, 3f, NavMesh.AllAreas)
            && NavMesh.SamplePosition(salida.position, out NavMeshHit destino, 3f, NavMesh.AllAreas)
            && NavMesh.CalculatePath(origen.position, destino.position, NavMesh.AllAreas, camino)
            && camino.status == NavMeshPathStatus.PathComplete && camino.corners.Length >= 2)
        {
            float restante = distancia;
            for (int i = camino.corners.Length - 1; i > 0; i--)
            {
                Vector3 b = camino.corners[i];
                Vector3 a = camino.corners[i - 1];
                float tramo = Vector3.Distance(a, b);
                if (tramo >= restante) return Vector3.Lerp(b, a, restante / tramo);
                restante -= tramo;
            }
            return camino.corners[0];
        }

        return BuscarPuntoAlrededorDeLaSalida(distancia);
    }

    private Vector3 BuscarPuntoAlrededorDeLaSalida(float distancia)
    {
        Vector3 mejor = Vector3.zero;
        float mejorLargo = float.MaxValue;
        NavMeshPath camino = new NavMeshPath();

        for (int i = 0; i < 16; i++)
        {
            float angulo = i * Mathf.PI * 2f / 16f;
            Vector3 candidato = salida.position + new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo)) * distancia;
            if (NavMesh.SamplePosition(candidato, out NavMeshHit punto, 2.5f, NavMesh.AllAreas) == false) continue;

            Vector3 plano = punto.position - salida.position;
            plano.y = 0f;
            if (plano.magnitude <= radioSalida + 0.5f) continue;

            if (NavMesh.CalculatePath(punto.position, salida.position, NavMesh.AllAreas, camino) == false
                || camino.status != NavMeshPathStatus.PathComplete) continue;

            float largo = 0f;
            for (int c = 1; c < camino.corners.Length; c++)
                largo += Vector3.Distance(camino.corners[c - 1], camino.corners[c]);

            if (largo < mejorLargo)
            {
                mejorLargo = largo;
                mejor = punto.position;
            }
        }

        if (mejorLargo < float.MaxValue) return mejor;

        Vector3 direccion = jugador.transform.position - salida.position;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.01f) direccion = Vector3.forward;
        return salida.position + direccion.normalized * distancia;
    }

    private static void Avisar(string texto)
    {
        if (MenuJuego.Instancia != null) MenuJuego.Instancia.MostrarAviso(texto);
    }

    private IEnumerator _Victoria(Motivo motivo)
    {
        ganado = true;
        jugador.HacerInvulnerable(9999f);

        yield return new WaitForSecondsRealtime(RetrasoPantalla);

        if (MenuJuego.Instancia != null)
            MenuJuego.Instancia.MostrarVictoria(motivo, CalabazasObtenidas, TotalCalabazas, Time.timeSinceLevelLoad);
    }
}
