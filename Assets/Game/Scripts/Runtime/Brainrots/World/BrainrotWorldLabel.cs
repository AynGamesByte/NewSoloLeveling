using UnityEngine;

namespace SoloLeveling.Brainrots
{
    public sealed class BrainrotWorldLabel : MonoBehaviour
    {
        public TextMesh text;
        [Min(1)] public float maximumDistance = 12;
        Transform view;
        Renderer lettering;
        void Start()
        {
            if (Camera.main) view = Camera.main.transform;
            lettering = text ? text.GetComponent<Renderer>() : null;
        }
        void LateUpdate()
        {
            if (!view) return;
            bool visible = (view.position - transform.position).sqrMagnitude <= maximumDistance * maximumDistance;
            if (lettering && lettering.enabled != visible) lettering.enabled = visible;
            if (visible) transform.rotation = view.rotation;
        }
    }
}
