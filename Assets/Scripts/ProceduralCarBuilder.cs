using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ProceduralCarBuilder.cs — builds every car (player + traffic) from Unity
/// primitives: scaled cubes for the body/cabin/spoiler, cylinders for wheels.
/// Five original body shapes (Sedan, Sport, SUV, Coupe, Hyper) with different
/// proportions. No meshes, textures or prefabs are downloaded — everything is
/// created in code with metallic URP Lit materials.
/// </summary>
public static class ProceduralCarBuilder
{
    // Muted colour palette for traffic cars (different speeds/colours per spec).
    static readonly Color[] TrafficColors =
    {
        new Color(0.92f, 0.92f, 0.92f), // white
        new Color(0.55f, 0.57f, 0.60f), // grey
        new Color(0.15f, 0.16f, 0.18f), // black
        new Color(0.20f, 0.35f, 0.70f), // blue
        new Color(0.75f, 0.18f, 0.18f), // red
        new Color(0.85f, 0.65f, 0.12f), // yellow
        new Color(0.20f, 0.55f, 0.30f), // green
        new Color(0.85f, 0.45f, 0.12f)  // orange
    };

    /// <summary>Build the player's car from its ScriptableObject definition.</summary>
    public static GameObject Build(CarProperties car, int colorIndex, int wheelStyle)
    {
        Color paint = car.GetColor(colorIndex);
        return BuildInternal(car.carName, car.bodyShape, paint, wheelStyle);
    }

    /// <summary>Build a random traffic car (random shape + colour).</summary>
    public static GameObject BuildTraffic()
    {
        var shape = (CarBodyShape)Random.Range(0, 5);
        Color paint = TrafficColors[Random.Range(0, TrafficColors.Length)];
        int wheels = Random.Range(0, 3);
        return BuildInternal("Traffic", shape, paint, wheels);
    }

    static GameObject BuildInternal(string rootName, CarBodyShape shape, Color paint, int wheelStyle)
    {
        var root = new GameObject(rootName);
        var paintRenderers = new List<Renderer>();
        var wheels = new List<Transform>();

        Material paintMat = MaterialLib.Get(paint, 0.55f, 0.7f);   // metallic body
        Material glassMat = MaterialLib.Get(new Color(0.05f, 0.08f, 0.12f), 0.9f, 0.95f);
        Material trimMat = MaterialLib.Get(new Color(0.10f, 0.10f, 0.11f), 0.2f, 0.3f);
        Material lightMat = MaterialLib.Get(new Color(1f, 0.95f, 0.80f), 0f, 0.9f);
        Material tailMat = MaterialLib.Get(new Color(0.9f, 0.1f, 0.1f), 0f, 0.8f);

        // Body proportions per shape: {length, width, bodyHeight, bodyY, cabinLen, cabinW, cabinH, cabinY, cabinZ, spoiler}
        float len, wid, bodyH, bodyY, cabLen, cabW, cabH, cabY, cabZ;
        bool spoiler = false, roofRails = false;

        switch (shape)
        {
            case CarBodyShape.Sedan:
                len = 4.3f; wid = 1.9f; bodyH = 0.65f; bodyY = 0.55f;
                cabLen = 2.1f; cabW = 1.7f; cabH = 0.55f; cabY = 1.10f; cabZ = -0.25f;
                break;
            case CarBodyShape.Sport:
                len = 4.5f; wid = 2.0f; bodyH = 0.50f; bodyY = 0.45f;
                cabLen = 1.7f; cabW = 1.7f; cabH = 0.42f; cabY = 0.92f; cabZ = -0.55f;
                spoiler = true;
                break;
            case CarBodyShape.SUV:
                len = 4.5f; wid = 2.0f; bodyH = 0.85f; bodyY = 0.70f;
                cabLen = 2.5f; cabW = 1.85f; cabH = 0.70f; cabY = 1.45f; cabZ = -0.10f;
                roofRails = true;
                break;
            case CarBodyShape.Coupe:
                len = 4.2f; wid = 1.9f; bodyH = 0.55f; bodyY = 0.48f;
                cabLen = 1.8f; cabW = 1.65f; cabH = 0.45f; cabY = 0.98f; cabZ = -0.50f;
                break;
            default: // Hyper
                len = 4.6f; wid = 2.05f; bodyH = 0.42f; bodyY = 0.40f;
                cabLen = 1.5f; cabW = 1.6f; cabH = 0.36f; cabY = 0.80f; cabZ = -0.35f;
                spoiler = true;
                break;
        }

        // ── Body + cabin ─────────────────────────────────────────
        Renderer body = Box(root.transform, "Body", new Vector3(wid, bodyH, len),
            new Vector3(0f, bodyY, 0f), paintMat);
        paintRenderers.Add(body);

        Renderer cabin = Box(root.transform, "Cabin", new Vector3(cabW, cabH, cabLen),
            new Vector3(0f, cabY, cabZ), glassMat);
        paintRenderers.Add(cabin); // recolouring cabin keeps windows tinted via shared paint? no — cabin stays glass:
        paintRenderers.Remove(cabin);

        // ── Spoiler / roof rails / bumpers ───────────────────────
        if (spoiler)
        {
            Box(root.transform, "SpoilerWing", new Vector3(wid * 0.95f, 0.07f, 0.35f),
                new Vector3(0f, bodyY + bodyH * 0.5f + 0.45f, -len * 0.46f), trimMat);
            Box(root.transform, "SpoilerPostL", new Vector3(0.08f, 0.4f, 0.08f),
                new Vector3(-wid * 0.3f, bodyY + bodyH * 0.5f + 0.22f, -len * 0.46f), trimMat);
            Box(root.transform, "SpoilerPostR", new Vector3(0.08f, 0.4f, 0.08f),
                new Vector3(wid * 0.3f, bodyY + bodyH * 0.5f + 0.22f, -len * 0.46f), trimMat);
        }
        if (roofRails)
        {
            Box(root.transform, "RailL", new Vector3(0.08f, 0.08f, cabLen * 0.9f),
                new Vector3(-cabW * 0.35f, cabY + cabH * 0.5f + 0.04f, cabZ), trimMat);
            Box(root.transform, "RailR", new Vector3(0.08f, 0.08f, cabLen * 0.9f),
                new Vector3(cabW * 0.35f, cabY + cabH * 0.5f + 0.04f, cabZ), trimMat);
        }

        // Bumpers + lights.
        Box(root.transform, "BumperF", new Vector3(wid * 0.98f, 0.22f, 0.18f),
            new Vector3(0f, 0.35f, len * 0.5f - 0.05f), trimMat);
        Box(root.transform, "BumperR", new Vector3(wid * 0.98f, 0.22f, 0.18f),
            new Vector3(0f, 0.35f, -len * 0.5f + 0.05f), trimMat);
        Box(root.transform, "HeadL", new Vector3(0.35f, 0.14f, 0.08f),
            new Vector3(-wid * 0.32f, bodyY + 0.05f, len * 0.5f), lightMat);
        Box(root.transform, "HeadR", new Vector3(0.35f, 0.14f, 0.08f),
            new Vector3(wid * 0.32f, bodyY + 0.05f, len * 0.5f), lightMat);
        Box(root.transform, "TailL", new Vector3(0.35f, 0.14f, 0.08f),
            new Vector3(-wid * 0.32f, bodyY + 0.05f, -len * 0.5f), tailMat);
        Box(root.transform, "TailR", new Vector3(0.35f, 0.14f, 0.08f),
            new Vector3(wid * 0.32f, bodyY + 0.05f, -len * 0.5f), tailMat);

        // ── Wheels (style changes radius / width / hub colour) ───
        float radius, width;
        Color hubColor;
        switch (wheelStyle % 3)
        {
            case 1:  // sport
                radius = 0.36f; width = 0.26f; hubColor = new Color(0.75f, 0.75f, 0.78f);
                break;
            case 2:  // off-road
                radius = 0.42f; width = 0.32f; hubColor = new Color(0.35f, 0.32f, 0.28f);
                break;
            default: // standard
                radius = 0.33f; width = 0.24f; hubColor = new Color(0.15f, 0.15f, 0.15f);
                break;
        }

        Material tireMat = MaterialLib.Get(new Color(0.06f, 0.06f, 0.06f), 0f, 0.2f);
        Material hubMat = MaterialLib.Get(hubColor, 0.8f, 0.6f);

        float axleX = wid * 0.5f - width * 0.5f - 0.05f;
        float axleZ = len * 0.31f;
        Vector3[] wheelPos =
        {
            new Vector3(-axleX, radius,  axleZ), new Vector3(axleX, radius,  axleZ),
            new Vector3(-axleX, radius, -axleZ), new Vector3(axleX, radius, -axleZ)
        };
        for (int i = 0; i < 4; i++)
        {
            var pivot = new GameObject("Wheel" + i);
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = wheelPos[i];

            GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(tire.GetComponent<Collider>());
            tire.name = "Tire";
            tire.transform.SetParent(pivot.transform, false);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // axis → sideways
            tire.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f);
            tire.GetComponent<Renderer>().sharedMaterial = tireMat;

            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(hub.GetComponent<Collider>());
            hub.name = "Hub";
            hub.transform.SetParent(pivot.transform, false);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hub.transform.localScale = new Vector3(radius * 1.1f, width * 0.55f, radius * 1.1f);
            hub.GetComponent<Renderer>().sharedMaterial = hubMat;

            wheels.Add(pivot.transform);
        }

        var visual = root.AddComponent<CarVisual>();
        visual.Bind(wheels.ToArray(), paintRenderers.ToArray());
        return root;
    }

    static Renderer Box(Transform parent, string name, Vector3 scale, Vector3 localPos, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(go.GetComponent<Collider>()); // collisions are code-based, no physics needed
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.transform.localPosition = localPos;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.GetComponent<Renderer>();
    }
}
