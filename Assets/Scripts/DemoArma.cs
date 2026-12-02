using UnityEngine;

public class DemoArma : DemoItem
{
    [Header("Estadisticas arma")]
    public Tipo tipo = Tipo.espada_corta;
    
    public float danio = 10f;
    public bool danioActivo = false;
    public DemoObjetivo objetivo;

    void OnTriggerEnter(Collider other)
    {
        if(danioActivo == false) return;
        if(other.transform.root == transform.root) return;

        if (other.gameObject.GetComponent<DemoObjetivo>() != null)
        {
            objetivo = other.gameObject.GetComponent<DemoObjetivo>();
            objetivo.danioRecibido = danio;
            objetivo.esGolpeado = true;
        }
    }

    void OnTriggerStay(Collider other)
    {
        if(objetivo != null) return;

        OnTriggerEnter(other);
    }

    void OnTriggerExit(Collider other)
    {
        if(danioActivo == true) return;

        if (other.gameObject.GetComponent<DemoObjetivo>() != null && objetivo != null)
        {
            objetivo.esGolpeado = false;
            objetivo = null;
        }
    }

    public void GolpearObjetivo(DemoObjetivo nuevoObjetivo)
    {
        if(danioActivo == false || nuevoObjetivo == null) return;
        if(objetivo == nuevoObjetivo) return;

        objetivo = nuevoObjetivo;
        objetivo.danioRecibido = danio;
        objetivo.esGolpeado = true;
    }

    public void SetDanioActivo(bool valor)
    {
        danioActivo = valor;

        if(danioActivo == false && objetivo != null)
        {
            objetivo.esGolpeado = false;
            objetivo = null;
        }
    }

    public enum Tipo{daga, espada_corta, espada_larga, lanza, mazo, hacha1Mano, hacha2Manos}
}
