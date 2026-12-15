using UnityEngine;

namespace SporeSlop.Player
{
    // Per-rig presentation only. The visual root is at the soles. Gameplay owns the capsule.
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class PlyukhAppearance : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer skin;
        [SerializeField, Range(0.8f, 1.25f)] float stature = 1f;
        [SerializeField, Range(0f, 1f)] float leftForearm, rightForearm, girth, gillFan;

        void Awake() => Apply(stature, leftForearm, rightForearm, girth, gillFan);

#if UNITY_EDITOR
        // Preview Inspector changes during Play Mode, on the main thread.
        bool _preview;
        void OnValidate() => _preview = true;
        void Update()
        {
            if (!_preview)
                return;
            _preview = false;
            Apply(stature, leftForearm, rightForearm, girth, gillFan);
        }
#endif

        public void Apply(float height, float left, float right, float body, float gills)
        {
            stature = Mathf.Clamp(height, 0.8f, 1.25f);
            transform.localScale = Vector3.one * stature;
            leftForearm = SetShape("ForearmL", left);
            rightForearm = SetShape("ForearmR", right);
            girth = SetShape("Girth", body);
            gillFan = SetShape("GillFan", gills);
        }

        float SetShape(string shape, float amount)
        {
            int index = skin.sharedMesh.GetBlendShapeIndex(shape);
            float value = Mathf.Clamp01(amount);
            if (index >= 0)
                skin.SetBlendShapeWeight(index, value * 100f);
            return value;
        }
    }
}
