using UnityEngine;

namespace ChildPOV
{
    /// <summary>Shows one of the project's own meshes (from Resources/Meshes) on this object, in edit mode too.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    public class ProceduralMesh : MonoBehaviour
    {
        [Tooltip("Name of the file in Assets/ChildPOV/Resources/Meshes (without .txt).")]
        public string meshName;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf) mf.sharedMesh = MeshLib.Get(meshName);
        }
    }
}
