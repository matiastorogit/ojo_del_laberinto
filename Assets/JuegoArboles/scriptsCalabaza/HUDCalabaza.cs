using TMPro;
using UnityEngine;

public class HUDCalabaza : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI counterText;
    [SerializeField] private ControladorPuntaje controladorPuntaje;

    private int totalInLevel;

    private void Awake()
    {
        if (controladorPuntaje == null)
            controladorPuntaje = FindFirstObjectByType<ControladorPuntaje>();

        totalInLevel = 0;
        foreach (ControladorCofre cofre in FindObjectsByType<ControladorCofre>(FindObjectsSortMode.None))
            if (cofre.prefabMoneda != null)
                totalInLevel++;
    }

    private void OnEnable()
    {
        controladorPuntaje.alCambiarMonedas.AddListener(UpdateText);
        UpdateText(controladorPuntaje.monedasObtenidas);
    }

    private void OnDisable()
    {
        controladorPuntaje.alCambiarMonedas.RemoveListener(UpdateText);
    }

    private void UpdateText(int collected)
    {
        if (counterText != null)
            counterText.text = $"{collected} / {totalInLevel}";
    }
}
