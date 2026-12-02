using UnityEngine;

[RequireComponent(typeof(Animator))]
public class ControladorBarraSalud : MonoBehaviour
{
    public Animator animatorBarraSalud;
    public string nombreParametro = "salud";
    [Range(0f,1f)]
    public float porcentajeSalud = 1f;

    void Start()
    {
        if(animatorBarraSalud == null)
            animatorBarraSalud = this.GetComponent<Animator>();
    }

    void Update()
    {
        animatorBarraSalud.SetFloat(nombreParametro, porcentajeSalud);
    }

    void Reset()
    {
        if(animatorBarraSalud == null)
            animatorBarraSalud = this.GetComponent<Animator>();
    }

    public void SetearSalud01(float nuevaSalud)
    {
        float saludNormalizada = nuevaSalud/100f;
        porcentajeSalud = saludNormalizada;
    }
}
