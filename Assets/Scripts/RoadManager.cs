using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// RoadManager.cs — endless 3-lane highway built from recycled segments.
/// Each segment carries the asphalt slab, lane markings (white cubes) and a
/// holder for roadside props that EnvironmentManager populates.
/// A huge ground plane follows the player so there is never a visible void.
/// </summary>
public class RoadManager : MonoBehaviour
{
    public static RoadManager Instance { get; private set; }

    public const int SegmentCount = 8;
    public const float SegmentLength = 40f;
    public const float RoadWidth = 12f;

    readonly List<Transform> _segments = new List<Transform>();
    Transform _player;
    Transform _ground;

    public IReadOnlyList<Transform> Segments => _segments;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>Called by the Bootstrap exactly once.</summary>
    public void Build(Transform player)
    {
        _player = player;
        if (_segments.Count > 0) return; // already built

        // Endless ground (large plane under and around the road).
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Destroy(ground.GetComponent<Collider>());
        ground.name = "Ground";
        ground.transform.SetParent(transform, false);
        ground.transform.localScale = new Vector3(50f, 1f, 50f); // plane is 10×10 → 500 m
        ground.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        ground.GetComponent<Renderer>().sharedMaterial = MaterialLib.Get(new Color(0.25f, 0.32f, 0.20f));
        _ground = ground.transform;

        for (int i = 0; i < SegmentCount; i++)
        {
            var seg = new GameObject("Segment" + i).transform;
            seg.SetParent(transform, false);
            BuildSegmentVisual(seg);
            _segments.Add(seg);
        }

        ResetRoad();
    }

    void BuildSegmentVisual(Transform seg)
    {
        // Asphalt slab (top surface at y = 0).
        Primitive(seg, PrimitiveType.Cube, "Asphalt",
            new Vector3(RoadWidth, 0.2f, SegmentLength),
            new Vector3(0f, -0.1f, 0f),
            MaterialLib.Get(new Color(0.16f, 0.16f, 0.17f)));

        // Solid white edge lines.
        float edgeX = RoadWidth * 0.5f - 0.35f;
        Primitive(seg, PrimitiveType.Cube, "EdgeL",
            new Vector3(0.15f, 0.02f, SegmentLength),
            new Vector3(-edgeX, 0.011f, 0f), WhiteLine());
        Primitive(seg, PrimitiveType.Cube, "EdgeR",
            new Vector3(0.15f, 0.02f, SegmentLength),
            new Vector3(edgeX, 0.011f, 0f), WhiteLine());

        // Dashed dividers BETWEEN the three lanes.
        // Lane centres are at x = −LaneWidth, 0, +LaneWidth, so the
        // boundaries sit at x = ±LaneWidth / 2.
        float dividerX = GameConstants.LaneWidth * 0.5f;
        float[] dividers = { -dividerX, dividerX };
        for (int d = 0; d < dividers.Length; d++)
        {
            for (float z = -SegmentLength * 0.5f + 1f; z < SegmentLength * 0.5f; z += 5f)
            {
                Primitive(seg, PrimitiveType.Cube, "Dash",
                    new Vector3(0.13f, 0.02f, 2.4f),
                    new Vector3(dividers[d], 0.011f, z), WhiteLine());
            }
        }

        // Prop holder — EnvironmentManager fills this with buildings/trees.
        var props = new GameObject("Props");
        props.transform.SetParent(seg, false);
    }

    static Material _white;
    static Material WhiteLine()
    {
        if (_white == null)
            _white = MaterialLib.Get(new Color(0.92f, 0.92f, 0.92f), 0f, 0.5f);
        return _white;
    }

    static GameObject Primitive(Transform parent, PrimitiveType type, string name,
        Vector3 scale, Vector3 localPos, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.transform.localPosition = localPos;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    void Update()
    {
        if (_player == null || _segments.Count == 0) return;
        float playerZ = _player.position.z;

        // Recycle any segment that has fallen behind the player to the front.
        for (int i = 0; i < _segments.Count; i++)
        {
            Transform seg = _segments[i];
            if (seg.position.z + SegmentLength < playerZ - 30f)
                seg.position += Vector3.forward * (SegmentCount * SegmentLength);
        }

        // Keep the big ground plane centred ahead of the player (snapped, no jitter).
        if (_ground != null)
        {
            Vector3 g = _ground.position;
            g.z = Mathf.Round(playerZ / 50f) * 50f;
            _ground.position = g;
        }
    }

    /// <summary>Put every segment back at the start (race restart).</summary>
    public void ResetRoad()
    {
        for (int i = 0; i < _segments.Count; i++)
            _segments[i].position = new Vector3(0f, 0f, (i - 1) * SegmentLength);
    }
}
