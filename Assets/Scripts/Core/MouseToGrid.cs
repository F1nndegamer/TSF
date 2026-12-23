using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class MouseToGrid : MonoBehaviour
{
    private Camera cam;
    private GridLayout grid;

    public Tilemap mouseDisplayMap; // overlay map
    public Tile OverlayTile;

    private Vector3Int lastTile = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
    public bool ShowMouse;
    public static MouseToGrid Instance;

    public bool RelativeMovement = true;
    public float mouseSens;
    private Vector2 mouseAcc;
    public bool prevRelativeMode;
    void Awake()
    {
        Instance = this;
    }
    void Start()
    {
        if (cam == null) cam = Camera.main;
        if (grid == null) grid = FindAnyObjectByType<Grid>();
        prevRelativeMode = RelativeMovement;
        ApplyCursorState();
    }

    void Update()
    {
        if (RelativeMovement != prevRelativeMode)
        {
            mouseAcc = Vector2.zero;
            ClearTile();
            prevRelativeMode = RelativeMovement;
        }
        ApplyCursorState();
        if (RelativeMovement)
            UpdateRelativeMovement();
        else
            UpdateAbsoluteMovement();
    }
    void ApplyCursorState()
    {
        if (UIManager.instance.HasOpenPanel())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        Cursor.lockState = RelativeMovement ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = RelativeMovement ? false : ShowMouse;
    }
    void UpdateAbsoluteMovement()
    {

        if (EventSystem.current.IsPointerOverGameObject())
        {
            ClearTile();
            return;
        }
        if (Mouse.current == null)
            return;
        Vector2 screemPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = ScreenToTilemapWorld(screemPos);
        Vector3Int cell = grid.WorldToCell(worldPos);

        SetTile(cell);
    }
    void UpdateRelativeMovement()
    {
        if (EventSystem.current.IsPointerOverGameObject())
            return;
        if (Mouse.current == null || mouseSens <= 0f)
            return;

        if (lastTile.x == int.MinValue)
            lastTile = grid.WorldToCell(ScreenToTilemapWorld(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)));

        mouseAcc += Mouse.current.delta.ReadValue();
        Vector3Int movement = Vector3Int.zero;

        while (Mathf.Abs(mouseAcc.x) >= mouseSens)
        {
            int direction = mouseAcc.x > 0 ? 1 : -1;
            movement.x += direction;
            mouseAcc.x -= direction * mouseSens;
        }
        while (Mathf.Abs(mouseAcc.y) >= mouseSens)
        {
            int direction = mouseAcc.y > 0 ? 1 : -1;
            movement.y += direction;
            mouseAcc.y -= direction * mouseSens;
        }
        if (movement != Vector3Int.zero)
        {
            Vector3Int nextCell = ClampCameraBounds(lastTile + movement);
            SetTile(nextCell);
        }
    }
    private Vector3 ScreenToTilemapWorld(Vector2 screenPos)
    {
        if (mouseDisplayMap == null)
            return Vector3.zero;
        float planeZ = mouseDisplayMap.transform.position.z;
        Ray ray = cam.ScreenPointToRay(screenPos);
        Plane tilePlane = new Plane(Vector3.forward, new Vector3(0f, 0f, planeZ));

        if (tilePlane.Raycast(ray, out float enter))
            return ray.GetPoint(enter);

        float zDist = Mathf.Abs(cam.transform.position.z - planeZ);
        return cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, zDist));
    }
    private void SetTile(Vector3Int cell)
    {
        if (cell == lastTile || mouseDisplayMap == null)
            return;

        if (lastTile.x != int.MinValue)
            mouseDisplayMap.SetTile(lastTile, null);

        lastTile = cell;
        mouseDisplayMap.SetTile(lastTile, OverlayTile);
        GameManager.MousePosition = lastTile;
    }
    private void ClearTile()
    {
        if (lastTile.x == int.MinValue)
            return;
        mouseDisplayMap?.SetTile(lastTile, null);
        lastTile = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
    }
    Vector3Int ClampCameraBounds(Vector3Int cell)
    {
        Vector3 bottomLeft = cam.ScreenToWorldPoint(new Vector2(0, 0));
        Vector3 topRight = cam.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));

        Vector3Int minCell = grid.WorldToCell(bottomLeft);
        Vector3Int maxCell = grid.WorldToCell(topRight);

        if (minCell.x > maxCell.x) (minCell.x, maxCell.x) = (maxCell.x, minCell.x);
        if (minCell.y > maxCell.y) (minCell.y, maxCell.y) = (maxCell.y, minCell.y);

        cell.x = Mathf.Clamp(cell.x, minCell.x, maxCell.x);
        cell.y = Mathf.Clamp(cell.y, minCell.y, maxCell.y);
        return cell;
    }
    private void OnValidate()
    {
        Cursor.visible = ShowMouse;
    }
    public void ChangeCursor(bool force, bool on = true)
    {
        if (force)
            Cursor.visible = on;
        else
            Cursor.visible = ShowMouse;
    }

    void OnDisable()
    {
        ClearTile();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = ShowMouse;
    }
}