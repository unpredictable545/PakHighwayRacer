using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EnvironmentManager.cs — the three highway environments (City, Desert,
/// Night City) plus the day/night toggle. Controls sky/fog/lighting colours
/// and scatters simple low-poly roadside props (boxes = buildings, cones and
/// cylinders = trees/cacti/rocks) built entirely from primitives.
/// </summary>
public class EnvironmentManager : MonoBehaviour
{
    public static EnvironmentManager Instance { get; private set; }

    public enum Highway { City = 0, Desert = 1, NightCity = 2 }

    Light _sun;
    Camera _cam;
    RoadManager _road;
    static Mesh _coneMesh;

    void Awake()
    {
        Instance = this;
    }

    public void Initialize(RoadManager road, Camera cam)
    {
        _road = road;
        _cam = cam;

        var sunGO = new GameObject("Sun");
        _sun = sunGO.AddComponent<Light>();
        _sun.type = LightType.Directional;
        sunGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        if (_cam != null)
        {
            _cam.clearFlags = CameraClearFlags.SolidColor; // no skybox assets needed
            _cam.farClipPlane = 400f;
        }

        ApplyCurrent();
    }

    /// <summary>(Re)apply environment + day/night from the save game.</summary>
    public void ApplyCurrent()
    {
        SaveData d = SaveGameManager.Instance.Data;
        Apply((Highway)Mathf.Clamp(d.environmentIndex, 0, 2), d.nightMode);
    }

    public void Apply(Highway env, bool night)
    {
        bool isNight = env == Highway.NightCity || night;

        Color sky, fog, ground;
        float sunIntensity;
        Color sunColor;

        switch (env)
        {
            case Highway.Desert:
                sky = isNight ? new Color(0.05f, 0.06f, 0.12f) : new Color(0.75f, 0.78f, 0.72f);
                fog = isNight ? new Color(0.06f, 0.07f, 0.12f) : new Color(0.85f, 0.80f, 0.65f);
                ground = new Color(0.78f, 0.66f, 0.42f);
                sunIntensity = isNight ? 0.22f : 1.15f;
                sunColor = isNight ? new Color(0.55f, 0.62f, 0.90f) : new Color(1f, 0.96f, 0.85f);
                break;
            case Highway.NightCity:
                sky = new Color(0.03f, 0.04f, 0.09f);
                fog = new Color(0.04f, 0.05f, 0.10f);
                ground = new Color(0.12f, 0.13f, 0.15f);
                sunIntensity = 0.20f;
                sunColor = new Color(0.55f, 0.62f, 0.95f);
                isNight = true;
                break;
            default: // City
                sky = isNight ? new Color(0.04f, 0.05f, 0.11f) : new Color(0.45f, 0.68f, 0.92f);
                fog = isNight ? new Color(0.05f, 0.06f, 0.12f) : new Color(0.65f, 0.78f, 0.92f);
                ground = new Color(0.25f, 0.32f, 0.20f);
                sunIntensity = isNight ? 0.22f : 1.0f;
                sunColor = isNight ? new Color(0.55f, 0.62f, 0.90f) : new Color(1f, 0.97f, 0.90f);
                break;
        }

        // Lighting + fog.
        if (_sun != null)
        {
            _sun.intensity = sunIntensity;
            _sun.color = sunColor;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = isNight ? new Color(0.12f, 0.14f, 0.22f) : new Color(0.55f, 0.58f, 0.62f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fog;
        RenderSettings.fogStartDistance = isNight ? 40f : 70f;
        RenderSettings.fogEndDistance = isNight ? 160f : 230f;

        if (_cam != null) _cam.backgroundColor = sky;

        // Ground colour.
        Transform groundT = _road != null ? _road.transform.Find("Ground") : null;
        if (groundT != null)
            groundT.GetComponent<Renderer>().sharedMaterial = MaterialLib.Get(ground);

        RebuildAllProps(env, isNight);
    }

    // ───────────────────────── Props ─────────────────────────

    void RebuildAllProps(Highway env, bool isNight)
    {
        if (_road == null) return;
        for (int i = 0; i < _road.Segments.Count; i++)
        {
            Transform holder = _road.Segments[i].Find("Props");
            if (holder == null) continue;

            // Clear previous props.
            for (int c = holder.childCount - 1; c >= 0; c--)
                Destroy(holder.GetChild(c).gameObject);

            PopulateSegment(holder, env, isNight);
        }
    }

    void PopulateSegment(Transform holder, Highway env, bool isNight)
    {
        float half = RoadManager.SegmentLength * 0.5f;
        for (float z = -half + 3f; z < half; z += Random.Range(5f, 9f))
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * Random.Range(9.5f, 26f);
                Vector3 pos = new Vector3(x, 0f, z + Random.Range(-2f, 2f));
                SpawnProp(holder, pos, env, isNight, side);
            }
        }
    }

    void SpawnProp(Transform holder, Vector3 pos, Highway env, bool isNight, int side)
    {
        switch (env)
        {
            case Highway.Desert:
                int roll = Random.Range(0, 10);
                if (roll < 4) Cactus(holder, pos);
                else if (roll < 7) Rock(holder, pos, new Color(0.62f, 0.52f, 0.38f));
                else if (roll < 8) DeadTree(holder, pos);
                else Building(holder, pos, isNight, new[] { new Color(0.72f, 0.64f, 0.50f), new Color(0.66f, 0.58f, 0.45f) });
                break;

            case Highway.NightCity:
                Building(holder, pos, true, new[] { new Color(0.10f, 0.11f, 0.14f), new Color(0.13f, 0.12f, 0.16f), new Color(0.09f, 0.12f, 0.13f) });
                break;

            default: // City
                if (Random.value < 0.30f) Tree(holder, pos);
                else Building(holder, pos, isNight, new[]
                {
                    new Color(0.70f, 0.70f, 0.72f), new Color(0.62f, 0.60f, 0.58f),
                    new Color(0.55f, 0.60f, 0.68f), new Color(0.75f, 0.68f, 0.60f)
                });
                break;
        }
    }

    // ── Individual prop builders (all primitives) ──────────────

    void Building(Transform holder, Vector3 pos, bool night, Color[] palette)
    {
        Color wall = palette[Random.Range(0, palette.Length)];
        float w = Random.Range(4f, 9f);
        float d = Random.Range(4f, 9f);
        float h = Random.Range(6f, 26f);

        var b = new GameObject("Building");
        b.transform.SetParent(holder, false);
        b.transform.localPosition = pos;
        Box(b.transform, new Vector3(w, h, d), new Vector3(0f, h * 0.5f, 0f),
            MaterialLib.Get(wall, 0.05f, 0.35f));

        // Lit windows at night: one column of small bright cubes facing the road.
        if (night)
        {
            Color glow = new Color(1f, 0.85f, 0.45f);
            Material glowMat = MaterialLib.Get(glow, 0f, 0.9f);
            int windows = Random.Range(3, 7);
            float faceX = (pos.x > 0f ? -1f : 1f) * (w * 0.5f + 0.03f);
            for (int i = 0; i < windows; i++)
            {
                Box(b.transform, new Vector3(0.05f, 0.9f, 0.9f),
                    new Vector3(faceX, 2f + i * (h - 3f) / windows, Random.Range(-d * 0.3f, d * 0.3f)),
                    glowMat);
            }
        }
    }

    void Tree(Transform holder, Vector3 pos)
    {
        var t = new GameObject("Tree");
        t.transform.SetParent(holder, false);
        t.transform.localPosition = pos;
        float trunkH = Random.Range(1.2f, 2.2f);
        Cylinder(t.transform, new Vector3(0.3f, trunkH * 0.5f, 0.3f),
            new Vector3(0f, trunkH * 0.5f, 0f),
            MaterialLib.Get(new Color(0.35f, 0.25f, 0.15f)));
        float crown = Random.Range(1.6f, 3.0f);
        Cone(t.transform, crown, Random.Range(1.4f, 2.4f),
            new Vector3(0f, trunkH + crown * 0.5f, 0f),
            MaterialLib.Get(new Color(0.16f, 0.45f, 0.20f)));
    }

    void DeadTree(Transform holder, Vector3 pos)
    {
        var t = new GameObject("DeadTree");
        t.transform.SetParent(holder, false);
        t.transform.localPosition = pos;
        Cylinder(t.transform, new Vector3(0.22f, 1.4f, 0.22f),
            new Vector3(0f, 1.4f, 0f),
            MaterialLib.Get(new Color(0.45f, 0.38f, 0.28f)));
        Cone(t.transform, 1.4f, 1.0f, new Vector3(0f, 3.2f, 0f),
            MaterialLib.Get(new Color(0.50f, 0.44f, 0.30f)));
    }

    void Cactus(Transform holder, Vector3 pos)
    {
        var c = new GameObject("Cactus");
        c.transform.SetParent(holder, false);
        c.transform.localPosition = pos;
        float h = Random.Range(1.8f, 3.4f);
        Cylinder(c.transform, new Vector3(0.45f, h * 0.5f, 0.45f),
            new Vector3(0f, h * 0.5f, 0f),
            MaterialLib.Get(new Color(0.25f, 0.50f, 0.25f)));
        // One small arm.
        Cylinder(c.transform, new Vector3(0.16f, 0.5f, 0.16f),
            new Vector3(0.4f, h * 0.6f, 0f),
            MaterialLib.Get(new Color(0.25f, 0.50f, 0.25f)));
    }

    void Rock(Transform holder, Vector3 pos, Color color)
    {
        var r = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(r.GetComponent<Collider>());
        r.name = "Rock";
        r.transform.SetParent(holder, false);
        r.transform.localPosition = pos + Vector3.up * 0.3f;
        float s = Random.Range(0.7f, 2.0f);
        r.transform.localScale = new Vector3(s, s * 0.6f, s * Random.Range(0.7f, 1.3f));
        r.GetComponent<Renderer>().sharedMaterial = MaterialLib.Get(color, 0f, 0.3f);
    }

    // ── Primitive helpers ──────────────────────────────────────

    static void Box(Transform parent, Vector3 scale, Vector3 localPos, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = "Box";
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.transform.localPosition = localPos;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void Cylinder(Transform parent, Vector3 scale, Vector3 localPos, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(go.GetComponent<Collider>());
        go.name = "Cylinder";
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.transform.localPosition = localPos;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    /// <summary>Builds a real cone mesh procedurally (Unity has no cone primitive).</summary>
    static void Cone(Transform parent, float height, float radius, Vector3 localPos, Material mat)
    {
        if (_coneMesh == null) _coneMesh = BuildConeMesh();

        var go = new GameObject("Cone");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one;
        go.AddComponent<MeshFilter>().sharedMesh = _coneMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static Mesh BuildConeMesh()
    {
        const int segments = 10;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        // Apex.
        verts.Add(new Vector3(0f, 1f, 0f)); // apex (unit height, scaled by transform? mesh uses 0..1 → set actual below)
        // Base centre (for the bottom cap).
        verts.Add(new Vector3(0f, 0f, 0f));

        // Base ring.
        for (int i = 0; i < segments; i++)
        {
            float a = i / (float)segments * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
        }

        // Side triangles (apex → ring), wound clockwise seen from outside.
        for (int i = 0; i < segments; i++)
        {
            int a = 2 + i;
            int b = 2 + (i + 1) % segments;
            tris.Add(0); tris.Add(b); tris.Add(a);
        }
        // Bottom cap.
        for (int i = 0; i < segments; i++)
        {
            int a = 2 + i;
            int b = 2 + (i + 1) % segments;
            tris.Add(1); tris.Add(a); tris.Add(b);
        }

        var mesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
