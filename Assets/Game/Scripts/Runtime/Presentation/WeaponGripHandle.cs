using UnityEngine;

namespace SoloLeveling.Combat
{
    // The selection root is at the palm, so Scene tools rotate around the grip.
    [SelectionBase, DisallowMultipleComponent]
    public sealed class WeaponGripHandle : MonoBehaviour
    {
        [HideInInspector] public WeaponVisualData profile;
        [HideInInspector] public WeaponLoadoutData loadout;
        [HideInInspector] public Transform characterModel;
        [HideInInspector] public Transform geometry;
        [HideInInspector] public Transform bladeBase, bladeTip;
        [HideInInspector] public TrailRenderer trail;

        public static WeaponGripHandle Create(WeaponVisualData data, Transform hand, Transform characterModel, Material trailMaterial, string meshName, WeaponLoadoutData loadout = null, bool withTrail = true)
        {
            var socket = new GameObject(data.name + " socket").AddComponent<WeaponGripHandle>();
            socket.transform.SetParent(hand, false);
            socket.profile = data; socket.loadout = loadout; socket.characterModel = characterModel;
            socket.geometry = new GameObject("Geometry").transform; socket.geometry.SetParent(socket.transform, false);
            var model = Instantiate(data.model, socket.geometry, false);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!string.IsNullOrEmpty(meshName) && !renderer.name.Contains(meshName)) { renderer.enabled = false; continue; }
                if (!data.materialOverride) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = data.materialOverride;
                renderer.sharedMaterials = materials;
            }
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
            }
            socket.bladeBase = new GameObject("Blade Base").transform; socket.bladeBase.SetParent(socket.transform, false);
            socket.bladeTip = new GameObject("Blade Tip").transform; socket.bladeTip.SetParent(socket.transform, false);
            socket.ReloadFromProfile();
            if (withTrail)
            {
                var trail = socket.bladeTip.gameObject.AddComponent<TrailRenderer>();
                trail.time = .13f; trail.startWidth = .1f; trail.endWidth = 0; trail.minVertexDistance = .06f;
                trail.sharedMaterial = trailMaterial; trail.startColor = new Color(.45f, .8f, 1, .75f); trail.endColor = new Color(.45f, .8f, 1, 0); trail.emitting = false;
                socket.trail = trail;
            }
            return socket;
        }

        public void ReloadFromProfile()
        {
            float inverseBoneScale = 1 / Mathf.Abs(transform.parent.lossyScale.x);
            float units = Mathf.Abs(characterModel.lossyScale.x) * profile.scaleMultiplier;
            transform.localScale = Vector3.one * inverseBoneScale;
            transform.localPosition = profile.gripOffset * inverseBoneScale;
            transform.localRotation = Quaternion.Euler(profile.gripEulerAngles);
            geometry.localRotation = Quaternion.identity;
            geometry.localScale = Vector3.one * units;
            geometry.localPosition = -profile.gripPoint * units;
            bladeBase.localPosition = (profile.damageBasePoint - profile.gripPoint) * units;
            bladeTip.localPosition = (profile.tipPoint - profile.gripPoint) * units;
        }

        public bool TryReadGrip(out Vector3 offset, out Vector3 euler, out float scale, out string error)
        {
            offset = euler = Vector3.zero; scale = 1; error = null;
            if (!profile || !characterModel || !geometry || !transform.parent)
            { error = "У оружия нет ссылки на профиль или кисть."; return false; }
            var worldScale = transform.lossyScale;
            var geometryScale = geometry.lossyScale;
            if (worldScale.x <= 0 || worldScale.y <= 0 || worldScale.z <= 0 ||
                Mathf.Abs(worldScale.y / worldScale.x - 1) > .002f || Mathf.Abs(worldScale.z / worldScale.x - 1) > .002f ||
                geometryScale.x <= 0 || geometryScale.y <= 0 || geometryScale.z <= 0 ||
                Mathf.Abs(geometryScale.y / geometryScale.x - 1) > .002f || Mathf.Abs(geometryScale.z / geometryScale.x - 1) > .002f)
            { error = "Размер нужно менять равномерно: тяни за центр Scale gizmo, чтобы X/Y/Z менялись одинаково."; return false; }
            // Fold any movement of the Geometry group into the same saved grip.
            var point = transform.parent.InverseTransformPoint(geometry.TransformPoint(profile.gripPoint));
            var parentScale = transform.parent.lossyScale;
            offset = Vector3.Scale(point, new Vector3(Mathf.Abs(parentScale.x), Mathf.Abs(parentScale.y), Mathf.Abs(parentScale.z)));
            euler = (Quaternion.Inverse(transform.parent.rotation) * geometry.rotation).eulerAngles;
            scale = Mathf.Abs(geometry.lossyScale.x / characterModel.lossyScale.x);
            return true;
        }
    }
}
