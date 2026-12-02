using UnityEngine;
using UnityEngine.SceneManagement;

public static class AudioUI
{
    private const string ClaveVolumen = "volumen_general";
    private const string RutaHover = "UI/Sonidos/Hover Button SFX";
    private const string RutaClick = "UI/Sonidos/Click Button SFX";

    private static AudioSource fuente;
    private static AudioClip clipHover;
    private static AudioClip clipClick;
    private static int frameSilencio = -1;

    public static float Volumen => Mathf.Clamp01(PlayerPrefs.GetFloat(ClaveVolumen, 1f));

    public static void FijarVolumen(float volumen)
    {
        volumen = Mathf.Clamp01(volumen);
        AudioListener.volume = volumen;
        PlayerPrefs.SetFloat(ClaveVolumen, volumen);
    }

    public static void Guardar()
    {
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AplicarVolumenGuardado()
    {
        AudioListener.volume = Volumen;
        AudioListener.pause = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarSonidosBotones()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        SonidoBoton.AgregarATodos();
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        SonidoBoton.AgregarATodos();
    }

    public static void Hover()
    {
        Reproducir(false, 0.5f);
    }

    public static void Click()
    {
        Reproducir(true, 0.8f);
    }

    public static void SilenciarSeleccionEsteFrame()
    {
        frameSilencio = Time.frameCount;
    }

    public static bool SeleccionSilenciada => Time.frameCount == frameSilencio;

    private static void Reproducir(bool esClick, float volumen)
    {
        PrepararFuente();
        AudioClip clip = esClick ? clipClick : clipHover;
        if (fuente != null && clip != null) fuente.PlayOneShot(clip, volumen);
    }

    private static void PrepararFuente()
    {
        if (clipHover == null) clipHover = Resources.Load<AudioClip>(RutaHover);
        if (clipClick == null) clipClick = Resources.Load<AudioClip>(RutaClick);
        if (fuente != null) return;

        GameObject go = new GameObject("AudioUI");
        Object.DontDestroyOnLoad(go);
        fuente = go.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.ignoreListenerPause = true;
    }
}
