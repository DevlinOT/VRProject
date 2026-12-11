using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

public partial class RoomPlannerStarter
{
    private void SetFinishColour(Material material, Color colour)
    {
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
    }

    private void ApplyAppearance()
    {
        Color c = FloorColours[floorChoice];
        SetFinishColour(floorMaterial, c);
        for (int i = 0; i < woodMaterials.Length; i++)
        {
            Color shade = i == 0 ? c : Color.Lerp(c, Color.white, i * .025f);
            SetFinishColour(woodMaterials[i], shade);
        }
        SetFinishColour(wallMaterial, WallColours[wallChoice]);
    }

    private Material MakeMaterial(Color colour)
    {
        // Unlit materials give predictable placeholder colours without lighting setup.
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null)
            shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
        materials.Add(material);
        return material;
    }

    private GameObject Box(string label, Vector3 size, Vector3 position, Transform parent, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = label;
        box.transform.SetParent(parent, false);
        box.transform.localScale = size;
        box.transform.localPosition = position;
        box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private void BuildRoom()
    {
        if (room != null) { room.gameObject.SetActive(false); Destroy(room.gameObject); }
        walls.Clear();
        room = new GameObject("Room").transform;
        room.SetParent(generated, false);
        const float t = 0.1f;
        Box("Floor - top at Y zero", new Vector3(width, t, length), new Vector3(0, -t / 2, 0), room, floorMaterial);
        AddWall(new Vector3(width + 2 * t, height, t), new Vector3(0, height / 2, (length + t) / 2));
        AddWall(new Vector3(width + 2 * t, height, t), new Vector3(0, height / 2, -(length + t) / 2));
        AddWall(new Vector3(t, height, length), new Vector3((width + t) / 2, height / 2, 0));
        AddWall(new Vector3(t, height, length), new Vector3(-(width + t) / 2, height / 2, 0));
        // Decorative boards have no colliders: the original floor still handles physics.
        int rows = Mathf.CeilToInt(length / .22f);
        float rowDepth = length / rows;
        for (int row = 0; row < rows; row++)
        {
            float x = -width / 2;
            int col = 0;
            while (x < width / 2 - .0001f)
            {
                float span = Mathf.Min(col == 0 && row % 2 == 1 ? .65f : 1.3f, width / 2 - x);
                var board = Box("Oak board", new Vector3(Mathf.Max(.001f,span-.006f), .001f, rowDepth-.006f),
                    new Vector3(x+span/2, .0005f, -length/2+(row+.5f)*rowDepth), room,
                    woodMaterials[(row*7+col*3)%woodMaterials.Length]);
                board.GetComponent<Collider>().enabled = false;
                x += span;
                col++;
            }
        }
        var roof = Box("Ceiling", new Vector3(width+.2f,.1f,length+.2f), new Vector3(0,height+.05f,0), room, wallMaterial);
        roof.GetComponent<Collider>().enabled = false;
        ceiling = roof.GetComponent<Renderer>();
        UpdateWallVisibility();
        BuildGrid();
    }

    // A single line mesh is cheaper than hundreds of individual grid objects.
    // Grid intersections represent object centres, measured from the room centre.
    private void BuildGrid()
    {
        if (gridMesh != null) Destroy(gridMesh);
        floorGrid = new GameObject("10 cm Floor Grid");
        floorGrid.transform.SetParent(room, false);
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        int columns = Mathf.FloorToInt(width / (2 * GridSize));
        int rows = Mathf.FloorToInt(length / (2 * GridSize));
        for (int i = -columns; i <= columns; i++)
        {
            vertices.Add(new Vector3(i * GridSize, 0.002f, -length / 2));
            vertices.Add(new Vector3(i * GridSize, 0.002f, length / 2));
        }
        for (int i = -rows; i <= rows; i++)
        {
            vertices.Add(new Vector3(-width / 2, 0.002f, i * GridSize));
            vertices.Add(new Vector3(width / 2, 0.002f, i * GridSize));
        }
        for (int i = 0; i < vertices.Count; i++) indices.Add(i);
        gridMesh = new Mesh { name = "Room Planner Grid" };
        gridMesh.SetVertices(vertices);
        gridMesh.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
        gridMesh.RecalculateBounds();
        floorGrid.AddComponent<MeshFilter>().sharedMesh = gridMesh;
        floorGrid.AddComponent<MeshRenderer>().sharedMaterial = gridMaterial;
        floorGrid.SetActive(showGrid && !firstPerson && !overview);
    }

    // Choose the nearest VALID grid intersection. Clamping after rounding can
    // leave objects off-grid at walls, so instead clamp the integer grid index.
    private void AddWall(Vector3 size, Vector3 position)
    {
        walls.Add(Box("Wall", size, position, room, wallMaterial).GetComponent<Renderer>());
    }

    private void ApplyRoom()
    {
        float w, l, h;
        if (!Dimension(roomWidth, out w) || !Dimension(roomLength, out l) || !Dimension(roomHeight, out h))
        { message = "Use numbers from 0.05 to 50 metres."; return; }
        // Preserve existing furniture. Reject a resize that makes any object too large.
        foreach (GameObject item in objects)
        {
            Vector2 footprint = Footprint(item);
            if (footprint.x > w || footprint.y > l || item.transform.localScale.y > h)
            { message = "An existing object will not fit. Delete it or use a larger room."; return; }
        }
        width = w; length = l; height = h;
        BuildRoom();
        foreach (GameObject item in objects) FinishPlacement(item);
        message = "Room updated. Existing objects kept inside the room.";
        if (firstPerson && !PlacePlayer())
        {
            ReturnToPlanner();
            walkMessage = "Make some floor space before starting the walkthrough.";
        }
    }

}
