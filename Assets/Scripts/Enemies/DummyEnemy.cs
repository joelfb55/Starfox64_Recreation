using UnityEngine;
using UnityEngine.UIElements;

public class DummyEnemy : EnemyBase{
    private Vector3 startLocalPos;


    protected override void Start(){
        base.Start();
        startLocalPos = transform.localPosition;
    }

    private void Update(){
        float hoverOffset = Mathf.Sin(Time.time * 3f) * 0.8f;
        transform.localPosition = startLocalPos + Vector3.up * hoverOffset;
    
        transform.Rotate(Vector3.up * 45f * Time.deltaTime);
    }

    protected override void OnDamaged(){
        Debug.Log($"{gameObject.name} golpeado. Vida restante: {currentHealth}");
    }

    protected override void Die(){
        Debug.Log($"{gameObject.name} destruido");
        base.Die();
    }
}
