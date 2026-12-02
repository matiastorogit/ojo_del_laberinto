using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Escenas")]
    [SerializeField] private string gameSceneName = "Laberinto_Prototipo";

    [Header("UI Opcional")]
    [SerializeField] private GameObject optionsPanel;
    [Tooltip("Panel de carga antiguo de la escena. Ya no se usa: la carga la hace PantallaCarga.")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider loadingBar;

    [Header("Navegacion con teclado / mando (opcional)")]
    [SerializeField] private Selectable primerBoton;
    [SerializeField] private Selectable botonOpciones;

    private Slider sliderVolumen;
    private bool iniciandoJuego;

    private void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);

        if (primerBoton == null) primerBoton = BuscarSelectable("PlayButton");
        if (botonOpciones == null) botonOpciones = BuscarSelectable("OptionsButton");

        if (optionsPanel != null)
        {
            sliderVolumen = optionsPanel.GetComponentInChildren<Slider>(true);
            if (sliderVolumen != null)
                sliderVolumen.SetValueWithoutNotify(Mathf.Lerp(sliderVolumen.minValue, sliderVolumen.maxValue, AudioUI.Volumen));
        }

        UIFabrica.Seleccionar(primerBoton);
    }

    private void Update()
    {
        if (optionsPanel == null || optionsPanel.activeSelf == false) return;

        bool atras = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                     || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (atras) ToggleOptions();
    }

    public void PlayGameAsync()
    {
        if (iniciandoJuego || PantallaCarga.Cargando) return;

        iniciandoJuego = true;
        PantallaCarga.Cargar(gameSceneName);

        if (PantallaCarga.Cargando == false) iniciandoJuego = false;
    }

    public void ToggleOptions()
    {
        if (optionsPanel == null) return;

        bool abrir = optionsPanel.activeSelf == false;
        optionsPanel.SetActive(abrir);

        if (abrir)
        {
            UIFabrica.Seleccionar(sliderVolumen != null ? sliderVolumen : optionsPanel.GetComponentInChildren<Selectable>());
        }
        else
        {
            AudioUI.Guardar();
            UIFabrica.Seleccionar(botonOpciones != null ? botonOpciones : primerBoton);
        }
    }

    public void SetVolume(float volume)
    {
        float normalizado = sliderVolumen != null
            ? Mathf.InverseLerp(sliderVolumen.minValue, sliderVolumen.maxValue, volume)
            : (volume > 1f ? volume / 100f : volume);
        AudioUI.FijarVolumen(normalizado);
    }

    public void QuitGame()
    {
        AudioUI.Guardar();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private static Selectable BuscarSelectable(string nombre)
    {
        GameObject go = GameObject.Find(nombre);
        return go != null ? go.GetComponent<Selectable>() : null;
    }
}
