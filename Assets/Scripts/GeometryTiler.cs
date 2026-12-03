using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GeometryTiler : MonoBehaviour
{
    [Header("Source")]
    public Mesh sourceMesh;

    [Header("Geometry Tiling")]
    [Min(1)] public int tilesX = 10;
    [Min(1)] public int tilesZ = 10;
    public Vector3 tileSpacing = new Vector3(1, 0, 1);

    [Header("Positioning")]
    public Vector3 tileOffset = Vector3.zero;
    public bool centerGeometry = true;

    [Header("Material Tiling")]
    public Vector2 materialTiling = Vector2.one;

    [Header("Options")]
    public bool generateOnStart = true;

    [Header("Collision")]
    public bool fitBoxCollider = true;
    [Min(0.001f)] public float minimumColliderThickness = 0.025f;
    private Mesh generatedMesh;

    void Start()
    {
        if (generateOnStart) Generate();
        // An Editor-baked floor can have an intentionally fitted collision box.
        // Re-fitting it here would overwrite the serialized box with the model's
        // bounds and lift the collision surface above the player on Play.
        else if (GetComponent<Collider>() == null) RefreshCollisionBounds();
    }

    [ContextMenu("Regenerate Mesh")]
    public void Generate()
    {
        if (sourceMesh == null)
        {
            Debug.LogWarning("GeometryTiler: Source mesh is missing.");
            return;
        }

        if (!sourceMesh.isReadable)
        {
            Debug.LogError("GeometryTiler: Source mesh must have Read/Write enabled.");
            return;
        }

        int count = tilesX * tilesZ;
        CombineInstance[] instances = new CombineInstance[count];

        Vector3 centerOffset = Vector3.zero;

        if (centerGeometry)
        {
            centerOffset = new Vector3(
                -(tilesX - 1) * tileSpacing.x * 0.5f,
                0,
                -(tilesZ - 1) * tileSpacing.z * 0.5f
            );

            // Account for the source mesh's own center.
            centerOffset -= sourceMesh.bounds.center;
        }

        int index = 0;

        for (int x = 0; x < tilesX; x++)
        {
            for (int z = 0; z < tilesZ; z++)
            {
                Vector3 position = new Vector3(
                    x * tileSpacing.x,
                    0,
                    z * tileSpacing.z
                );

                position += centerOffset + tileOffset;

                instances[index] = new CombineInstance
                {
                    mesh = sourceMesh,
                    transform = Matrix4x4.Translate(position)
                };

                index++;
            }
        }

        Mesh newMesh = new Mesh();
        newMesh.name = "Generated Tiled Mesh";

        newMesh.indexFormat =
            UnityEngine.Rendering.IndexFormat.UInt32;

        newMesh.CombineMeshes(instances, true, true);

        Vector2[] uvs = newMesh.uv;

        for (int i = 0; i < uvs.Length; i++)
        {
            uvs[i] = Vector2.Scale(uvs[i], materialTiling);
        }

        newMesh.uv = uvs;
        newMesh.RecalculateBounds();

        MeshFilter filter = GetComponent<MeshFilter>();

        Mesh oldMesh = generatedMesh;
        generatedMesh = newMesh;

        filter.sharedMesh = generatedMesh;

        if (oldMesh != null)
        {
            if (Application.isPlaying)
                Destroy(oldMesh);
            else
                DestroyImmediate(oldMesh);
        }

        RefreshCollisionBounds();
    }

    [ContextMenu("Refresh Collision Bounds")]
    public void RefreshCollisionBounds()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null) return;
        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider != null)
        {
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = mesh;
        }
        if (!fitBoxCollider) return;
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null && meshCollider == null) box = gameObject.AddComponent<BoxCollider>();
        if (box == null) return;
        Bounds bounds = mesh.bounds;
        box.center = bounds.center;
        box.size = Vector3.Max(bounds.size, Vector3.one * minimumColliderThickness);
    }

    void OnDestroy()
    {
        if (generatedMesh == null)
            return;

        if (Application.isPlaying)
            Destroy(generatedMesh);
        else
            DestroyImmediate(generatedMesh);
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(GeometryTiler))]
public class GeometryTilerEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(10);

        GeometryTiler tiler = (GeometryTiler)target;

        if (GUILayout.Button("Regenerate Mesh + Collision", GUILayout.Height(35)))
        {
            tiler.Generate();

            UnityEditor.EditorUtility.SetDirty(tiler);
            UnityEditor.EditorUtility.SetDirty(tiler.GetComponent<Collider>());
        }
        if (GUILayout.Button("Refresh Collision Bounds"))
        {
            tiler.RefreshCollisionBounds();
            UnityEditor.EditorUtility.SetDirty(tiler.GetComponent<Collider>());
        }
    }
}
#endif
