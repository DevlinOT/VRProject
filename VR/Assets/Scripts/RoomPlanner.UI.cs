using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

public partial class RoomPlannerStarter
{
    private GUIStyle[] AppearanceStyles(Color[] palette)
    {
        var styles = new GUIStyle[palette.Length];
        for (int i = 0; i < palette.Length; i++)
        {
            Color c = palette[i];
            var style = new GUIStyle(menuSkin.button) { fontSize = 13, margin = new RectOffset(2,2,4,4) };
            FlatButton(style, c, Color.Lerp(c, Color.white, .12f), c);
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = c.grayscale > .55f ? Color.black : Color.white;
            styles[i] = style;
        }
        return styles;
    }

    private int FinishButtons(string[] names, GUIStyle[] styles, int selectedFinish)
    {
        for (int row = 0; row < 2; row++)
        {
            GUILayout.BeginHorizontal();
            for (int col = 0; col < 3; col++)
            {
                int i = row * 3 + col;
                if (GUILayout.Button((i == selectedFinish ? "> " : "") + names[i], styles[i], GUILayout.ExpandWidth(true))) selectedFinish = i;
            }
            GUILayout.EndHorizontal();
        }
        return selectedFinish;
    }

    private Texture2D Solid(Color color)
    {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        uiTextures.Add(texture);
        return texture;
    }

    private void FlatButton(GUIStyle style, Color normal, Color hover, Color active)
    {
        style.normal.background = Solid(normal);
        style.hover.background = Solid(hover);
        style.active.background = Solid(active);
        style.focused.background = style.normal.background;
        style.onNormal.background = style.active.background;
        style.onHover.background = style.active.background;
        style.onActive.background = style.active.background;
        style.onFocused.background = style.active.background;
        style.border = new RectOffset();
        foreach (GUIStyleState state in new[] { style.normal, style.hover, style.active, style.focused,
            style.onNormal, style.onHover, style.onActive, style.onFocused }) state.textColor = Color.white;
    }

    private void Section(string label)
    {
        GUILayout.Space(8);
        GUILayout.Label(label, sectionStyle);
    }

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
        menuSkin.button.fontSize = 20;
        menuSkin.button.fixedHeight = 48;
        menuSkin.button.margin = new RectOffset(4, 4, 8, 8);
        menuSkin.toggle.fontSize = 15;
        menuSkin.toggle.wordWrap = true;
        menuSkin.toggle.padding = new RectOffset(22, 4, 3, 3);
        menuSkin.toggle.margin = new RectOffset(0, 0, 6, 6);
        menuSkin.horizontalSlider.margin = new RectOffset(10, 10, 15, 15);
        menuSkin.horizontalSlider.fixedHeight = 24;
        menuSkin.horizontalSliderThumb.fixedWidth = 26;
        menuSkin.horizontalSliderThumb.fixedHeight = 24;
        FlatButton(menuSkin.button, new Color(.19f,.24f,.32f), new Color(.25f,.32f,.42f), new Color(.20f,.40f,.68f));
        primaryStyle = new GUIStyle(menuSkin.button);
        FlatButton(primaryStyle, new Color(.16f,.36f,.72f), new Color(.22f,.45f,.85f), new Color(.12f,.29f,.60f));
        dangerStyle = new GUIStyle(menuSkin.button);
        FlatButton(dangerStyle, new Color(.55f,.19f,.23f), new Color(.68f,.24f,.28f), new Color(.45f,.15f,.19f));
        colourStyles = new GUIStyle[FurnitureColours.Length];
        for (int i = 0; i < colourStyles.Length; i++)
        {
            Color c = FurnitureColours[i];
            var style = new GUIStyle(menuSkin.button) { fontSize = 13, margin = new RectOffset(2, 2, 4, 4) };
            FlatButton(style, c, Color.Lerp(c, Color.white, .15f), c);
            Color ink = c.grayscale > .55f ? Color.black : Color.white;
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = ink;
            colourStyles[i] = style;
        }
        floorStyles = AppearanceStyles(FloorColours);
        wallStyles = AppearanceStyles(WallColours);
        titleStyle = new GUIStyle(menuSkin.label) { fontSize = 29, fontStyle = FontStyle.Bold };
        sectionStyle = new GUIStyle(menuSkin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        sectionStyle.normal.textColor = new Color(.55f,.76f,1f);
    }

    private void Field(string label, ref string value)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(110), GUILayout.Height(32));
        value = GUILayout.TextField(value, 32);
        GUILayout.EndHorizontal();
    }

    // Keep the existing dimension strings so room validation and placement stay unchanged.
    private void DimensionSlider(string label, ref string value, float min, float max, float step)
    {
        if (!Dimension(value, out float current)) current = min;
        current = Mathf.Clamp(current, min, max);
        GUILayout.Label(label + ": " + current.ToString("0.00", CultureInfo.InvariantCulture) + " m");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-", GUILayout.Width(48))) current -= step;
        current = GUILayout.HorizontalSlider(Mathf.Clamp(current, min, max), min, max,
            GUILayout.ExpandWidth(true));
        if (GUILayout.Button("+", GUILayout.Width(48))) current += step;
        GUILayout.EndHorizontal();
        current = Mathf.Clamp(Mathf.Round(current / step) * step, min, max);
        value = current.ToString("0.00", CultureInfo.InvariantCulture);
        GUILayout.Space(10);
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
        GUILayout.Label("Room Planner 3D", titleStyle);
        GUILayout.Label("DESKTOP  /  INTERIOR DESIGN");
        GUILayout.Label(string.Format(CultureInfo.InvariantCulture, "{0:0.00} m²  |  {1} objects", width * length, objects.Count));
        if (GUILayout.Button("Top-down view", !firstPerson && !overview ? primaryStyle : menuSkin.button))
        {
            if (firstPerson) ReturnToPlanner();
            overview = false;
            UpdateWallVisibility();
        }
        if (GUILayout.Button("3D overview", overview ? primaryStyle : menuSkin.button))
        {
            if (firstPerson) ReturnToPlanner();
            overview = true;
            UpdateWallVisibility();
        }
        if (!firstPerson && GUILayout.Button("First-person walkthrough")) ToggleView();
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
        Section("01  /  ROOM DIMENSIONS");
        DimensionSlider("Width (X)", ref roomWidth, 1f, 10f, 0.1f);
        DimensionSlider("Length (Z)", ref roomLength, 1f, 10f, 0.1f);
        DimensionSlider("Height (Y)", ref roomHeight, 2f, 5f, 0.1f);
        if (GUILayout.Button("Create / Update Room", primaryStyle)) ApplyRoom();
        bool gridVisible = GUILayout.Toggle(showGrid, "Show planning grid");
        if (gridVisible != showGrid)
        {
            showGrid = gridVisible;
            UpdateWallVisibility();
        }
        bool visible = GUILayout.Toggle(showWalls, "Show walls in top-down view");
        if (visible != showWalls)
        {
            showWalls = visible;
            UpdateWallVisibility();
        }
        GUILayout.Space(20);
        Section("02  /  ROOM APPEARANCE");
        if (GUILayout.Button(appearanceOpen ? "Hide floor and wall colours" : "Change floor and wall colours"))
            appearanceOpen = !appearanceOpen;
        if (appearanceOpen)
        {
            GUILayout.Label("Floor finish: " + FloorNames[floorChoice]);
            int nextFloor = FinishButtons(FloorNames, floorStyles, floorChoice);
            GUILayout.Label("Wall colour: " + WallNames[wallChoice]);
            int nextWall = FinishButtons(WallNames, wallStyles, wallChoice);
            if (nextFloor != floorChoice || nextWall != wallChoice)
            {
                floorChoice = nextFloor;
                wallChoice = nextWall;
                ApplyAppearance();
            }
            if (GUILayout.Button("Restore original room colours"))
            {
                floorChoice = 1;
                wallChoice = 1;
                SetFinishColour(floorMaterial, new Color(.72f,.57f,.40f));
                SetFinishColour(wallMaterial, new Color(.94f,.91f,.85f));
                for (int i = 0; i < woodMaterials.Length; i++)
                    SetFinishColour(woodMaterials[i], new Color(.72f + i*.025f, .56f + i*.022f, .39f + i*.02f));
            }
        }
        GUILayout.Space(20);
        Section("03  /  FURNITURE");
        int furnitureChoice = GUILayout.SelectionGrid(selectedFurniture, FurnitureNames, 3, GUILayout.Height(130));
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
        DimensionSlider("Width (X)", ref objectWidth, 0.1f, 3f, 0.05f);
        DimensionSlider("Depth (Z)", ref objectDepth, 0.1f, 3f, 0.05f);
        DimensionSlider("Height (Y)", ref objectHeight, 0.1f, 3f, 0.05f);
        GameObject model = GetSelectedModel();
        bool canAdd = selectedFurniture == 0 || model != null;
        bool previousEnabled = GUI.enabled;
        GUI.enabled = previousEnabled && canAdd;
        if (GUILayout.Button("Add " + FurnitureNames[selectedFurniture], primaryStyle)) AddObject(model);
        GUI.enabled = previousEnabled;
        if (!canAdd)
        {
            GUILayout.Label("Assign the " + FurnitureNames[selectedFurniture] + " Model slot in the Inspector.");
        }
        GUILayout.Space(20);
        GUILayout.Label(message);
        GUILayout.Space(20);
        Section("04  /  ARRANGE FURNITURE");
        bool snap = GUILayout.Toggle(snapToGrid, "Snap to Grid (10 cm)");
        if (snap != snapToGrid)
        {
            snapToGrid = snap;

            // Toggling changes future placement; it does not rearrange the whole room.
        }
        GUILayout.Label(snapToGrid ? "Drag furniture in top-down view or use sliders. Release to snap." : "Drag furniture in top-down view or use sliders. Snapping is off.");
        for (int i = 0; i < objects.Count; i++)
            if (GUILayout.Button((selected == i ? "> " : "") + objects[i].name,
                selected == i ? primaryStyle : menuSkin.button)) selected = i;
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
            GUILayout.Label("Furniture colour");
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 4; col++)
                {
                    int index = row * 4 + col;
                    if (GUILayout.Button(ColourNames[index], colourStyles[index], GUILayout.ExpandWidth(true)))
                        Recolour(item, FurnitureColours[index]);
                }
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Restore Original Colour")) Recolour(item, null);
            if (GUILayout.Button("Delete Selected Object", dangerStyle))
            {
                Recolour(item, null);
                Material material = item.GetComponent<Renderer>().sharedMaterial;
                objects.RemoveAt(selected);
                item.SetActive(false);
                Destroy(item);
                materials.Remove(material);
                Destroy(material);
                selected = objects.Count - 1;
            }
        }
        GUILayout.Space(20);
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

}
