using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UIFabrica
{
    public static readonly Color ColorFondo = new Color(0f, 0f, 0f, 0.65f);
    public static readonly Color ColorPanel = new Color(0.06f, 0.05f, 0.06f, 0.94f);
    public static readonly Color ColorBoton = new Color(0.17f, 0.14f, 0.15f, 1f);
    public static readonly Color ColorBotonResaltado = new Color(0.48f, 0.09f, 0.09f, 1f);
    public static readonly Color ColorBotonPulsado = new Color(0.32f, 0.05f, 0.05f, 1f);
    public static readonly Color ColorTexto = new Color(0.93f, 0.89f, 0.83f, 1f);
    public static readonly Color ColorTextoSuave = new Color(0.93f, 0.89f, 0.83f, 0.7f);
    public static readonly Color ColorAcento = new Color(0.78f, 0.12f, 0.1f, 1f);

    public static Canvas CrearCanvas(string nombre, int orden)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;

        CanvasScaler escalador = go.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static RectTransform CrearRect(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    public static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static Image CrearImagen(string nombre, Transform padre, Color color, bool bloqueaClics = false)
    {
        RectTransform rect = CrearRect(nombre, padre);
        Image imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = bloqueaClics;
        return imagen;
    }

    public static TextMeshProUGUI CrearTexto(string nombre, Transform padre, string texto, float tamano, Color color,
        TextAlignmentOptions alineacion = TextAlignmentOptions.Center, FontStyles estilo = FontStyles.Normal)
    {
        RectTransform rect = CrearRect(nombre, padre);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.color = color;
        tmp.alignment = alineacion;
        tmp.fontStyle = estilo;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static RectTransform CrearColumna(string nombre, Transform padre, float ancho, float espaciado, int relleno, Color colorFondo)
    {
        RectTransform rect = CrearRect(nombre, padre);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(ancho, 0f);

        if (colorFondo.a > 0f)
        {
            Image fondo = rect.gameObject.AddComponent<Image>();
            fondo.color = colorFondo;
        }

        VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = espaciado;
        layout.padding = new RectOffset(relleno, relleno, relleno, relleno);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter ajuste = rect.gameObject.AddComponent<ContentSizeFitter>();
        ajuste.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rect;
    }

    public static void FijarAlto(Component componente, float alto)
    {
        LayoutElement elemento = componente.GetComponent<LayoutElement>();
        if (elemento == null) elemento = componente.gameObject.AddComponent<LayoutElement>();
        elemento.minHeight = alto;
        elemento.preferredHeight = alto;
    }

    public static Button CrearBoton(string nombre, Transform padre, string texto, UnityAction accion)
    {
        Image imagen = CrearImagen(nombre, padre, Color.white, true);
        Button boton = imagen.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;

        ColorBlock colores = boton.colors;
        colores.normalColor = ColorBoton;
        colores.highlightedColor = ColorBotonResaltado;
        colores.selectedColor = ColorBotonResaltado;
        colores.pressedColor = ColorBotonPulsado;
        colores.disabledColor = new Color(0.12f, 0.12f, 0.12f, 0.6f);
        colores.colorMultiplier = 1f;
        colores.fadeDuration = 0.08f;
        boton.colors = colores;

        if (accion != null) boton.onClick.AddListener(accion);

        TextMeshProUGUI etiqueta = CrearTexto("Texto", boton.transform, texto, 34f, ColorTexto, TextAlignmentOptions.Center, FontStyles.Bold);
        etiqueta.characterSpacing = 4f;
        Estirar(etiqueta.rectTransform);

        FijarAlto(boton, 74f);
        boton.gameObject.AddComponent<SonidoBoton>();
        return boton;
    }

    public static Slider CrearSlider(string nombre, Transform padre, float minimo, float maximo, float valor)
    {
        RectTransform raiz = CrearRect(nombre, padre);
        FijarAlto(raiz, 40f);
        Slider slider = raiz.gameObject.AddComponent<Slider>();

        Image fondo = CrearImagen("Fondo", raiz, new Color(1f, 1f, 1f, 0.15f), true);
        fondo.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        fondo.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        fondo.rectTransform.sizeDelta = new Vector2(0f, 10f);

        RectTransform areaRelleno = CrearRect("Area Relleno", raiz);
        areaRelleno.anchorMin = new Vector2(0f, 0.5f);
        areaRelleno.anchorMax = new Vector2(1f, 0.5f);
        areaRelleno.sizeDelta = new Vector2(-20f, 10f);
        Image relleno = CrearImagen("Relleno", areaRelleno, ColorAcento);
        relleno.rectTransform.sizeDelta = new Vector2(10f, 0f);

        RectTransform areaManija = CrearRect("Area Manija", raiz);
        Estirar(areaManija);
        areaManija.offsetMin = new Vector2(10f, 0f);
        areaManija.offsetMax = new Vector2(-10f, 0f);
        Image manija = CrearImagen("Manija", areaManija, Color.white, true);
        manija.rectTransform.sizeDelta = new Vector2(22f, 0f);

        slider.fillRect = relleno.rectTransform;
        slider.handleRect = manija.rectTransform;
        slider.targetGraphic = manija;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = minimo;
        slider.maxValue = maximo;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(valor);

        ColorBlock colores = slider.colors;
        colores.normalColor = ColorTexto;
        colores.highlightedColor = Color.white;
        colores.selectedColor = ColorAcento;
        colores.pressedColor = ColorBotonResaltado;
        slider.colors = colores;
        return slider;
    }

    public static void AsegurarEventSystem()
    {
        if (EventSystem.current != null) return;
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
        InputSystemUIInputModule modulo = go.AddComponent<InputSystemUIInputModule>();
        modulo.AssignDefaultActions();
    }

    public static void Seleccionar(Selectable elemento)
    {
        EventSystem sistema = EventSystem.current;
        if (sistema == null || elemento == null) return;

        AudioUI.SilenciarSeleccionEsteFrame();
        sistema.SetSelectedGameObject(null);
        sistema.SetSelectedGameObject(elemento.gameObject);
    }
}
