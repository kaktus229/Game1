using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class SelectController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private GameObject selectionCubePrefab;

    [Header("Слои")]
    [SerializeField] private LayerMask groundMask = 1 << 6;
    [SerializeField] private LayerMask playerMask = 1 << 7;

    [Header("Выделение")]
    [SerializeField] private float rayDistance = 2000f;
    [SerializeField] private float selectionSearchHeight = 12f;
    [SerializeField] private float minimumSelectionSize = 0.5f;
    [SerializeField] private float clickSelectionThresholdPixels = 8f;
    [SerializeField] private float selectionThickness = 0.04f;
    [SerializeField] private Color selectionColor = new Color(0.15f, 0.75f, 1f, 0.22f);

    private readonly List<SelectableUnit> selectedUnits = new List<SelectableUnit>();
    private Vector3 selectionStart;
    private Vector3 selectionEnd;
    private Vector2 selectionMouseStart;
    private GameObject selectionVisual;
    private Material runtimeSelectionMaterial;
    private bool isSelecting;

    private void Awake()
    {
        if (sceneCamera == null)
        {
            sceneCamera = Camera.main;
        }
    }

    private void Update()
    {
        if (sceneCamera == null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            BeginSelection();
        }

        if (isSelecting && Input.GetMouseButton(0))
        {
            UpdateSelection();
        }

        if (isSelecting && Input.GetMouseButtonUp(0))
        {
            FinishSelection();
        }

        if (Input.GetMouseButtonDown(1))
        {
            IssueMoveCommand();
        }
    }

    private void BeginSelection()
    {
        ClearSelection();
        selectionMouseStart = Input.mousePosition;

        if (!TryGetGroundPoint(Input.mousePosition, out selectionStart))
        {
            isSelecting = false;
            return;
        }

        selectionEnd = selectionStart;
        isSelecting = true;
        CreateSelectionVisual();
        UpdateSelectionVisual();
    }

    private void UpdateSelection()
    {
        if (TryGetGroundPoint(Input.mousePosition, out Vector3 groundPoint))
        {
            selectionEnd = groundPoint;
            UpdateSelectionVisual();
        }
    }

    private void FinishSelection()
    {
        UpdateSelection();
        isSelecting = false;

        Vector2 mouseDelta = (Vector2)Input.mousePosition - selectionMouseStart;
        if (mouseDelta.sqrMagnitude <= clickSelectionThresholdPixels * clickSelectionThresholdPixels)
        {
            TrySelectSingleUnit();
            DestroySelectionVisual();
            return;
        }

        float width = Mathf.Max(Mathf.Abs(selectionEnd.x - selectionStart.x), minimumSelectionSize);
        float depth = Mathf.Max(Mathf.Abs(selectionEnd.z - selectionStart.z), minimumSelectionSize);
        Vector3 center = new Vector3(
            (selectionStart.x + selectionEnd.x) * 0.5f,
            selectionStart.y + selectionSearchHeight * 0.5f,
            (selectionStart.z + selectionEnd.z) * 0.5f);
        Vector3 halfExtents = new Vector3(width * 0.5f, selectionSearchHeight * 0.5f, depth * 0.5f);

        Collider[] hits = Physics.OverlapBox(
            center,
            halfExtents,
            Quaternion.identity,
            playerMask,
            QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            SelectableUnit unit = hit.GetComponentInParent<SelectableUnit>();
            if (unit != null && !selectedUnits.Contains(unit))
            {
                selectedUnits.Add(unit);
                unit.SetSelected(true);
            }
        }

        DestroySelectionVisual();
    }

    private void IssueMoveCommand()
    {
        if (selectedUnits.Count == 0 || !TryGetGroundPoint(Input.mousePosition, out Vector3 destination))
        {
            return;
        }

        foreach (SelectableUnit unit in selectedUnits)
        {
            if (unit != null)
            {
                unit.MoveTo(destination);
            }
        }
    }

    private bool TryGetGroundPoint(Vector3 screenPosition, out Vector3 point)
    {
        Ray ray = sceneCamera.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            point = hit.point;
            return true;
        }

        // Keep selection and move commands usable if a map collider or its layer is missing.
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
        if (groundPlane.Raycast(ray, out float distance) && distance <= rayDistance)
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = Vector3.zero;
        return false;
    }

    private bool TrySelectSingleUnit()
    {
        Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, rayDistance, playerMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        SelectableUnit unit = hit.collider.GetComponentInParent<SelectableUnit>();
        if (unit == null)
        {
            return false;
        }

        selectedUnits.Add(unit);
        unit.SetSelected(true);
        return true;
    }

    private void ClearSelection()
    {
        foreach (SelectableUnit unit in selectedUnits)
        {
            if (unit != null)
            {
                unit.SetSelected(false);
            }
        }

        selectedUnits.Clear();
    }

    private void CreateSelectionVisual()
    {
        DestroySelectionVisual();

        if (selectionCubePrefab != null)
        {
            selectionVisual = Instantiate(selectionCubePrefab);
            return;
        }

        selectionVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        selectionVisual.name = "SelectionCube (runtime)";
        Collider visualCollider = selectionVisual.GetComponent<Collider>();
        if (visualCollider != null)
        {
            Destroy(visualCollider);
        }

        MeshRenderer meshRenderer = selectionVisual.GetComponent<MeshRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Transparent");
        }

        if (meshRenderer != null && shader != null)
        {
            runtimeSelectionMaterial = new Material(shader);
            runtimeSelectionMaterial.SetColor("_BaseColor", selectionColor);
            runtimeSelectionMaterial.SetColor("_Color", selectionColor);

            if (runtimeSelectionMaterial.HasProperty("_Surface"))
            {
                runtimeSelectionMaterial.SetFloat("_Surface", 1f);
                runtimeSelectionMaterial.SetFloat("_Blend", 0f);
                runtimeSelectionMaterial.SetFloat("_ZWrite", 0f);
                runtimeSelectionMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                runtimeSelectionMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                runtimeSelectionMaterial.DisableKeyword("_SURFACE_TYPE_OPAQUE");
                runtimeSelectionMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            runtimeSelectionMaterial.SetOverrideTag("RenderType", "Transparent");
            runtimeSelectionMaterial.renderQueue = (int)RenderQueue.Transparent;
            meshRenderer.sharedMaterial = runtimeSelectionMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }

    private void UpdateSelectionVisual()
    {
        if (selectionVisual == null)
        {
            return;
        }

        float width = Mathf.Max(Mathf.Abs(selectionEnd.x - selectionStart.x), minimumSelectionSize);
        float depth = Mathf.Max(Mathf.Abs(selectionEnd.z - selectionStart.z), minimumSelectionSize);
        selectionVisual.transform.position = new Vector3(
            (selectionStart.x + selectionEnd.x) * 0.5f,
            selectionStart.y + selectionThickness * 0.5f,
            (selectionStart.z + selectionEnd.z) * 0.5f);
        selectionVisual.transform.localScale = new Vector3(width, selectionThickness, depth);
    }

    private void DestroySelectionVisual()
    {
        if (selectionVisual != null)
        {
            Destroy(selectionVisual);
            selectionVisual = null;
        }

        if (runtimeSelectionMaterial != null)
        {
            Destroy(runtimeSelectionMaterial);
            runtimeSelectionMaterial = null;
        }
    }

    private void OnDisable()
    {
        isSelecting = false;
        DestroySelectionVisual();
        ClearSelection();
    }

    private void OnDestroy()
    {
        if (runtimeSelectionMaterial != null)
        {
            Destroy(runtimeSelectionMaterial);
        }
    }
}
