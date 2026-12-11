using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

public partial class RoomPlannerStarter
{
    private void Recolour(GameObject item, Color? colour)
    {
        Material replacement = null;
        if (colour.HasValue && !furniturePalette.TryGetValue(colour.Value, out replacement))
        {
            Shader shader = Shader.Find(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
                ? "Standard" : "Universal Render Pipeline/Lit");
            if (shader == null) replacement = MakeMaterial(colour.Value);
            else
            {
                replacement = new Material(shader);
                if (replacement.HasProperty("_BaseColor")) replacement.SetColor("_BaseColor", colour.Value);
                if (replacement.HasProperty("_Color")) replacement.SetColor("_Color", colour.Value);
                if (replacement.HasProperty("_Smoothness")) replacement.SetFloat("_Smoothness", 0.2f);
                materials.Add(replacement);
            }
            furniturePalette.Add(colour.Value, replacement);
        }
        foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled) continue;
            if (!originalFurnitureMaterials.TryGetValue(renderer, out Material[] originals))
            {
                if (!colour.HasValue) continue;
                originals = renderer.sharedMaterials;
                originalFurnitureMaterials.Add(renderer, originals);
            }
            if (!colour.HasValue)
            {
                renderer.sharedMaterials = originals;
                originalFurnitureMaterials.Remove(renderer);
                continue;
            }
            Material[] slots = new Material[originals.Length];
            for (int i = 0; i < slots.Length; i++) slots[i] = originals[i] == null ? null : replacement;
            renderer.sharedMaterials = slots;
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
        message = label + " added at the centre. Drag in top-down view or use the sliders.";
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

}
