using UnityEngine;

namespace SoloLeveling.Combat
{
    // The editable badge is authored in the enemy prefab and enabled only for
    // empowered residents. No runtime UI hierarchy or per-frame scene search.
    [DefaultExecutionOrder(110)]
    public sealed class BrainrotEmpoweredBillboard : MonoBehaviour
    {
        Camera view;
        void OnEnable()
        {
            view = Camera.main;
            if (!view)
            {
                var rig = Object.FindFirstObjectByType<CameraController>();
                if (rig) view = rig.GetComponent<Camera>();
            }
        }
        void LateUpdate() { if (view) transform.rotation = view.transform.rotation; }
    }
}
