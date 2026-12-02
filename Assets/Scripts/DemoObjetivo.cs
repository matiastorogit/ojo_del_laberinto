using UnityEngine;
using UnityEngine.Events;

public class DemoObjetivo : MonoBehaviour
{
    [SerializeField]
    private bool _esGolpeado;
    public bool esGolpeado
    {
        get{return _esGolpeado;}
        set
        {
            if(value != _esGolpeado)
            {
                _esGolpeado = value;

                if(_esGolpeado == true && invulnerable == false)
                    alSerGolpeado.Invoke(danioRecibido);
                Debug.Log("DAÑO RECIBIDO: " + danioRecibido);
            }
        }
    }
    
    public float danioRecibido = 0f;
    public bool invulnerable = false;
    public UnityEvent<float> alSerGolpeado;

    public void Log(string mensaje)
    {
        Debug.Log(mensaje);
    }
}
