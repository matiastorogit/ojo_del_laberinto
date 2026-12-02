using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PantallaCarga : MonoBehaviour
{
    private const float DuracionFundidoEntrada = 0.3f;
    private const float DuracionFundidoSalida = 0.45f;
    private const float TiempoMinimoVisible = 1.2f;
    private const float VelocidadBarra = 1.4f;

    private static readonly string[] Consejos =
    {
        "Para ganar, consigue todas las calabazas o encuentra la salida.",
        "Pulsa Esc para pausar la partida.",
        "Vuelve a atacar durante un golpe para encadenar un combo.",
        "Al reaparecer eres invulnerable durante unos segundos.",
        "Puedes ajustar el volumen desde Opciones, también en pausa.",
    };

    private static PantallaCarga instancia;

    public static bool Cargando => instancia != null && instancia.cargando;

    private CanvasGroup grupo;
    private RectTransform relleno;
    private TextMeshProUGUI textoCargando;
    private TextMeshProUGUI textoPorcentaje;
    private TextMeshProUGUI textoConsejo;
    private bool cargando;

    public static void Cargar(string escena)
    {
        if (string.IsNullOrEmpty(escena) || Cargando) return;

        if (Application.CanStreamedLevelBeLoaded(escena) == false)
        {
            Debug.LogError($"[PantallaCarga] La escena '{escena}' no esta en la lista de escenas del build. " +
                           "Agregala en File > Build Profiles > Scene List (o usa el menu LAB > Configurar escenas del build).");
            return;
        }

        ObtenerInstancia().StartCoroutine(instancia.Rutina(escena));
    }

    public static void RecargarActual()
    {
        Cargar(SceneManager.GetActiveScene().name);
    }

    private static PantallaCarga ObtenerInstancia()
    {
        if (instancia != null) return instancia;

        Canvas canvas = UIFabrica.CrearCanvas("PantallaCarga", 1000);
        DontDestroyOnLoad(canvas.gameObject);
        instancia = canvas.gameObject.AddComponent<PantallaCarga>();
        instancia.Construir(canvas);
        return instancia;
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    private void Construir(Canvas canvas)
    {
        grupo = canvas.GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        Transform raiz = canvas.transform;

        Image negro = UIFabrica.CrearImagen("Negro", raiz, Color.black, true);
        UIFabrica.Estirar(negro.rectTransform);

        Sprite ilustracion = Resources.Load<Sprite>("UI/Menu");
        if (ilustracion != null)
        {
            Image imagen = UIFabrica.CrearImagen("Ilustracion", raiz, new Color(0.35f, 0.32f, 0.32f, 1f));
            imagen.sprite = ilustracion;
            imagen.rectTransform.anchorMin = imagen.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            AspectRatioFitter ajuste = imagen.gameObject.AddComponent<AspectRatioFitter>();
            ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ajuste.aspectRatio = ilustracion.rect.width / ilustracion.rect.height;
        }

        Image franja = UIFabrica.CrearImagen("Franja", raiz, new Color(0f, 0f, 0f, 0.75f));
        franja.rectTransform.anchorMin = new Vector2(0f, 0f);
        franja.rectTransform.anchorMax = new Vector2(1f, 0f);
        franja.rectTransform.pivot = new Vector2(0.5f, 0f);
        franja.rectTransform.sizeDelta = new Vector2(0f, 230f);

        textoConsejo = UIFabrica.CrearTexto("Consejo", raiz, "", 28f, UIFabrica.ColorTextoSuave, TextAlignmentOptions.Center, FontStyles.Italic);
        ColocarAbajo(textoConsejo.rectTransform, 150f, 50f, 120f);

        textoCargando = UIFabrica.CrearTexto("Cargando", raiz, "Cargando", 40f, UIFabrica.ColorTexto, TextAlignmentOptions.Left, FontStyles.Bold);
        textoCargando.characterSpacing = 6f;
        ColocarAbajo(textoCargando.rectTransform, 95f, 50f, 120f);

        textoPorcentaje = UIFabrica.CrearTexto("Porcentaje", raiz, "0%", 34f, UIFabrica.ColorTexto, TextAlignmentOptions.Right);
        ColocarAbajo(textoPorcentaje.rectTransform, 95f, 50f, 120f);

        Image barra = UIFabrica.CrearImagen("Barra", raiz, new Color(1f, 1f, 1f, 0.15f));
        ColocarAbajo(barra.rectTransform, 70f, 8f, 120f);

        Image imagenRelleno = UIFabrica.CrearImagen("Relleno", barra.transform, UIFabrica.ColorAcento);
        relleno = imagenRelleno.rectTransform;
        relleno.anchorMin = Vector2.zero;
        relleno.anchorMax = new Vector2(0f, 1f);
        relleno.offsetMin = relleno.offsetMax = Vector2.zero;
    }

    private static void ColocarAbajo(RectTransform rect, float y, float alto, float margen)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(margen, y - alto * 0.5f);
        rect.offsetMax = new Vector2(-margen, y + alto * 0.5f);
    }

    private IEnumerator Rutina(string escena)
    {
        cargando = true;
        textoConsejo.text = Consejos[Random.Range(0, Consejos.Length)];
        MostrarProgreso(0f);

        grupo.blocksRaycasts = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        yield return Fundir(0f, 1f, DuracionFundidoEntrada);

        Time.timeScale = 1f;
        AudioListener.pause = false;

        float inicio = Time.unscaledTime;
        AsyncOperation operacion = SceneManager.LoadSceneAsync(escena);
        operacion.allowSceneActivation = false;

        float mostrado = 0f;
        while (true)
        {
            float objetivo = Mathf.Clamp01(operacion.progress / 0.9f);
            mostrado = Mathf.MoveTowards(mostrado, objetivo, Time.unscaledDeltaTime * VelocidadBarra);
            MostrarProgreso(mostrado);

            bool listo = operacion.progress >= 0.9f && mostrado >= 1f;
            if (listo && Time.unscaledTime - inicio >= TiempoMinimoVisible) break;
            yield return null;
        }

        operacion.allowSceneActivation = true;
        while (operacion.isDone == false)
        {
            AnimarTexto();
            yield return null;
        }

        yield return null;
        yield return null;
        Time.timeScale = 1f;

        yield return Fundir(1f, 0f, DuracionFundidoSalida);
        grupo.blocksRaycasts = false;
        cargando = false;
    }

    private void MostrarProgreso(float progreso)
    {
        relleno.anchorMax = new Vector2(progreso, 1f);
        textoPorcentaje.text = Mathf.RoundToInt(progreso * 100f) + "%";
        AnimarTexto();
    }

    private void AnimarTexto()
    {
        int puntos = (int)(Time.unscaledTime * 3f) % 4;
        textoCargando.text = "Cargando" + new string('.', puntos);
    }

    private IEnumerator Fundir(float desde, float hasta, float duracion)
    {
        float tiempo = 0f;
        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            grupo.alpha = Mathf.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, tiempo / duracion));
            AnimarTexto();
            yield return null;
        }
        grupo.alpha = hasta;
    }
}
