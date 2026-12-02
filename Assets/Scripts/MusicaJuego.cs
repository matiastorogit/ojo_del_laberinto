using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicaJuego : MonoBehaviour
{
    private const string EscenaMenuPrincipal = "MainMenu";
    private const string RutaMenu = "Musica/Musica Menu";
    private const string RutaAmbiente = "Musica/Musica Ambiente";
    private const string RutaPersecucion = "Musica/Musica Persecucion";

    private const float VolumenMenu = 0.7f;
    private const float VolumenAmbiente = 0.45f;
    private const float VolumenAmbienteEnPersecucion = 0.12f;
    private const float VolumenPersecucion = 0.75f;
    private const float FactorMenuAbierto = 0.4f;

    private const float FundidoNormal = 0.5f;
    private const float FundidoEntradaPersecucion = 3f;
    private const float FundidoSalidaPersecucion = 0.35f;

    private const float SegundosPersecucionTrasPerder = 5f;
    private const float IntervaloDeteccion = 0.25f;
    private const float IntervaloBuscarEnemigos = 2f;

    private enum Modo { Ninguno, Menu, Juego }

    private static MusicaJuego instancia;

    public static bool EnPersecucion => instancia != null && instancia.enPersecucion;

    private Modo modo = Modo.Ninguno;
    private AudioSource fuenteMenu;
    private AudioSource fuenteAmbiente;
    private AudioSource fuentePersecucion;

    private ControladorJugador jugador;
    private readonly List<ControladorOneEye> ojos = new List<ControladorOneEye>();
    private float siguienteDeteccion;
    private float siguienteBusqueda;
    private float ultimaPersecucion = float.NegativeInfinity;
    private bool enPersecucion;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;

        if (instancia == null)
        {
            GameObject go = new GameObject("MusicaJuego");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<MusicaJuego>();
        }
        instancia.PrepararEscena(SceneManager.GetActiveScene());
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modoCarga)
    {
        if (instancia != null && modoCarga == LoadSceneMode.Single) instancia.PrepararEscena(escena);
    }

    private void Awake()
    {
        fuenteMenu = CrearFuente("Menu");
        fuenteAmbiente = CrearFuente("Ambiente");
        fuentePersecucion = CrearFuente("Persecucion");
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    private AudioSource CrearFuente(string nombre)
    {
        AudioSource fuente = new GameObject(nombre).AddComponent<AudioSource>();
        fuente.transform.SetParent(transform, false);
        fuente.playOnAwake = false;
        fuente.loop = true;
        fuente.volume = 0f;
        fuente.spatialBlend = 0f;
        fuente.priority = 0;
        fuente.ignoreListenerPause = true;
        return fuente;
    }

    private void PrepararEscena(Scene escena)
    {
        jugador = FindFirstObjectByType<ControladorJugador>();

        if (escena.name == EscenaMenuPrincipal) modo = Modo.Menu;
        else if (jugador != null) modo = Modo.Juego;
        else modo = Modo.Ninguno;

        if (modo == Modo.Menu) AsignarClip(fuenteMenu, RutaMenu);
        if (modo == Modo.Juego)
        {
            AsignarClip(fuenteAmbiente, RutaAmbiente);
            AsignarClip(fuentePersecucion, RutaPersecucion);
        }

        ultimaPersecucion = float.NegativeInfinity;
        enPersecucion = false;
        siguienteBusqueda = 0f;
    }

    private static void AsignarClip(AudioSource fuente, string ruta)
    {
        if (fuente.clip != null) return;

        fuente.clip = Resources.Load<AudioClip>(ruta);
        if (fuente.clip == null) Debug.LogWarning($"[MusicaJuego] No se encontro la pista 'Resources/{ruta}'.");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        ActualizarPersecucion();

        bool activa = PantallaCarga.Cargando == false;
        float factorMenu = MenuJuego.MenuAbierto ? FactorMenuAbierto : 1f;
        bool juego = activa && modo == Modo.Juego;

        float objetivoMenu = activa && modo == Modo.Menu ? VolumenMenu : 0f;
        float objetivoAmbiente = juego ? (enPersecucion ? VolumenAmbienteEnPersecucion : VolumenAmbiente) * factorMenu : 0f;
        float objetivoPersecucion = juego && enPersecucion ? VolumenPersecucion * factorMenu : 0f;

        Fundir(fuenteMenu, objetivoMenu, FundidoNormal * dt);
        Fundir(fuenteAmbiente, objetivoAmbiente, FundidoNormal * dt);
        Fundir(fuentePersecucion, objetivoPersecucion,
               (objetivoPersecucion > fuentePersecucion.volume ? FundidoEntradaPersecucion : FundidoSalidaPersecucion) * dt);
    }

    private static void Fundir(AudioSource fuente, float objetivo, float paso)
    {
        if (fuente.clip == null) return;

        if (objetivo > 0f && fuente.isPlaying == false)
        {
            fuente.volume = 0f;
            fuente.Play();
        }

        fuente.volume = Mathf.MoveTowards(fuente.volume, objetivo, paso);

        if (objetivo <= 0f && fuente.volume <= 0f && fuente.isPlaying) fuente.Stop();
    }

    private void ActualizarPersecucion()
    {
        if (modo != Modo.Juego || jugador == null || jugador.estaMuerto || ControladorVictoria.Ganado)
        {
            ultimaPersecucion = float.NegativeInfinity;
            enPersecucion = false;
            return;
        }

        float ahora = Time.unscaledTime;
        if (ahora >= siguienteBusqueda)
        {
            siguienteBusqueda = ahora + IntervaloBuscarEnemigos;
            ojos.Clear();
            ojos.AddRange(FindObjectsByType<ControladorOneEye>(FindObjectsSortMode.None));
        }

        if (MenuJuego.MenuAbierto) ultimaPersecucion += Time.unscaledDeltaTime;

        if (ahora >= siguienteDeteccion)
        {
            siguienteDeteccion = ahora + IntervaloDeteccion;
            if (OneEyePersigue()) ultimaPersecucion = ahora;
        }

        enPersecucion = ahora - ultimaPersecucion < SegundosPersecucionTrasPerder;
    }

    private bool OneEyePersigue()
    {
        foreach (ControladorOneEye ojo in ojos)
        {
            if (ojo == null || ojo.isActiveAndEnabled == false) continue;
            if (ojo.estado == ControladorOneEye.Estado.embistiendo || ojo.estado == ControladorOneEye.Estado.enojado)
                return true;
        }
        return false;
    }
}
