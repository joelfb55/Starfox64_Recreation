using UnityEngine;
using UnityEngine.UIElements;


public class RandomEnemy : EnemyBase
{
[Header("Parametros")]
    [SerializeField] private float rotationSpeed = 45f;
    [SerializeField] private float hoverAmplitude = 0.8f;
    [SerializeField] private float hoverFrequency = 3f;

    private Vector3 startLocalPos;


    protected override void Start(){
        base.Start();
        startLocalPos = transform.localPosition;
    }

    private void Update(){
        float hoverOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        transform.localPosition = startLocalPos + Vector3.left * hoverOffset;
    
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);
    }

    protected override void OnDamaged(){
        Debug.Log($"{gameObject.name} golpeado. Vida restante: {currentHealth}");
    }

    protected override void Die(){
        Debug.Log($"{gameObject.name} destruido");
        base.Die();
    }
}
