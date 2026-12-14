using UnityEngine;
using UnityEngine.UIElements;


public class TankEnemy : EnemyBase{

    [Header("Movimiento")]
    [SerializeField] private float distance = 20f;   
    [SerializeField] private float speed = 8f;       

    private Vector3 startPosition;
    private float travelled;
    private bool started;

    protected override void Start()
    {
        base.Start();
        startPosition = transform.localPosition;
        started = true;
    }

    private void Update()
    {
        float length = Mathf.Abs(distance);
        if (length < 0.01f) return;

        travelled = Mathf.Repeat(travelled + speed * Time.deltaTime, length * 2f);

        float t = Mathf.PingPong(travelled, length) / length;


        Vector3 position = startPosition;
        transform.localPosition = position - transform.forward * distance * t;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 from = started ? startPosition : transform.localPosition;
        Vector3 to = from - transform.forward * distance;

        if (transform.parent != null)
        {
            from = transform.parent.TransformPoint(from);
            to = transform.parent.TransformPoint(to);
        }

        Gizmos.color = new Color(0.6f, 0f, 1f); 
        Gizmos.DrawLine(from, to);
        Gizmos.DrawWireSphere(from, 0.5f);
        Gizmos.DrawWireSphere(to, 0.5f);
    }

    protected override void Die(){
        base.Die();
    }
}