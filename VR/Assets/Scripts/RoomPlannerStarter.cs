using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

// Attach to one empty GameObject in a new 3D scene, then press Play.
// Desktop prototype UI: requires Active Input Handling = Both or Input Manager.
public partial class RoomPlannerStarter : MonoBehaviour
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
    private bool overview;
    private static readonly string[] ColourNames = { "Cream", "Sage", "Blue", "Charcoal", "Oak", "Terracotta", "Grey", "White" };
    private static readonly Color[] FurnitureColours = {
        new Color(.85f,.78f,.69f), new Color(.53f,.61f,.52f), new Color(.32f,.43f,.55f),
        new Color(.25f,.27f,.29f), new Color(.65f,.49f,.34f), new Color(.71f,.43f,.32f),
        new Color(.55f,.55f,.55f), Color.white };

    private readonly Dictionary<Renderer, Material[]> originalFurnitureMaterials = new Dictionary<Renderer, Material[]>();
    private readonly Dictionary<Color, Material> furniturePalette = new Dictionary<Color, Material>();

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
    private const float PanelWidth = 440;
    [Header("Desktop menu")]
    [Range(0.8f, 1.5f)] public float menuSize = 1f;
    private GUISkin menuSkin;
    private GUIStyle[] colourStyles;
    private GUIStyle titleStyle, sectionStyle, primaryStyle, dangerStyle;
    private readonly List<Texture2D> uiTextures = new List<Texture2D>();
    private Material[] woodMaterials;
    private static readonly string[] FloorNames = { "Light Oak", "Natural Oak", "Walnut", "Grey Wood", "Whitewashed", "Dark Wood" };
    private static readonly Color[] FloorColours = { new Color32(216,186,145,255), new Color32(184,143,99,255), new Color32(112,80,58,255), new Color32(163,163,163,255), new Color32(221,214,201,255), new Color32(73,68,64,255) };
    private static readonly string[] WallNames = { "White", "Cream", "Beige", "Sage", "Soft Blue", "Grey" };
    private static readonly Color[] WallColours = { Color.white, new Color(.94f,.91f,.85f), new Color32(209,190,165,255), new Color32(165,180,156,255), new Color32(162,184,203,255), new Color32(155,157,161,255) };
    private GUIStyle[] floorStyles, wallStyles;
    private int floorChoice = 1, wallChoice = 1;
    private bool appearanceOpen;

    private Renderer ceiling;
    private bool showGrid = true;

    private void Start()
    {
        // A separate root keeps dimensions correct even if this component's host is scaled.
        generated = new GameObject("Room Planner - Runtime Objects").transform;
        floorMaterial = MakeMaterial(new Color(.72f,.57f,.40f));
        wallMaterial = MakeMaterial(new Color(.94f,.91f,.85f));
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
        gridMaterial = MakeMaterial(new Color(.60f,.49f,.36f));
        woodMaterials = new Material[5];
        for (int i = 0; i < woodMaterials.Length; i++)
            woodMaterials[i] = MakeMaterial(new Color(.72f + i*.025f, .56f + i*.022f, .39f + i*.02f));
        BuildRoom();
    }

    private LineRenderer selectionOutline;

    private GameObject draggedItem;
    private Vector3 dragOffset;

    private static bool Dimension(string text, out float value)
    {
        return float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) &&
            !float.IsInfinity(value) && value >= 0.05f && value <= 50;
    }

    private void OnDestroy()
    {
        if (gridMesh != null) Destroy(gridMesh);
        if (menuSkin != null) Destroy(menuSkin);
        foreach (Texture2D texture in uiTextures) if (texture != null) Destroy(texture);
        if (generated != null) Destroy(generated.gameObject);
        foreach (Material material in materials) if (material != null) Destroy(material);
    }
}
