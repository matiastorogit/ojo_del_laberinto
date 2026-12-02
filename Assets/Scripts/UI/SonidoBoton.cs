using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SonidoBoton : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerClickHandler, ISubmitHandler
{
    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    private bool Activo => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Activo) AudioUI.Hover();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (eventData is PointerEventData || AudioUI.SeleccionSilenciada) return;
        if (Activo) AudioUI.Hover();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Activo) AudioUI.Click();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (Activo) AudioUI.Click();
    }

    public static void AgregarATodos()
    {
        foreach (Button boton in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (boton.GetComponent<SonidoBoton>() == null)
                boton.gameObject.AddComponent<SonidoBoton>();
        }
    }
}
