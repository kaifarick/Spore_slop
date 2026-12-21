using UnityEngine;

namespace SporeSlop.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class CreatureBlink : MonoBehaviour
    {
        SkinnedMeshRenderer _skin;
        int _index;
        float _delay;

        internal void BindSkin()
        {
            _skin = GetComponent<SkinnedMeshRenderer>();
            _index = _skin.sharedMesh == null ? -1 : _skin.sharedMesh.GetBlendShapeIndex("Blink");
        }

        void OnEnable()
        {
            BindSkin();
            // Stagger players without advancing the simulation's random sequence.
            _delay = 0.8f + Mathf.Repeat(GetInstanceID() * 0.013f, 2.4f);
        }

        void LateUpdate()
        {
            if (_index < 0)
                return;
            _delay -= Time.deltaTime;
            if (_delay > 0f)
                return;
            float t = -_delay;
            float closed = t < 0.07f ? t / 0.07f : 1f - (t - 0.07f) / 0.13f;
            _skin.SetBlendShapeWeight(_index, Mathf.SmoothStep(0f, 100f, closed));
            if (t >= 0.2f)
                _delay = 2.6f + Mathf.Repeat(Time.time * 1.73f, 2.1f);
        }

        void OnDisable()
        {
            if (_skin != null && _index >= 0)
                _skin.SetBlendShapeWeight(_index, 0f);
        }
    }
}
