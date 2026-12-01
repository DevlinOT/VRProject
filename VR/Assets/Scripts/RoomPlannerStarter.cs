using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

// Attach to one empty GameObject in a new 3D scene, then press Play.
// Desktop prototype UI: requires Active Input Handling = Both or Input Manager.
public class RoomPlannerStarter : MonoBehaviour
{
    private string roomWidth = "4", roomLength = "5", roomHeight = "2.5";
    private string objectWidth = "1.2", objectDepth = "0.6", objectHeight = "0.75";
    private string objectName = "Bed";
    private static readonly string[] FurnitureNames = { "Cube", "Bed", "Table", "Dresser", "Wardrobe", "Chair" };
    private int selectedFurniture = 1;
    private float width = 4, length = 5, height = 2.5f;
    private Transform generated, room;
    private Camera viewCamera;
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Renderer> walls = new List<Renderer>();
    private Material floorMaterial, wallMaterial;
    private int selected = -1, nextId = 1;
    private bool showWalls;
    private bool firstPerson;
    private CharacterController player;
    private Camera playerCamera;
    private RoomPlannerPlayerController playerControls;
    private string walkMessage = "";
    private bool snapToGrid = true;
    private const float GridSize = 0.1f; // 10 centimetres; positions only, never dimensions.
    private GameObject floorGrid;
    private Mesh gridMesh;
    private Material gridMaterial;
    private GameObject movingItem;
    private Vector2 scroll;
    private string message = "Enter dimensions in metres, then add an object.";
    [Header("Furniture")]
    [Tooltip("Drag each static model or prefab from the Project window into its matching slot.")]
    [FormerlySerializedAs("furnitureModel")]
    [SerializeField] private GameObject bedModel;
    [SerializeField] private GameObject tableModel;
    [SerializeField] private GameObject dresserModel;
    [SerializeField] private GameObject wardrobeModel;
    [SerializeField] private GameObject chairModel;
    private const float PanelWidth = 360;
    [Header("Desktop menu")]
    [Range(0.8f, 1.5f)] public float menuSize = 1f;
    private GUISkin menuSkin;

    // Scale the UI with the rendered resolution, including 4K Game previews.
    private float MenuScale()
    {
        float resolutionScale = Mathf.Min(Screen.width / 1280f, Screen.height / 800f);
        return Mathf.Max(0.1f, resolutionScale * menuSize);
    }

    private float PanelPixels()
    {
        return Mathf.Min(PanelWidth * MenuScale(), Screen.width * 0.48f);
    }

    private void PrepareMenuSkin()
    {
        if (menuSkin != null) return;
        menuSkin = Instantiate(GUI.skin);
        menuSkin.label.fontSize = 16;
        menuSkin.label.wordWrap = true;
        menuSkin.label.normal.textColor = new Color(0.88f, 0.92f, 0.97f);
        menuSkin.textField.fontSize = 16;
        menuSkin.textField.fixedHeight = 32;
        menuSkin.textField.padding = new RectOffset(8, 8, 6, 6);
        menuSkin.button.fontSize = 16;
        menuSkin.button.fixedHeight = 36;
        menuSkin.button.margin = new RectOffset(0, 0, 5, 5);
        menuSkin.toggle.fontSize = 15;
        menuSkin.toggle.wordWrap = true;
        menuSkin.toggle.padding = new RectOffset(22, 4, 3, 3);
        menuSkin.toggle.margin = new RectOffset(0, 0, 6, 6);
        menuSkin.horizontalSlider.margin = new RectOffset(5, 5, 10, 10);
    }

    private void Start()
    {
        // A separate root keeps dimensions correct even if this component's host is scaled.
        generated = new GameObject("Room Planner - Runtime Objects").transform;
        floorMaterial = MakeMaterial(new Color(0.70f, 0.76f, 0.80f));
        wallMaterial = MakeMaterial(new Color(0.90f, 0.91f, 0.94f));
        viewCamera = CreateRoomCamera("Planner Camera", generated, true);

        Transform playerRoot = new GameObject("Room Planner Player").transform;
        playerRoot.SetParent(generated, false);
        player = playerRoot.gameObject.AddComponent<CharacterController>();
        player.enabled = false;
        player.minMoveDistance = 0f;
        playerCamera = CreateRoomCamera("First Person Camera", playerRoot, false);
        playerCamera.fieldOfView = 65f;
        playerCamera.enabled = false;
        playerControls = playerRoot.gameObject.AddComponent<RoomPlannerPlayerController>();
        playerControls.SetCamera(playerCamera);
        gridMaterial = MakeMaterial(new Color(0.57f, 0.64f, 0.70f));
        BuildRoom();
    }

    private Camera CreateRoomCamera(string label, Transform parent, bool orthographic)
    {
        Camera camera = new GameObject(label).AddComponent<Camera>();
        camera.transform.SetParent(parent, false);
        camera.orthographic = orthographic;
        camera.depth = 100;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.15f, 0.20f);
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 500f;
        return camera;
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
        floorGrid.SetActive(snapToGrid);
    }

    // Choose the nearest VALID grid intersection. Clamping after rounding can
    // leave objects off-grid at walls, so instead clamp the integer grid index.
    private static float SnapAxis(float position, float limit)
    {
        int maxIndex = Mathf.Max(0, Mathf.FloorToInt(limit / GridSize + 0.00001f));
        int index = Mathf.RoundToInt(position / GridSize);
        return Mathf.Clamp(index, -maxIndex, maxIndex) * GridSize;
    }

    private void FinishPlacement(GameObject item)
    {
        if (item == null) return;
        ClampToRoom(item);
        if (!snapToGrid) return;
        Vector2 footprint = Footprint(item);
        Vector3 p = item.transform.position;
        p.x = SnapAxis(p.x, Mathf.Max(0, (width - footprint.x) / 2));
        p.z = SnapAxis(p.z, Mathf.Max(0, (length - footprint.y) / 2));
        item.transform.position = p;
    }

    private void AddWall(Vector3 size, Vector3 position)
    {
        walls.Add(Box("Wall", size, position, room, wallMaterial).GetComponent<Renderer>());
    }

    private void UpdateWallVisibility()
    {
        foreach (Renderer wall in walls)
            wall.enabled = firstPerson || showWalls;
    }

    private void ToggleView()
    {
        if (firstPerson)
        {
            ReturnToPlanner();
            return;
        }

        if (!PlacePlayer())
        {
            walkMessage = "Make some floor space before starting the walkthrough.";
            return;
        }

        firstPerson = true;
        walkMessage = "";
        UpdateWallVisibility();
        UpdateCameraViewports();
        viewCamera.enabled = false;
        playerCamera.enabled = true;
        StartWalking();
    }

    private bool PlacePlayer()
    {
        player.enabled = false;
        float bodyHeight = Mathf.Min(1.8f, height * 0.9f);
        float radius = Mathf.Min(0.24f, bodyHeight * 0.24f, Mathf.Min(width, length) * 0.22f);
        player.stepOffset = 0f;
        player.radius = radius;
        player.height = bodyHeight;
        player.center = Vector3.up * (bodyHeight * 0.5f);
        player.skinWidth = Mathf.Min(0.025f, radius * 0.1f);
        player.stepOffset = Mathf.Min(0.15f, bodyHeight * 0.2f);

        // Try the near side first, then look for a clear spot around the room.
        float xLimit = width * 0.5f - radius * 1.1f;
        float zLimit = length * 0.5f - radius * 1.1f;
        Physics.SyncTransforms();
        if (!TrySpawnPlayer(0f, -zLimit, bodyHeight, radius))
        {
            for (int row = 0; row <= 8; row++)
            {
                for (int column = 0; column <= 8; column++)
                {
                    if (TrySpawnPlayer(Mathf.Lerp(-xLimit, xLimit, column / 8f),
                        Mathf.Lerp(-zLimit, zLimit, row / 8f), bodyHeight, radius))
                        return true;
                }
            }
            return false;
        }
        return true;
    }

    private bool TrySpawnPlayer(float x, float z, float bodyHeight, float radius)
    {
        Vector3 feet = new Vector3(x, 0.002f, z);
        Vector3 lower = feet + Vector3.up * radius;
        Vector3 upper = feet + Vector3.up * (bodyHeight - radius);
        if (Physics.CheckCapsule(lower, upper, radius, ~0, QueryTriggerInteraction.Ignore))
            return false;

        // Face inward when starting near a side wall or at the far end.
        Vector3 inward = new Vector3(-x, 0f, -z);
        Quaternion facing = inward.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(inward)
            : Quaternion.identity;
        player.transform.SetPositionAndRotation(feet, facing);
        playerCamera.transform.localPosition = Vector3.up * (bodyHeight * 0.91f);
        playerControls.ResetLook();
        player.enabled = true;
        return true;
    }

    private void StartWalking()
    {
        GUI.FocusControl(null);
        playerControls.BeginWalking();
    }

    private void ReturnToPlanner()
    {
        playerControls.PauseWalking();
        firstPerson = false;
        playerCamera.enabled = false;
        player.enabled = false;
        viewCamera.enabled = true;
        UpdateWallVisibility();
    }

    private void OnDisable()
    {
        if (firstPerson) ReturnToPlanner();
    }

    private float UpdateCameraViewports()
    {
        float panel = PanelPixels();
        float viewWidth = Mathf.Max(1, Screen.width - panel);
        var viewport = new Rect(panel, 0, viewWidth, Screen.height);
        float aspect = viewWidth / Mathf.Max(1, Screen.height);
        viewCamera.pixelRect = viewport;
        viewCamera.aspect = aspect;
        playerCamera.pixelRect = viewport;
        playerCamera.aspect = aspect;
        return aspect;
    }

    private void LateUpdate()
    {
        if (viewCamera == null) return;
        float aspect = UpdateCameraViewports();
        viewCamera.transform.position = new Vector3(0, height + 50, 0);
        viewCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
        viewCamera.orthographicSize = Mathf.Max(length / 2 + 0.5f, (width / 2 + 0.5f) / aspect);
    }

    private static bool Dimension(string text, out float value)
    {
        return float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) &&
            !float.IsInfinity(value) && value >= 0.05f && value <= 50;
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

    private GameObject GetSelectedModel()
    {
        switch (selectedFurniture)
        {
            case 1: return bedModel;
            case 2: return tableModel;
            case 3: return dresserModel;
            case 4: return wardrobeModel;
            case 5: return chairModel;
            default: return null;
        }
    }

    private void AddObject(GameObject model)
    {
        float w, d, h;
        if (!Dimension(objectWidth, out w) || !Dimension(objectDepth, out d) || !Dimension(objectHeight, out h))
        { message = "Use numbers from 0.05 to 50 metres."; return; }
        if (w > width || d > length || h > height)
        { message = "That object is too large for this room."; return; }

        Transform fittedModel = null;
        if (model != null)
        {
            fittedModel = FitModelToUnitCube(model);
            if (fittedModel == null)
            {
                message = "The assigned model needs a visible 3D mesh. Try a static model or prefab.";
                return;
            }
        }

        string defaultName = FurnitureNames[selectedFurniture];
        string label = string.IsNullOrWhiteSpace(objectName) ? defaultName : objectName.Trim();
        Material material = MakeMaterial(Color.HSVToRGB((nextId * 0.17f) % 1, 0.65f, 0.95f));
        GameObject item = Box(label + " " + nextId++, new Vector3(w, h, d),
            new Vector3(0, h / 2, 0), generated, material);
        if (fittedModel != null)
        {
            // Preserve the fitted local transform. The cube supplies the final dimensions.
            fittedModel.SetParent(item.transform, false);
            item.GetComponent<MeshRenderer>().enabled = false;
        }
        objects.Add(item);
        selected = objects.Count - 1;
        message = label + " added at the centre. Use the sliders below to move it.";
    }

    private Transform FitModelToUnitCube(GameObject model)
    {
        // This root starts at the world origin with unit scale and no rotation.
        // Measure all the visible meshes before adding the parent cube's scale.
        Transform fitRoot = new GameObject("Fitted Model").transform;
        GameObject instance = Instantiate(model, fitRoot, false);
        Bounds bounds = default;
        bool foundMesh = false;
        foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                !renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
            {
                continue;
            }

            if (foundMesh)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            else
            {
                bounds = renderer.bounds;
                foundMesh = true;
            }
        }

        Vector3 size = bounds.size;
        if (!foundMesh || !CanFitAxis(size.x) || !CanFitAxis(size.y) || !CanFitAxis(size.z))
        {
            fitRoot.gameObject.SetActive(false);
            Destroy(fitRoot.gameObject);
            return null;
        }

        Vector3 scale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
        fitRoot.localScale = scale;
        fitRoot.localPosition = -Vector3.Scale(bounds.center, scale);
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }
        return fitRoot;
    }

    private static bool CanFitAxis(float size)
    {
        return size > 0.000001f && !float.IsInfinity(size);
    }

    // Exact footprint for the supported 90-degree rotations.
    private static Vector2 Footprint(GameObject item)
    {
        Vector3 size = item.transform.localScale;
        int quarterTurns = Mathf.RoundToInt(item.transform.eulerAngles.y / 90);
        return quarterTurns % 2 == 0 ? new Vector2(size.x, size.z) : new Vector2(size.z, size.x);
    }

    private void ClampToRoom(GameObject item)
    {
        Vector2 f = Footprint(item);
        Vector3 p = item.transform.position;
        p.x = Mathf.Clamp(p.x, -(width - f.x) / 2, (width - f.x) / 2);
        p.z = Mathf.Clamp(p.z, -(length - f.y) / 2, (length - f.y) / 2);
        p.y = item.transform.localScale.y / 2;
        item.transform.position = p;
    }

    private void Field(string label, ref string value)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(110), GUILayout.Height(32));
        value = GUILayout.TextField(value, 32);
        GUILayout.EndHorizontal();
    }

    private void OnGUI()
    {
        if (generated == null) return;
        bool pointerReleased = Event.current.rawType == EventType.MouseUp;
        PrepareMenuSkin();
        Matrix4x4 previousMatrix = GUI.matrix;
        GUISkin previousSkin = GUI.skin;
        Color previousColour = GUI.color;
        float scale = MenuScale();
        float panel = PanelPixels() / scale;
        float panelHeight = Screen.height / scale;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
        GUI.skin = menuSkin;
        GUI.color = new Color(0.09f, 0.12f, 0.17f, 1);
        GUI.DrawTexture(new Rect(0, 0, panel, panelHeight), Texture2D.whiteTexture);
        GUI.color = previousColour;
        GUILayout.BeginArea(new Rect(14, 14, panel - 28, panelHeight - 28));
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("ROOM PLANNER | metres");
        if (GUILayout.Button(firstPerson ? "Top-down view" : "First-person view"))
            ToggleView();
        if (firstPerson)
        {
            if (playerControls.IsWalking)
            {
                GUILayout.Label(Cursor.lockState == CursorLockMode.Locked
                    ? "WASD to walk. Mouse to look. Esc to edit furniture."
                    : "WASD to walk. Hold right mouse to look. Esc to edit furniture.");
            }
            else if (GUILayout.Button("Resume walking"))
            {
                StartWalking();
            }
        }
        else if (!string.IsNullOrEmpty(walkMessage))
        {
            GUILayout.Label(walkMessage);
        }
        GUILayout.Label("1. ROOM DIMENSIONS");
        Field("Width (X)", ref roomWidth);
        Field("Length (Z)", ref roomLength);
        Field("Height (Y)", ref roomHeight);
        if (GUILayout.Button("Create / Update Room")) ApplyRoom();
        bool visible = GUILayout.Toggle(showWalls, "Show walls");
        if (visible != showWalls)
        {
            showWalls = visible;
            UpdateWallVisibility();
        }
        GUILayout.Space(10);
        GUILayout.Label("2. ADD AN OBJECT");
        int furnitureChoice = GUILayout.SelectionGrid(selectedFurniture, FurnitureNames, 3, GUILayout.Height(80));
        if (furnitureChoice != selectedFurniture)
        {
            // Keep custom names, and update names that still match the previous type.
            if (string.IsNullOrWhiteSpace(objectName) || objectName == FurnitureNames[selectedFurniture])
            {
                objectName = FurnitureNames[furnitureChoice];
            }
            selectedFurniture = furnitureChoice;
        }
        Field("Name", ref objectName);
        Field("Width (X)", ref objectWidth);
        Field("Depth (Z)", ref objectDepth);
        Field("Height (Y)", ref objectHeight);
        GameObject model = GetSelectedModel();
        bool canAdd = selectedFurniture == 0 || model != null;
        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && canAdd;
        if (GUILayout.Button("Add " + FurnitureNames[selectedFurniture])) AddObject(model);
        GUI.enabled = previousEnabled;
        if (!canAdd)
        {
            GUILayout.Label("Assign the " + FurnitureNames[selectedFurniture] + " Model slot in the Inspector.");
        }
        GUILayout.Space(10);
        GUILayout.Label(message);
        GUILayout.Space(10);
        GUILayout.Label("3. SELECT AND MOVE");
        bool snap = GUILayout.Toggle(snapToGrid, "Snap to Grid (10 cm)");
        if (snap != snapToGrid)
        {
            snapToGrid = snap;
            floorGrid.SetActive(snap);
            // Toggling changes future placement; it does not rearrange the whole room.
        }
        GUILayout.Label(snapToGrid ? "Release a slider to snap the object centre." : "Free movement: snapping is off.");
        for (int i = 0; i < objects.Count; i++)
            if (GUILayout.Button((selected == i ? "> " : "") + objects[i].name)) selected = i;
        if (selected >= 0 && selected < objects.Count)
        {
            GameObject item = objects[selected];
            Vector2 footprint = Footprint(item);
            Vector3 p = item.transform.position;
            bool previousChanged = GUI.changed;
            GUI.changed = false;
            GUILayout.Label("Left / Right (X): " + p.x.ToString("F2") + " m");
            float xLimit = (width - footprint.x) / 2;
            p.x = xLimit > 0 ? GUILayout.HorizontalSlider(p.x, -xLimit, xLimit) : 0;
            GUILayout.Label("Back / Forward (Z): " + p.z.ToString("F2") + " m");
            float zLimit = (length - footprint.y) / 2;
            p.z = zLimit > 0 ? GUILayout.HorizontalSlider(p.z, -zLimit, zLimit) : 0;
            if (GUI.changed) movingItem = item;
            GUI.changed = GUI.changed || previousChanged;
            item.transform.position = p;
            if (GUILayout.Button("Rotate 90 degrees"))
            {
                if (footprint.y <= width && footprint.x <= length)
                { item.transform.Rotate(0, 90, 0); FinishPlacement(item); }
                else message = "There is not enough room for that rotation.";
            }
            if (GUILayout.Button("Delete Selected Object"))
            {
                Material material = item.GetComponent<Renderer>().sharedMaterial;
                objects.RemoveAt(selected);
                item.SetActive(false);
                Destroy(item);
                materials.Remove(material);
                Destroy(material);
                selected = objects.Count - 1;
            }
        }
        GUILayout.Space(10);
        GUILayout.Label("Objects can overlap. Changes reset when you stop Play mode.");
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        GUI.matrix = previousMatrix;
        GUI.skin = previousSkin;
        GUI.color = previousColour;
        // Capture raw MouseUp before a slider consumes it. Keyboard slider edits
        // have no mouse capture, so those are finalised immediately as well.
        if (movingItem != null && (pointerReleased || GUIUtility.hotControl == 0))
        {
            FinishPlacement(movingItem);
            movingItem = null;
        }
    }

    private void OnDestroy()
    {
        if (gridMesh != null) Destroy(gridMesh);
        if (menuSkin != null) Destroy(menuSkin);
        if (generated != null) Destroy(generated.gameObject);
        foreach (Material material in materials) if (material != null) Destroy(material);
    }
}
