using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

public partial class RoomPlannerStarter
{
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

    private void UpdateSelectionOutline()
    {
        bool visible = !firstPerson && selected >= 0 && selected < objects.Count;
        if (!visible)
        {
            if (selectionOutline != null) selectionOutline.enabled = false;
            return;
        }
        if (selectionOutline == null)
        {
            GameObject outline = new GameObject("Furniture Selection Outline");
            outline.transform.SetParent(generated, false);
            selectionOutline = outline.AddComponent<LineRenderer>();
            selectionOutline.sharedMaterial = MakeMaterial(new Color(.12f, .75f, 1f));
            selectionOutline.startColor = Color.white;
            selectionOutline.endColor = Color.white;
            selectionOutline.useWorldSpace = true;
            selectionOutline.loop = true;
            selectionOutline.positionCount = 4;
            selectionOutline.numCornerVertices = 3;
            selectionOutline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            selectionOutline.receiveShadows = false;
        }
        Transform item = objects[selected].transform;
        // The parent cube defines the fitted furniture dimensions.
        float x = Mathf.Abs(item.lossyScale.x) * .5f + .045f;
        float z = Mathf.Abs(item.lossyScale.z) * .5f + .045f;
        Vector3 centre = item.position;
        centre.y += Mathf.Abs(item.lossyScale.y) * .5f + .035f;
        Vector3 right = item.right * x;
        Vector3 forward = item.forward * z;
        selectionOutline.SetPosition(0, centre - right - forward);
        selectionOutline.SetPosition(1, centre - right + forward);
        selectionOutline.SetPosition(2, centre + right + forward);
        selectionOutline.SetPosition(3, centre + right - forward);
        selectionOutline.startWidth = selectionOutline.endWidth =
            Mathf.Clamp(viewCamera.orthographicSize * .009f, .018f, .065f);
        selectionOutline.enabled = true;
    }

    private void EndFurnitureDrag()
    {
        if (draggedItem != null) FinishPlacement(draggedItem);
        draggedItem = null;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) EndFurnitureDrag();
    }

    private void UpdateFurnitureDrag()
    {
        if (firstPerson || overview || !viewCamera.enabled || !Application.isFocused)
        {
            EndFurnitureDrag();
            return;
        }
        Vector3 mouse = Input.mousePosition;
        bool inside = viewCamera.pixelRect.Contains(new Vector2(mouse.x, mouse.y));
        Ray ray = viewCamera.ScreenPointToRay(mouse);
        Plane floor = new Plane(Vector3.up, Vector3.zero);
        if (Input.GetMouseButtonDown(0) && inside)
        {
            // Pick the nearest furniture bounding box, ignoring room colliders.
            float nearest = float.PositiveInfinity;
            int picked = -1;
            for (int i = 0; i < objects.Count; i++)
            {
                GameObject item = objects[i];
                if (item == null || !item.activeInHierarchy) continue;
                BoxCollider box = item.GetComponent<BoxCollider>();
                if (box != null && box.Raycast(ray, out RaycastHit hit, 1000f) && hit.distance < nearest)
                {
                    nearest = hit.distance;
                    picked = i;
                }
            }
            if (picked >= 0 && floor.Raycast(ray, out float distance))
            {
                selected = picked;
                draggedItem = objects[picked];
                dragOffset = draggedItem.transform.position - ray.GetPoint(distance);
                dragOffset.y = 0;
            }
        }
        if (draggedItem == null) return;
        if (!Input.GetMouseButton(0))
        {
            EndFurnitureDrag();
            return;
        }
        if (!inside) return; // Freeze over the sidebar, but still detect release.
        if (floor.Raycast(ray, out float dragDistance))
        {
            Vector3 position = ray.GetPoint(dragDistance) + dragOffset;
            position.y = draggedItem.transform.position.y;
            draggedItem.transform.position = position;
            ClampToRoom(draggedItem);
        }
    }

}
