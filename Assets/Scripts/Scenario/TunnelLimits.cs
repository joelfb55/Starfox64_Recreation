using System.Collections.Generic;
using UnityEngine;

public class TunnelLimits : MonoBehaviour{
    public static TunnelLimits Instance {get; private set;}

    private struct Ring{
        public float z;
        public Vector2 center;
        public Vector2 radius;
    }

    private const float RingGap = 1f;
    private const float EntryWidening = 0.6f;

    [SerializeField] private float margin = 8f;
    [SerializeField] private float entryLength = 120f;

    private List<Ring> rings;


    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(this);
            return;
        }
        Instance = this;
        rings = ReadRings();
    }
    private void OnDestroy(){
        if (Instance == this) Instance = null;
    }


    public bool Contains(Vector3 position){
        if (!TryGetSection(position.z, out Vector2 center, out Vector2 radius) || position.z < rings[0].z) return true;

        Vector2 offset = (Vector2)position - center;
        Vector2 wall = radius + Vector2.one * margin;
        return new Vector2(offset.x / wall.x, offset.y / wall.y).sqrMagnitude <= 1f;
    }
    public Vector3 Clamp(Vector3 position){
        if (!TryGetSection(position.z, out Vector2 center, out Vector2 radius)) return position;

        Vector2 offset = (Vector2)position - center;
        float depth = new Vector2(offset.x / radius.x, offset.y / radius.y).magnitude;
        if (depth <= 1f) return position;

        Vector2 edge = center + offset / depth;
        return new Vector3(edge.x, edge.y, position.z);
    }
    private bool TryGetSection(float z, out Vector2 center, out Vector2 radius){
        center = Vector2.zero;
        radius = Vector2.one;
        if (rings == null || rings.Count < 2) return false;

        Ring first = rings[0];
        if (z < first.z - entryLength || z > rings[rings.Count - 1].z) return false;

        if (z <= first.z){
            float widening = entryLength > 0f ? (first.z - z) / entryLength * EntryWidening : 0f;
            center = first.center;
            radius = WithMargin(first.radius) * (1f + widening);
            return true;
        }

        int next = 1;
        while (rings[next].z < z) next++;
        float t = Mathf.InverseLerp(rings[next - 1].z, rings[next].z, z);
        center = Vector2.Lerp(rings[next - 1].center, rings[next].center, t);
        radius = WithMargin(Vector2.Lerp(rings[next - 1].radius, rings[next].radius, t));
        return true;
    }
    private Vector2 WithMargin(Vector2 radius){
        return Vector2.Max(radius - Vector2.one * margin, Vector2.one);
    }


    private List<Ring> ReadRings(){
        List<Vector3> points = new List<Vector3>();
        foreach (MeshFilter wall in GetComponentsInChildren<MeshFilter>()){
            foreach (Vector3 vertex in wall.sharedMesh.vertices) points.Add(wall.transform.TransformPoint(vertex));
        }
        points.Sort((a, b) => a.z.CompareTo(b.z));

        List<Ring> found = new List<Ring>();
        int start = 0;
        for (int i = 1; i <= points.Count; i++){
            if (i < points.Count && points[i].z - points[i - 1].z < RingGap) continue;
            found.Add(FitRing(points, start, i));
            start = i;
        }
        return found;
    }
    private static Ring FitRing(List<Vector3> points, int start, int end){
        int count = end - start;
        Vector2 center = Vector2.zero;
        for (int i = start; i < end; i++) center += (Vector2)points[i] / count;

        Vector2 variance = Vector2.zero;
        for (int i = start; i < end; i++){
            Vector2 offset = (Vector2)points[i] - center;
            variance += offset * offset / count;
        }
        Vector2 radius = new Vector2(Mathf.Sqrt(2f * variance.x), Mathf.Sqrt(2f * variance.y));
        return new Ring{z = points[start].z, center = center, radius = radius};
    }


    private void OnDrawGizmosSelected(){
        const int segments = 32;
        if (rings == null) rings = ReadRings();

        Gizmos.color = new Color(0.6f, 0f, 1f);
        foreach (Ring ring in rings){
            Vector2 radius = WithMargin(ring.radius);
            Vector3 previous = new Vector3(ring.center.x + radius.x, ring.center.y, ring.z);
            for (int i = 1; i <= segments; i++){
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 point = new Vector3(ring.center.x + Mathf.Cos(angle) * radius.x, ring.center.y + Mathf.Sin(angle) * radius.y, ring.z);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }
    }
}
