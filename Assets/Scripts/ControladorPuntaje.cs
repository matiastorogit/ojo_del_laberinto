using UnityEngine;
using UnityEngine.Events;

public class ControladorPuntaje : MonoBehaviour
{
    [SerializeField]
    private int _puntaje;
    public int puntaje
    {
        get{return _puntaje;}
        set
        {
            if(value != _puntaje)
            {
                _puntaje = value;

                alCambiarPuntaje.Invoke(_puntaje);
            }
        }
    }

    public UnityEvent<int> alCambiarPuntaje;

    [SerializeField]
    private int _monedasObtenidas;
    public int monedasObtenidas
    {
        get{return _monedasObtenidas;}
        set
        {
            if(value != _monedasObtenidas)
            {
                _monedasObtenidas = value;

                alCambiarMonedas.Invoke(_monedasObtenidas);
            }
        }
    }

    public UnityEvent<int> alCambiarMonedas;

    public void SumarPuntos(int puntos)
    {
        puntaje += puntos;
        Debug.Log("PUNTAJE: " + puntaje);
    }

    public void ContarMoneda()
    {
        monedasObtenidas += 1;
    }
}
