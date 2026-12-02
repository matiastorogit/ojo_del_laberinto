using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HUDVida : MonoBehaviour
{
    private const float Ancho = 440f;
    private const float Alto = 26f;
    private const float Borde = 3f;
    private const float UmbralPocaVida = 0.3f;
    private const float RetrasoMarcaDanio = 0.45f;
    private const float VelocidadMarcaDanio = 0.9f;
    private const float VelocidadCuracion = 1.2f;
    private const float DuracionDestello = 0.6f;

    private static readonly Color ColorRelleno = new Color(0.72f, 0.09f, 0.08f, 1f);
    private static readonly Color ColorPocaVida = new Color(1f, 0.22f, 0.15f, 1f);
    private static readonly Color ColorMarcaDanio = new Color(1f, 0.86f, 0.62f, 0.85f);
    private static readonly Color ColorCuracion = new Color(0.35f, 1f, 0.45f, 1f);

    private ControladorJugador jugador;
    private DemoControladorEstadisticas estadisticas;

    private RectTransform relleno;
    private RectTransform marcaDanio;
    private Image imagenRelleno;
    private Image destello;
    private TextMeshProUGUI textoValor;

    private float mostrado = -1f;
    private float marca;
    private float marcaQuietaHasta;
    private float tiempoDestello = -10f;
    private float ultimaSalud = -1f;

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
        if (FindFirstObjectByType<HUDVida>() != null) return;

        ControladorJugador jugador = FindFirstObjectByType<ControladorJugador>();
        if (jugador == null) return;

        DemoControladorEstadisticas estadisticas = jugador.estadisticas != null
            ? jugador.estadisticas
            : jugador.GetComponent<DemoControladorEstadisticas>();
        if (estadisticas == null) return;

        Canvas canvas = UIFabrica.CrearCanvas("HUDVida", -1);
        canvas.GetComponent<GraphicRaycaster>().enabled = false;
        HUDVida hud = canvas.gameObject.AddComponent<HUDVida>();
        hud.jugador = jugador;
        hud.estadisticas = estadisticas;
        hud.Construir(canvas.transform);
    }

    private void Construir(Transform raiz)
    {
        RectTransform grupo = UIFabrica.CrearRect("Vida", raiz);
        grupo.anchorMin = grupo.anchorMax = grupo.pivot = new Vector2(0f, 1f);
        grupo.anchoredPosition = new Vector2(48f, -40f);
        grupo.sizeDelta = new Vector2(Ancho, Alto + 34f);

        TextMeshProUGUI etiqueta = UIFabrica.CrearTexto("Etiqueta", grupo, "VIDA", 22f, UIFabrica.ColorTextoSuave,
            TextAlignmentOptions.BottomLeft, FontStyles.Bold);
        etiqueta.characterSpacing = 8f;
        Colocar(etiqueta.rectTransform, 0f, 0f, Ancho, 30f);

        textoValor = UIFabrica.CrearTexto("Valor", grupo, "", 22f, UIFabrica.ColorTexto, TextAlignmentOptions.BottomRight, FontStyles.Bold);
        Colocar(textoValor.rectTransform, 0f, 0f, Ancho, 30f);

        Image marco = UIFabrica.CrearImagen("Marco", grupo, new Color(0.24f, 0.07f, 0.06f, 0.95f));
        Colocar(marco.rectTransform, -Borde, 34f - Borde, Ancho + Borde * 2f, Alto + Borde * 2f);

        Image fondo = UIFabrica.CrearImagen("Fondo", marco.transform, new Color(0.03f, 0.02f, 0.02f, 0.92f));
        RectTransform rectFondo = fondo.rectTransform;
        UIFabrica.Estirar(rectFondo);
        rectFondo.offsetMin = new Vector2(Borde, Borde);
        rectFondo.offsetMax = new Vector2(-Borde, -Borde);

        marcaDanio = CrearRelleno("MarcaDanio", rectFondo, ColorMarcaDanio).rectTransform;
        imagenRelleno = CrearRelleno("Relleno", rectFondo, ColorRelleno);
        relleno = imagenRelleno.rectTransform;

        Image brillo = UIFabrica.CrearImagen("Brillo", relleno, new Color(1f, 1f, 1f, 0.12f));
        brillo.rectTransform.anchorMin = new Vector2(0f, 0.55f);
        brillo.rectTransform.anchorMax = Vector2.one;
        brillo.rectTransform.offsetMin = brillo.rectTransform.offsetMax = Vector2.zero;

        destello = UIFabrica.CrearImagen("DestelloCuracion", rectFondo, new Color(ColorCuracion.r, ColorCuracion.g, ColorCuracion.b, 0f));
        UIFabrica.Estirar(destello.rectTransform);
    }

    private static void Colocar(RectTransform rect, float x, float yDesdeArriba, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -yDesdeArriba);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    private static Image CrearRelleno(string nombre, Transform padre, Color color)
    {
        Image imagen = UIFabrica.CrearImagen(nombre, padre, color);
        RectTransform rect = imagen.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return imagen;
    }

    private void Update()
    {
        if (estadisticas == null) return;

        float maxima = Mathf.Max(1f, estadisticas.SaludMaxima);
        float salud = Mathf.Clamp(estadisticas.estadisticasActuales.salud, 0f, maxima);
        float objetivo = salud / maxima;
        float dt = Time.unscaledDeltaTime;

        if (mostrado < 0f)
        {
            mostrado = marca = objetivo;
            ultimaSalud = salud;
        }

        if (salud > ultimaSalud + 0.01f) tiempoDestello = Time.unscaledTime;
        if (salud < ultimaSalud - 0.01f) marcaQuietaHasta = Time.unscaledTime + RetrasoMarcaDanio;
        ultimaSalud = salud;

        mostrado = objetivo < mostrado ? objetivo : Mathf.MoveTowards(mostrado, objetivo, VelocidadCuracion * dt);
        if (marca < mostrado) marca = mostrado;
        else if (Time.unscaledTime >= marcaQuietaHasta) marca = Mathf.MoveTowards(marca, mostrado, VelocidadMarcaDanio * dt);

        relleno.anchorMax = new Vector2(mostrado, 1f);
        marcaDanio.anchorMax = new Vector2(marca, 1f);
        textoValor.text = Mathf.CeilToInt(salud) + " / " + Mathf.RoundToInt(maxima);

        bool pocaVida = objetivo > 0f && objetivo <= UmbralPocaVida;
        float latido = pocaVida ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;
        imagenRelleno.color = Color.Lerp(ColorRelleno, ColorPocaVida, latido);

        float destelloT = (Time.unscaledTime - tiempoDestello) / DuracionDestello;
        Color colorDestello = destello.color;
        colorDestello.a = destelloT < 1f ? 0.55f * (1f - destelloT) : 0f;
        destello.color = colorDestello;
    }
}
