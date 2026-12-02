using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class DemoControlInteraccion : MonoBehaviour
{
    public InputActionReference inputInteraccion;
    public bool jugadorCerca = false;
    public Eventos eventos;

    void OnEnable()
    {
        inputInteraccion.action.Enable();
        inputInteraccion.action.started += Interactuar;
    }

    void OnDisable()
    {
        inputInteraccion.action.started -= Interactuar;
    }

    private void Interactuar(InputAction.CallbackContext context)
    {
        if(jugadorCerca == false) return;

        Debug.Log("INTERACCION");
        eventos.alInteractuar.Invoke();
    }

    void OnTriggerEnter(Collider other)
    {
        if(other.gameObject != null)
        {
            jugadorCerca = true;
            eventos.alEntrarDeteccion.Invoke();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if(other.gameObject != null)
        {
            jugadorCerca = false;
            eventos.alSalirDeteccion.Invoke();
        }
    }

    [System.Serializable]
    public struct Eventos
    {
        public UnityEvent alEntrarDeteccion;
        public UnityEvent alSalirDeteccion;
        public UnityEvent alInteractuar;
    }
}
