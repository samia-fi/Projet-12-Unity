
using UnityEngine;

public class AutoMeshColliders : MonoBehaviour
{
    [ContextMenu("Generate Mesh Colliders")]
    public void GenerateColliders()
    {
        MeshFilter[] meshes = GetComponentsInChildren<MeshFilter>(true);

        int added = 0;
        int skipped = 0;

        foreach (MeshFilter meshFilter in meshes)
        {
            if (meshFilter.sharedMesh == null)
                continue;

            if (meshFilter.GetComponent<Collider>() != null)
            {
                skipped++;
                continue;
            }

            MeshCollider meshCollider =
                meshFilter.gameObject.AddComponent<MeshCollider>();

            meshCollider.sharedMesh = meshFilter.sharedMesh;
            meshCollider.convex = false;
            meshCollider.isTrigger = false;

            added++;
        }

        Debug.Log("Colliders ajoutés : " + added);
        Debug.Log("Objets déjà équipés : " + skipped);
    }
}
