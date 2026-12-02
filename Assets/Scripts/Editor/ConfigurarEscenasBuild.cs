using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ConfigurarEscenasBuild
{
    private static readonly string[] EscenasJuego =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Laberinto/Laberinto_Prototipo.unity",
    };

    private static string ClaveEjecutado => "LAB_EscenasBuild_v1_" + PlayerSettings.productGUID;

    static ConfigurarEscenasBuild()
    {
        if (EditorPrefs.GetBool(ClaveEjecutado, false)) return;

        EditorApplication.delayCall += () =>
        {
            Configurar();
            EditorPrefs.SetBool(ClaveEjecutado, true);
        };
    }

    [MenuItem("LAB/Configurar escenas del build")]
    public static void Configurar()
    {
        List<EditorBuildSettingsScene> resultado = new List<EditorBuildSettingsScene>();
        HashSet<string> agregadas = new HashSet<string>();

        foreach (string ruta in EscenasJuego)
        {
            if (File.Exists(ruta) == false)
            {
                Debug.LogWarning($"[LAB] No se encontro la escena {ruta}.");
                continue;
            }
            resultado.Add(new EditorBuildSettingsScene(ruta, true));
            agregadas.Add(ruta);
        }

        foreach (EditorBuildSettingsScene escena in EditorBuildSettings.scenes)
        {
            if (agregadas.Contains(escena.path) == false)
                resultado.Add(escena);
        }

        EditorBuildSettings.scenes = resultado.ToArray();
        Debug.Log("[LAB] Escenas del build: " + string.Join(", ", System.Array.ConvertAll(EditorBuildSettings.scenes, e => Path.GetFileNameWithoutExtension(e.path))));
    }
}
