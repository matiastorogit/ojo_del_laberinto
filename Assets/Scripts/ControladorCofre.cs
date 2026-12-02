using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class ControladorCofre : MonoBehaviour
{
    [SerializeField]
    private bool _estaAbierto;
    public bool estaAbierto
    {
        get{return _estaAbierto;}
        set
        {
            if(value != _estaAbierto)
            {
                _estaAbierto = value;

                if(_estaAbierto == true)
                    eventos.alAbrir.Invoke();
                else
                {
                    eventos.alCerrar.Invoke();
                    if(curacionCreada != null && curacionCreada.Consumida == false)
                        curacionCreada.gameObject.SetActive(false);
                }
            }
        }
    }

    public Eventos eventos;

    [Header("Moneda")]
    public GameObject prefabMoneda;
    public Transform puntoMoneda;
    public Moneda monedaCreada;
    public bool monedaEntregada = false;
    public float retrasoMoneda = 0.6f;

    [Header("Calabaza curativa (solo en cofres sin moneda)")]
    [Tooltip("Calabaza verde que cura al jugador. No cuenta para ganar. Se ignora si el cofre tiene prefabMoneda.")]
    public GameObject prefabCuracion;
    public CalabazaCurativa curacionCreada;

    public void AbrirCofre() { estaAbierto = true; }
    public void CerrarCofre() { estaAbierto = false; }
    public void AlternarCofre() { estaAbierto = !estaAbierto; }

    public void CrearMoneda()
    {
        if(prefabMoneda == null)
        {
            CrearCuracion();
            return;
        }

        if(monedaCreada != null || monedaEntregada == true) return;

        GameObject nuevaMoneda = GameObject.Instantiate(prefabMoneda, puntoMoneda.position, puntoMoneda.rotation, puntoMoneda);
        nuevaMoneda.transform.localScale = Vector3.one;
        nuevaMoneda.SetActive(false);
        monedaCreada = nuevaMoneda.GetComponent<Moneda>();
    }

    public void EntregarMoneda()
    {
        if(prefabMoneda == null)
        {
            EntregarCuracion();
            return;
        }

        if(monedaEntregada == true) return;

        if(monedaCreada == null)
            CrearMoneda();

        monedaEntregada = true;
        StartCoroutine(_EntregarMoneda());
    }

    IEnumerator _EntregarMoneda()
    {
        yield return new WaitForSeconds(retrasoMoneda);

        monedaCreada.gameObject.SetActive(true);
        monedaCreada.ObtenerMoneda();
    }

    private void CrearCuracion()
    {
        if(prefabCuracion == null || curacionCreada != null) return;

        GameObject nueva = GameObject.Instantiate(prefabCuracion, puntoMoneda.position, puntoMoneda.rotation, puntoMoneda);
        nueva.transform.localScale = Vector3.one;
        nueva.SetActive(false);
        curacionCreada = nueva.GetComponent<CalabazaCurativa>();
    }

    private void EntregarCuracion()
    {
        if(prefabCuracion == null) return;
        if(curacionCreada == null) CrearCuracion();
        if(curacionCreada == null || curacionCreada.Consumida || curacionCreada.gameObject.activeSelf) return;

        StartCoroutine(_EntregarCuracion());
    }

    IEnumerator _EntregarCuracion()
    {
        yield return new WaitForSeconds(retrasoMoneda);

        if(curacionCreada != null && estaAbierto) curacionCreada.Aparecer();
    }

    [System.Serializable]
    public struct Eventos
    {
        public UnityEvent alAbrir;
        public UnityEvent alCerrar;
    }
}
