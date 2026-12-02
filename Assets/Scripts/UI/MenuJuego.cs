using System.Collections;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuJuego : MonoBehaviour
{
    private const string EscenaMenuPrincipal = "MainMenu";

    private enum Estado { Jugando, Pausa, Opciones, Muerte, Victoria }

    public static MenuJuego Instancia { get; private set; }

    public static bool MenuAbierto => Instancia != null && Instancia.estado != Estado.Jugando;

    private Estado estado = Estado.Jugando;
    private Estado estadoAntesDeOpciones = Estado.Pausa;
    private bool reintentarElegido;

    private CanvasGroup grupo;
    private GameObject fondo;
    private GameObject panelPausa;
    private GameObject panelOpciones;
    private GameObject panelMuerte;
    private CanvasGroup grupoMuerte;
    private Button primerBotonPausa;
    private Button botonOpcionesPausa;
    private Button primerBotonMuerte;
    private Slider sliderVolumen;
    private TextMeshProUGUI textoVolumen;
    private GameObject panelVictoria;
    private CanvasGroup grupoVictoria;
    private TextMeshProUGUI tituloVictoria;
    private TextMeshProUGUI subtituloVictoria;
    private TextMeshProUGUI textoEstadisticas;
    private Button primerBotonVictoria;
    private CanvasGroup grupoAviso;
    private TextMeshProUGUI textoAviso;
    private Coroutine rutinaAviso;
    private int muertes;

    private ControladorJugador jugador;
    private StarterAssetsInputs entradas;
    private PlayerInput playerInput;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        CrearSiHaceFalta();
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        CrearSiHaceFalta();
    }

    private static void CrearSiHaceFalta()
    {
        if (Instancia != null) return;
        if (FindFirstObjectByType<ControladorJugador>() == null) return;

        Canvas canvas = UIFabrica.CrearCanvas("MenuJuego", 500);
        canvas.gameObject.AddComponent<MenuJuego>();
    }

    private void Awake()
    {
        Instancia = this;
        UIFabrica.AsegurarEventSystem();

        jugador = FindFirstObjectByType<ControladorJugador>();
        entradas = jugador != null ? jugador.GetComponent<StarterAssetsInputs>() : null;
        if (entradas == null) entradas = FindFirstObjectByType<StarterAssetsInputs>();
        playerInput = entradas != null ? entradas.GetComponent<PlayerInput>() : null;

        Construir();
        MostrarSolo(null);

        gameObject.AddComponent<ControladorVictoria>();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AplicarCursor(false);
    }

    private void OnDestroy()
    {
        if (Instancia != this) return;

        Instancia = null;
        if (estado != Estado.Jugando)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }

    private void Update()
    {
        if (PantallaCarga.Cargando) return;

        if (estado != Estado.Jugando && Time.timeScale != 0f) Time.timeScale = 0f;

        bool pausaPulsada = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        bool atrasPulsado = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

        switch (estado)
        {
            case Estado.Jugando:
                if (pausaPulsada && (jugador == null || jugador.estaMuerto == false) && ControladorVictoria.Ganado == false) Pausar();
                break;
            case Estado.Pausa:
                if (pausaPulsada || atrasPulsado) Continuar();
                break;
            case Estado.Opciones:
                if (pausaPulsada || atrasPulsado) CerrarOpciones();
                break;
        }
    }

    public void Pausar()
    {
        if (estado != Estado.Jugando) return;

        estado = Estado.Pausa;
        Congelar(true);
        MostrarSolo(panelPausa);
        UIFabrica.Seleccionar(primerBotonPausa);
    }

    public void Continuar()
    {
        if (estado != Estado.Pausa) return;

        estado = Estado.Jugando;
        MostrarSolo(null);
        Congelar(false);
    }

    private void AbrirOpciones()
    {
        estadoAntesDeOpciones = estado;
        estado = Estado.Opciones;
        sliderVolumen.SetValueWithoutNotify(Mathf.Round(AudioUI.Volumen * 100f));
        ActualizarTextoVolumen(sliderVolumen.value);
        MostrarSolo(panelOpciones);
        UIFabrica.Seleccionar(sliderVolumen);
    }

    private void CerrarOpciones()
    {
        AudioUI.Guardar();
        estado = estadoAntesDeOpciones;
        MostrarSolo(panelPausa);
        UIFabrica.Seleccionar(botonOpcionesPausa);
    }

    private void CambiarVolumen(float valor)
    {
        AudioUI.FijarVolumen(valor / 100f);
        ActualizarTextoVolumen(valor);
    }

    private void ActualizarTextoVolumen(float valor)
    {
        textoVolumen.text = Mathf.RoundToInt(valor) + "%";
    }

    public IEnumerator EsperarDecisionMuerte()
    {
        if (estado == Estado.Opciones || estado == Estado.Pausa) MostrarSolo(null);

        estado = Estado.Muerte;
        reintentarElegido = false;
        muertes++;
        Congelar(true);
        grupoMuerte.alpha = 0f;
        grupoMuerte.interactable = true;
        MostrarSolo(panelMuerte);

        float tiempo = 0f;
        const float duracion = 0.5f;
        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            grupoMuerte.alpha = Mathf.SmoothStep(0f, 1f, tiempo / duracion);
            yield return null;
        }
        grupoMuerte.alpha = 1f;
        UIFabrica.Seleccionar(primerBotonMuerte);

        while (reintentarElegido == false) yield return null;

        estado = Estado.Jugando;
        MostrarSolo(null);
        Congelar(false);
    }

    public void MostrarVictoria(ControladorVictoria.Motivo motivo, int calabazas, int totalCalabazas, float segundos)
    {
        if (estado == Estado.Victoria) return;
        StartCoroutine(_MostrarVictoria(motivo, calabazas, totalCalabazas, segundos));
    }

    private IEnumerator _MostrarVictoria(ControladorVictoria.Motivo motivo, int calabazas, int totalCalabazas, float segundos)
    {
        estado = Estado.Victoria;
        Congelar(true);

        bool porSalida = motivo == ControladorVictoria.Motivo.Salida;
        tituloVictoria.text = porSalida ? "¡HAS ESCAPADO!" : "¡VICTORIA!";
        subtituloVictoria.text = porSalida
            ? "Encontraste la salida del laberinto."
            : "Conseguiste todas las calabazas.";

        int minutos = Mathf.FloorToInt(segundos / 60f);
        int resto = Mathf.FloorToInt(segundos % 60f);
        textoEstadisticas.text =
            $"Calabazas   <b>{calabazas} / {totalCalabazas}</b>\n" +
            $"Tiempo   <b>{minutos:00}:{resto:00}</b>\n" +
            $"Muertes   <b>{muertes}</b>";

        grupoVictoria.alpha = 0f;
        grupoVictoria.interactable = true;
        MostrarSolo(panelVictoria);
        if (grupoAviso != null) grupoAviso.alpha = 0f;

        float tiempo = 0f;
        const float duracion = 0.6f;
        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            grupoVictoria.alpha = Mathf.SmoothStep(0f, 1f, tiempo / duracion);
            yield return null;
        }
        grupoVictoria.alpha = 1f;
        UIFabrica.Seleccionar(primerBotonVictoria);
    }

    public void MostrarAviso(string texto)
    {
        if (rutinaAviso != null) StopCoroutine(rutinaAviso);
        rutinaAviso = StartCoroutine(_Aviso(texto));
    }

    private IEnumerator _Aviso(string texto)
    {
        textoAviso.text = texto;
        const float fundido = 0.25f;
        const float visible = 3f;

        for (float t = grupoAviso.alpha * fundido; t < fundido; t += Time.unscaledDeltaTime)
        {
            grupoAviso.alpha = t / fundido;
            yield return null;
        }
        grupoAviso.alpha = 1f;

        yield return new WaitForSecondsRealtime(visible);

        for (float t = 0f; t < fundido * 2f; t += Time.unscaledDeltaTime)
        {
            grupoAviso.alpha = 1f - t / (fundido * 2f);
            yield return null;
        }
        grupoAviso.alpha = 0f;
        rutinaAviso = null;
    }

    private void Reintentar()
    {
        if (estado != Estado.Muerte || PantallaCarga.Cargando) return;
        grupoMuerte.interactable = false;
        reintentarElegido = true;
    }

    private void ReiniciarNivel()
    {
        if (PantallaCarga.Cargando) return;
        grupo.interactable = false;
        PantallaCarga.RecargarActual();
        if (PantallaCarga.Cargando == false) grupo.interactable = true;
    }

    private void IrAlMenuPrincipal()
    {
        if (PantallaCarga.Cargando) return;
        AudioUI.Guardar();
        grupo.interactable = false;
        PantallaCarga.Cargar(EscenaMenuPrincipal);
        if (PantallaCarga.Cargando == false) grupo.interactable = true;
    }

    private void Congelar(bool congelar)
    {
        Time.timeScale = congelar ? 0f : 1f;
        AudioListener.pause = congelar;

        if (entradas != null)
        {
            entradas.move = Vector2.zero;
            entradas.look = Vector2.zero;
            entradas.jump = false;
            entradas.sprint = false;
            entradas.cursorInputForLook = congelar == false;
        }

        if (playerInput != null)
        {
            if (congelar) playerInput.DeactivateInput();
            else playerInput.ActivateInput();
        }

        AplicarCursor(congelar);
    }

    private void AplicarCursor(bool menuAbierto)
    {
        bool bloquear = menuAbierto == false && (entradas == null || entradas.cursorLocked);
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = bloquear == false;
    }

    private void MostrarSolo(GameObject panel)
    {
        panelPausa.SetActive(panel == panelPausa);
        panelOpciones.SetActive(panel == panelOpciones);
        panelMuerte.SetActive(panel == panelMuerte);
        panelVictoria.SetActive(panel == panelVictoria);
        fondo.SetActive(panel != null && panel != panelMuerte);

        grupo.blocksRaycasts = panel != null;
        grupo.interactable = panel != null;
    }

    private void Construir()
    {
        grupo = GetComponent<CanvasGroup>();
        Transform raiz = transform;

        Image fondoAviso = UIFabrica.CrearImagen("Aviso", raiz, new Color(0f, 0f, 0f, 0.7f));
        RectTransform rectAviso = fondoAviso.rectTransform;
        rectAviso.anchorMin = rectAviso.anchorMax = new Vector2(0.5f, 0f);
        rectAviso.pivot = new Vector2(0.5f, 0f);
        rectAviso.anchoredPosition = new Vector2(0f, 150f);
        rectAviso.sizeDelta = new Vector2(1100f, 76f);
        grupoAviso = fondoAviso.gameObject.AddComponent<CanvasGroup>();
        grupoAviso.alpha = 0f;
        grupoAviso.blocksRaycasts = false;
        grupoAviso.interactable = false;
        textoAviso = UIFabrica.CrearTexto("Texto", rectAviso, "", 32f, UIFabrica.ColorTexto);
        UIFabrica.Estirar(textoAviso.rectTransform);

        Image imagenFondo = UIFabrica.CrearImagen("Fondo", raiz, UIFabrica.ColorFondo, true);
        UIFabrica.Estirar(imagenFondo.rectTransform);
        fondo = imagenFondo.gameObject;

        RectTransform pausa = UIFabrica.CrearColumna("PanelPausa", raiz, 560f, 18f, 48, UIFabrica.ColorPanel);
        panelPausa = pausa.gameObject;
        Titulo(pausa, "PAUSA", UIFabrica.ColorTexto);
        primerBotonPausa = UIFabrica.CrearBoton("Continuar", pausa, "CONTINUAR", Continuar);
        botonOpcionesPausa = UIFabrica.CrearBoton("Opciones", pausa, "OPCIONES", AbrirOpciones);
        UIFabrica.CrearBoton("MenuPrincipal", pausa, "MENÚ PRINCIPAL", IrAlMenuPrincipal);
        Pista(pausa, "Esc para volver al juego");

        RectTransform opciones = UIFabrica.CrearColumna("PanelOpciones", raiz, 620f, 18f, 48, UIFabrica.ColorPanel);
        panelOpciones = opciones.gameObject;
        Titulo(opciones, "OPCIONES", UIFabrica.ColorTexto);

        RectTransform filaEtiqueta = UIFabrica.CrearRect("FilaVolumen", opciones);
        UIFabrica.FijarAlto(filaEtiqueta, 44f);
        TextMeshProUGUI etiqueta = UIFabrica.CrearTexto("Etiqueta", filaEtiqueta, "Volumen", 30f, UIFabrica.ColorTexto, TextAlignmentOptions.Left);
        UIFabrica.Estirar(etiqueta.rectTransform);
        textoVolumen = UIFabrica.CrearTexto("Valor", filaEtiqueta, "100%", 30f, UIFabrica.ColorTexto, TextAlignmentOptions.Right);
        UIFabrica.Estirar(textoVolumen.rectTransform);

        sliderVolumen = UIFabrica.CrearSlider("SliderVolumen", opciones, 0f, 100f, 100f);
        sliderVolumen.onValueChanged.AddListener(CambiarVolumen);

        Espacio(opciones, 12f);
        UIFabrica.CrearBoton("Volver", opciones, "VOLVER", CerrarOpciones);

        RectTransform muerte = UIFabrica.CrearColumna("PanelMuerte", raiz, 600f, 20f, 0, Color.clear);
        panelMuerte = muerte.gameObject;
        grupoMuerte = panelMuerte.AddComponent<CanvasGroup>();
        Titulo(muerte, "HAS MUERTO", UIFabrica.ColorAcento, 110f);
        Espacio(muerte, 30f);
        primerBotonMuerte = UIFabrica.CrearBoton("Reintentar", muerte, "REINTENTAR", Reintentar);
        UIFabrica.CrearBoton("ReiniciarNivel", muerte, "REINICIAR NIVEL", ReiniciarNivel);
        UIFabrica.CrearBoton("MenuPrincipal", muerte, "MENÚ PRINCIPAL", IrAlMenuPrincipal);
        Pista(muerte, "Reintentar te devuelve al inicio sin perder lo conseguido");

        RectTransform victoria = UIFabrica.CrearColumna("PanelVictoria", raiz, 680f, 18f, 56, UIFabrica.ColorPanel);
        panelVictoria = victoria.gameObject;
        grupoVictoria = panelVictoria.AddComponent<CanvasGroup>();
        tituloVictoria = Titulo(victoria, "¡VICTORIA!", new Color(0.96f, 0.72f, 0.25f, 1f), 80f);
        subtituloVictoria = Pista(victoria, "");

        textoEstadisticas = UIFabrica.CrearTexto("Estadisticas", victoria, "", 34f, UIFabrica.ColorTexto);
        textoEstadisticas.lineSpacing = 25f;
        UIFabrica.FijarAlto(textoEstadisticas, 170f);

        primerBotonVictoria = UIFabrica.CrearBoton("JugarDeNuevo", victoria, "JUGAR DE NUEVO", ReiniciarNivel);
        UIFabrica.CrearBoton("MenuPrincipal", victoria, "MENÚ PRINCIPAL", IrAlMenuPrincipal);
    }

    private static TextMeshProUGUI Titulo(Transform padre, string texto, Color color, float tamanoMaximo = 64f)
    {
        TextMeshProUGUI titulo = UIFabrica.CrearTexto("Titulo", padre, texto, tamanoMaximo, color, TextAlignmentOptions.Center, FontStyles.Bold);
        titulo.characterSpacing = 6f;
        titulo.textWrappingMode = TextWrappingModes.NoWrap;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 32f;
        titulo.fontSizeMax = tamanoMaximo;
        UIFabrica.FijarAlto(titulo, tamanoMaximo + 36f);
        return titulo;
    }

    private static TextMeshProUGUI Pista(Transform padre, string texto)
    {
        TextMeshProUGUI pista = UIFabrica.CrearTexto("Pista", padre, texto, 22f, UIFabrica.ColorTextoSuave, TextAlignmentOptions.Center, FontStyles.Italic);
        UIFabrica.FijarAlto(pista, 40f);
        return pista;
    }

    private static void Espacio(Transform padre, float alto)
    {
        RectTransform espacio = UIFabrica.CrearRect("Espacio", padre);
        UIFabrica.FijarAlto(espacio, alto);
    }
}
