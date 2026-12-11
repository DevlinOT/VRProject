using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

public partial class RoomPlannerStarter
{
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

    private void UpdateWallVisibility()
    {
        foreach (Renderer wall in walls)
            wall.enabled = firstPerson || (!overview && showWalls) || (overview && (wall.transform.position.x < -width / 2 || wall.transform.position.z > length / 2));
        if (ceiling != null) ceiling.enabled = firstPerson;
        if (floorGrid != null) floorGrid.SetActive(showGrid && !firstPerson && !overview);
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

        overview = false;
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
        EndFurnitureDrag();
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
        if (firstPerson || overview) EndFurnitureDrag();
        if (overview)
        {
            Vector3 target = new Vector3(0, height * .35f, 0);
            viewCamera.transform.rotation = Quaternion.Euler(38, -40, 0);
            viewCamera.transform.position = target - viewCamera.transform.forward * 40f;
            float radius = new Vector3(width + .2f, height * 2f, length + .2f).magnitude * .5f + .3f;
            viewCamera.orthographicSize = radius / Mathf.Min(1f, aspect);
            UpdateSelectionOutline();
            return;
        }
        viewCamera.transform.position = new Vector3(0, height + 50, 0);
        viewCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
        viewCamera.orthographicSize = Mathf.Max(length / 2 + 0.5f, (width / 2 + 0.5f) / aspect);
        UpdateFurnitureDrag();
        UpdateSelectionOutline();
    }

}
