using UnityEngine;

public class BossArena : MonoBehaviour{
    public static BossArena Instance {get; private set;}

   
    [SerializeField] private float radius = 200f;
    [SerializeField] private float height = 200f;
    [SerializeField] private Vector2 softMargin = new Vector2(40f, 20f);

    public Vector3 Center => transform.position;

    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(this);
            return;
        }
        Instance = this;
    }
    private void OnDestroy(){
        if (Instance == this) Instance = null;
    }

    public bool Contains(Vector3 p){
        Vector3 d = p - Center;
        return new Vector2(d.x, d.z).sqrMagnitude <= radius * radius && Mathf.Abs(d.y) <= height * 0.5f;
    }

    public Vector3 Clamp(Vector3 p){
        Vector3 d = p - Center;

        Vector2 xz = new Vector2(d.x, d.z);
        if (xz.sqrMagnitude > radius * radius) xz = xz.normalized * radius;

        float y = Mathf.Clamp(d.y, -height * 0.5f, height * 0.5f);

        return Center + new Vector3(xz.x, y, xz.y);
    }

  
    public Vector3 InwardPush(Vector3 p){
        Vector3 d = p - Center;


        Vector2 xz = new Vector2(d.x, d.z);
        float r = xz.magnitude;
        Vector2 radial = Vector2.zero;
        if (r > 0.0001f){
            float t = EdgeDepth(radius - r, softMargin.x);
            radial = -(xz / r) * (t * t);
        }

  
        float ty = EdgeDepth(height * 0.5f - Mathf.Abs(d.y), softMargin.y);
        float pushY = -Mathf.Sign(d.y) * ty * ty;

        return new Vector3(radial.x, pushY, radial.y);
    }

    public float EdgeProximity(Vector3 p){
        Vector3 d = p - Center;
        float radial = EdgeDepth(radius - new Vector2(d.x, d.z).magnitude, softMargin.x);
        float vertical = EdgeDepth(height * 0.5f - Mathf.Abs(d.y), softMargin.y);
        return Mathf.Max(radial, vertical);
    }


    public Vector3 InwardDirection(Vector3 p){
        Vector3 d = p - Center;

        Vector2 xz = new Vector2(d.x, d.z);
        float r = xz.magnitude;
        Vector2 radial = r > 0.0001f ? -(xz / r) : Vector2.zero;

        float ty = EdgeDepth(height * 0.5f - Mathf.Abs(d.y), softMargin.y);
        float vy = -Mathf.Sign(d.y) * ty;

        Vector3 dir = new Vector3(radial.x, vy, radial.y);
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.zero;
    }

    // 0 = lejos del borde, 1 = en el borde
    private float EdgeDepth(float distToEdge, float margin){
        if (margin <= 0.001f) return distToEdge <= 0f ? 1f : 0f;
        return Mathf.Clamp01(1f - distToEdge / margin);
    }

    private void OnDrawGizmos(){
        float halfH = height * 0.5f;

        Gizmos.color = new Color(1f, 0.25f, 0.2f);
        DrawCircle(Center + Vector3.up * halfH, radius);
        DrawCircle(Center - Vector3.up * halfH, radius);
        for (int i = 0; i < 4; i++){
            float a = i * Mathf.PI * 0.5f;
            Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            Gizmos.DrawLine(Center + off + Vector3.up * halfH, Center + off - Vector3.up * halfH);
        }

        // zona de aviso
        float innerR = Mathf.Max(0f, radius - softMargin.x);
        float innerH = Mathf.Max(0f, halfH - softMargin.y);
        Gizmos.color = new Color(1f, 0.9f, 0.2f);
        DrawCircle(Center + Vector3.up * innerH, innerR);
        DrawCircle(Center - Vector3.up * innerH, innerR);
    }

    private void DrawCircle(Vector3 center, float r){
        const int segments = 64;
        Vector3 prev = center + new Vector3(r, 0f, 0f);
        for (int i = 1; i <= segments; i++){
            float a = i * Mathf.PI * 2f / segments;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}