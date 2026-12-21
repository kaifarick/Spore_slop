using UnityEngine;

namespace SporeSlop.Player
{
    // Sampled by PlyukhGait on the displayed rig. The four shapes are additive
    // to the creature's Girth and GillFan, which belong to PlyukhAppearance.
    [System.Serializable]
    sealed class PlyukhIdle
    {
        [SerializeField, Range(2f, 5f)] float breathSeconds = 3.2f;
        [SerializeField, Range(0f, 0.1f)] float hipShift = 0.068f;
        [SerializeField, Range(0f, 18f)] float heelLift = 13f;
        [SerializeField, Range(0f, 1f)] float gillMotion = 1f;
        [SerializeField, Range(0.65f, 1.8f)] float pantSeconds = 0.86f;
        [SerializeField, Range(0f, 45f)] float tiredBend = 35f;
        [SerializeField, Range(0f, 0.18f)] float tiredCrouch = 0.115f;

        SkinnedMeshRenderer _skin;
        int _inhale, _lower, _middle, _upper;
        float _phase, _timing, _side, _elapsed, _weight, _notice, _close, _heel;
        float _effort, _frequency, _lungWeight;
        float _fan, _flare;
        public float Fold { get; private set; }
        public float HeadDrop { get; private set; }
        public float Breath { get; private set; }
        public float Lean { get; private set; }
        public float Alert { get; private set; }
        public float Tilt { get; private set; }
        public float Retreat => _weight * _close;
        internal float Phase => _phase;
        internal float Effort => _effort;
        internal float LungWeight => _lungWeight;

        public void Bind(SkinnedMeshRenderer skin)
        {
            _skin = skin;
            Mesh mesh = skin.sharedMesh;
            _inhale = mesh.GetBlendShapeIndex("Inhale");
            _lower = mesh.GetBlendShapeIndex("GillLow");
            _middle = mesh.GetBlendShapeIndex("GillMid");
            _upper = mesh.GetBlendShapeIndex("GillHigh");
            // Stagger the party without advancing gameplay's random stream.
            _phase = Mathf.Repeat(skin.GetInstanceID() * 0.037f, 1f);
            _side = _phase < 0.5f ? -1f : 1f;
            _timing = Mathf.Lerp(0.91f, 1.09f, _phase);
            Clear();
        }

        public void Clear()
        {
            _elapsed = _weight = _heel = _close = 0f;
            _effort = _lungWeight = _fan = _flare = Fold = HeadDrop = 0f;
            _notice = 3f;
            Breath = Lean = Alert = Tilt = 0f;
            if (_skin != null)
                ApplyShapes();
        }

        // Ease in, hold briefly, ease out. A pause at the bottom separates breaths.
        static float Envelope(float t, float start, float peak, float release, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release, end, t));

        static float Lung(float phase) => Envelope(Mathf.Repeat(phase, 1f), 0f, 0.34f, 0.39f, 0.93f);

        public Vector3 Prepare(float rest, float exertion, bool noticed, Vector3 target, float fan, float flare)
        {
            float dt = Time.deltaTime;
            // Keep the same phase across the stop. Breathing trails the recovered reserve.
            float rate = exertion > _effort ? 6f : 1.65f;
            _effort = Mathf.Lerp(_effort, exertion, 1f - Mathf.Exp(-rate * dt));
            if (_effort < 0.005f && exertion == 0f)
                _effort = 0f;
            _frequency = _timing * Mathf.Lerp(1f / breathSeconds, 1f / pantSeconds, _effort);
            _phase = Mathf.Repeat(_phase + dt * _frequency, 1f);
            _notice += dt;
            if (rest <= 0f && _lungWeight <= 0f && _effort == 0f && _fan == 0f && _flare == 0f &&
                fan == 0f && flare == 0f)
                return Vector3.zero;
            _fan = fan;
            _flare = flare;
            _weight = Mathf.MoveTowards(_weight, rest, dt * (rest > _weight ? 3f : 10f));
            _lungWeight = Mathf.Max(_weight, 0.78f * _effort);
            if (_lungWeight <= 0f && fan == 0f && flare == 0f)
            {
                Clear();
                return Vector3.zero;
            }
            // Feet stay planted for the deepest breaths. Only the skin heaves in motion.
            float tired = Mathf.SmoothStep(0f, 1f, _effort);
            float relaxed = Mathf.InverseLerp(0.78f, 0.22f, tired);
            _elapsed = _weight > 0f ? _elapsed + dt * _timing * relaxed : 0f;
            if (noticed && _notice > 1.8f)
                _notice = 0f;
            float close = target.z > 0f ? Mathf.InverseLerp(2f, 1.05f, target.magnitude) : 0f;
            _close = Mathf.Lerp(_close, close, 1f - Mathf.Exp(-8f * dt));
            Alert = _weight * Envelope(_notice, 0f, 0.18f, 0.27f, 0.84f);
            float tip = Mathf.Clamp(target.x * 2f, -1f, 1f) * Envelope(_notice, 0.1f, 0.42f, 0.6f, 1.25f);
            Tilt = Mathf.Lerp(Tilt, tip * _weight, 1f - Mathf.Exp(-11f * dt));
            float inhale = Lung(_phase);
            Breath = _weight * inhale;
            float slump = tired * _weight * (1f - 0.37f * inhale);
            Fold = tiredBend * slump;
            HeadDrop = tiredBend * tired * _weight * (0.93f - 0.44f * Lung(_phase - 0.09f * _frequency));

            // Settle over one leg, cross onto the other, then stand square for a beat.
            // The unloaded heel rolls up once on each side and settles before the next transfer.
            float t = Mathf.Repeat(_elapsed, 6.55f);
            float first = Envelope(t, 0.55f, 1.37f, 2.45f, 3.4f);
            float second = Envelope(t, 2.45f, 3.4f, 4.12f, 5.2f);
            Lean = _weight * relaxed * _side * (first - second);
            _heel = Lean * heelLift * (Envelope(t, 1.08f, 1.46f, 1.63f, 2.23f)
                + Envelope(t, 3.07f, 3.50f, 3.62f, 4.05f));
            ApplyShapes();
            return new Vector3(hipShift * Lean,
                0.016f * Breath - 0.019f * Mathf.Abs(Lean) - tiredCrouch * slump,
                -0.035f * Retreat - 0.065f * slump);
        }

        void ApplyShapes()
        {
            if (_inhale >= 0)
                _skin.SetBlendShapeWeight(_inhale, 100f * _lungWeight * Lung(_phase));
            Gill(_upper, 0f);
            Gill(_middle, 0.065f);
            Gill(_lower, 0.13f);
        }

        void Gill(int index, float delay)
        {
            if (index < 0)
                return;
            float opening = Mathf.Lerp(0.43f, 0.96f, _effort) * Lung(_phase - (0.06f + delay) * _frequency);
            float flare = Envelope(_notice - delay, 0f, 0.13f, 0.22f, 0.74f);
            float breath = Mathf.Min(1f, (_lungWeight + 0.68f * _fan) * opening);
            float spread = Mathf.Max(_flare, Mathf.Lerp(breath, Mathf.Max(breath, _weight), flare));
            _skin.SetBlendShapeWeight(index, 100f * gillMotion * spread);
        }

        public bool RockFoot(AvatarIKGoal foot, float scale, float checkHeel, ref Vector3 position, ref Quaternion rotation)
        {
            float pitch = Mathf.Lerp(foot == AvatarIKGoal.LeftFoot ? _heel : -_heel,
                foot == AvatarIKGoal.RightFoot ? 24f : 0f, checkHeel);
            if (pitch <= 0f)
                return false;
            Vector3 toe = new Vector3(0f, -0.1f, 0.17f) * scale;
            Quaternion raised = rotation * Quaternion.Euler(pitch, 0f, 0f);
            position += rotation * toe - raised * toe;
            rotation = raised;
            return true;
        }
    }
}
