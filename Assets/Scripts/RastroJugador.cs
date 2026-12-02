using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class RastroJugador : MonoBehaviour
{
    private const string RutaMaterial = "Efectos/RastroDorado";
    private const float DistanciaEntrePuntos = 0.35f;
    private const float SaltoMaximo = 1.6f;
    private const float AlturaSobreSuelo = 0.03f;
    private const int PuntosPorTramo = 400;
    private const float Ancho = 0.3f;

    private static readonly Color ColorBase = new Color(1f, 0.6f, 0.14f, 1f);
    private const float Intensidad = 1.25f;
    private const float AmplitudLatido = 0.15f;
    private static readonly int IdColor = Shader.PropertyToID("_BaseColor");

    private Material material;
    private Transform contenedor;
    private LineRenderer tramo;
    private readonly List<Vector3> puntos = new List<Vector3>();
    private ThirdPersonController movimiento;
    private int mascaraSuelo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        AgregarAlJugador();
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        AgregarAlJugador();
    }

    private static void AgregarAlJugador()
    {
        ControladorJugador jugador = FindFirstObjectByType<ControladorJugador>();
        if (jugador != null && jugador.GetComponent<RastroJugador>() == null)
            jugador.gameObject.AddComponent<RastroJugador>();
    }

    private void Start()
    {
        Material original = Resources.Load<Material>(RutaMaterial);
        if (original == null)
        {
            Debug.LogWarning($"[RastroJugador] No se encontro el material 'Resources/{RutaMaterial}'.");
            enabled = false;
            return;
        }

        material = new Material(original);
        movimiento = GetComponent<ThirdPersonController>();
        mascaraSuelo = movimiento != null && movimiento.GroundLayers.value != 0
            ? movimiento.GroundLayers.value
            : ~(1 << gameObject.layer);

        contenedor = new GameObject("RastroDorado").transform;
        SceneManager.MoveGameObjectToScene(contenedor.gameObject, gameObject.scene);
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    private void Update()
    {
        if (material == null) return;

        float latido = 1f + AmplitudLatido * Mathf.Sin(Time.time * 2.2f);
        material.SetColor(IdColor, ColorBase * (Intensidad * latido));

        if (movimiento != null && movimiento.Grounded == false) return;
        if (BuscarSuelo(out Vector3 punto) == false) return;

        if (puntos.Count == 0)
        {
            NuevoTramo(punto);
            return;
        }

        Vector3 ultimo = puntos[puntos.Count - 1];
        Vector3 diferencia = punto - ultimo;
        float distanciaPlana = new Vector2(diferencia.x, diferencia.z).magnitude;

        if (distanciaPlana > SaltoMaximo || Mathf.Abs(diferencia.y) > SaltoMaximo)
        {
            NuevoTramo(punto);
        }
        else if (distanciaPlana >= DistanciaEntrePuntos)
        {
            if (puntos.Count >= PuntosPorTramo) NuevoTramo(ultimo);
            AgregarPunto(punto);
        }
    }

    private bool BuscarSuelo(out Vector3 punto)
    {
        Vector3 origen = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(origen, Vector3.down, out RaycastHit golpe, 1.5f, mascaraSuelo, QueryTriggerInteraction.Ignore))
        {
            punto = golpe.point + golpe.normal * AlturaSobreSuelo;
            return true;
        }

        punto = Vector3.zero;
        return false;
    }

    private void NuevoTramo(Vector3 inicio)
    {
        GameObject go = new GameObject("Tramo");
        go.transform.SetParent(contenedor, false);
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        tramo = go.AddComponent<LineRenderer>();
        tramo.useWorldSpace = true;
        tramo.alignment = LineAlignment.TransformZ;
        tramo.widthMultiplier = Ancho;
        tramo.numCornerVertices = 3;
        tramo.numCapVertices = 4;
        tramo.textureMode = LineTextureMode.Stretch;
        tramo.sharedMaterial = material;
        tramo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tramo.receiveShadows = false;
        tramo.positionCount = 0;

        puntos.Clear();
        AgregarPunto(inicio);
    }

    private void AgregarPunto(Vector3 punto)
    {
        puntos.Add(punto);
        tramo.positionCount = puntos.Count;
        tramo.SetPosition(puntos.Count - 1, punto);
    }
}
