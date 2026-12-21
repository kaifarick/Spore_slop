using UnityEngine;

namespace SporeSlop.Player
{
    // One impulse per visible change. The settled gait is sampled independently
    // from the displayed body, including on a late join or after getting up.
    [System.Serializable]
    sealed class PlyukhMutationPose
    {
        [SerializeField, Range(0f, 0.15f)] float swallowDepth = 0.082f;
        [SerializeField, Range(0.3f, 1.4f)] float inspectSeconds = 0.84f;
        [SerializeField, Range(0f, 1.25f)] float gaitWeight = 1f;

        GrowthPart _part;
        float _start, _duration, _free;
        public float Inertia { get; private set; }
        public float Pitch { get; private set; }
        public float Roll { get; private set; }
        public float Twist { get; private set; }
        public float Head { get; private set; }
        public float Spread { get; private set; }
        public float Elbow { get; private set; }
        public float Reach { get; private set; }
        public float CheckHeel { get; private set; }
        public float Swing { get; private set; }
        public float Width { get; private set; }
        public float Lift { get; private set; }
        public float Flare { get; private set; }

        public void Begin(GrowthPart part, float seconds)
        {
            _part = part;
            _start = Time.time;
            _duration = Mathf.Max(0.05f, seconds);
        }

        public void Cancel()
        {
            _part = GrowthPart.None;
            _free = Inertia = 0f;
        }

        // Durations are relative to the authored growth time, independent of frame rate.
        static float Pulse(float t, float start, float peak, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(peak, end, t));

        public Vector3 Prepare(PlyukhAppearance body, float freedom, float support, float swing,
            float stride, float effort, ref Vector2 gaze)
        {
            if (freedom <= 0f)
                Cancel();
            _free = Mathf.Min(freedom, _free + 7f * Time.deltaTime);
            float weight = _free * gaitWeight;
            float arms = body.Arms * weight;
            float fan = body.Gills * weight;
            float belly = body.Belly * weight;
            float fins = body.Fins * weight;
            float shell = body.Plates * weight;
            float load = swing * swing * stride;
            float side = support * stride;

            // Counterbalance the belly, brace under the plates, run high on the fins.
            // Only the unloaded ankle takes a wider or higher path.
            Width = 0.045f * belly + 0.023f * shell - 0.018f * fins;
            Lift = 0.066f * fins + 0.018f * belly;
            float sink = (0.044f + 0.02f * load) * belly + 0.034f * shell + 0.012f * arms;
            float spring = 0.024f * fins * Mathf.Abs(side);
            var offset = new Vector3((0.045f * belly - 0.021f * shell) * side,
                -sink + spring, 0.027f * belly - 0.022f * shell);
            Pitch = -10f * belly + 10f * shell + 7f * stride * fins + 3f * arms - 4f * fan;
            Roll = (6f * belly - 3f * shell + 2f * fan) * side;
            Twist = (5f * arms - 6f * shell + 3f * fins) * swing * stride;
            Head = -5f * fan + 3f * shell + 3f * load * belly;
            Spread = 11f * arms + 6f * belly + 4f * shell;
            Elbow = 9f * arms;
            Swing = 12f * arms * side - 6f * fins * swing * stride;
            Flare = 0.32f * fan * load;
            // The stride still travels the same ground distance. Change the unloaded
            // foot arc and counter-swing without accelerating the contact phase.
            var size = body.SizeDelta * weight;
            // Give short legs a quick outward flick without driving the free foot
            // below the ground. Keep narrow elbows clear of the belly.
            float shortLegs = Mathf.Max(0, -size.y);
            float shortArms = Mathf.Max(0, -size.x);
            Width += Mathf.Max(-.014f, .115f * size.w) + .065f * shortLegs;
            Lift += .24f * Mathf.Max(0, size.y) + .09f * shortLegs;
            offset.y += .10f * shortLegs * load;
            Roll += (14f * size.z - 7f * size.w) * side;
            Head += 14f * size.z * (load - .35f);
            Swing += 38f * size.x * side;
            Elbow += 18f * Mathf.Max(0, size.x) + 35f * shortArms;
            Twist -= 12f * size.w * swing * stride;
            offset.y -= .052f * size.w;
            Reach = CheckHeel = Inertia = 0f;
            if (_part == GrowthPart.None)
                return offset;

            float age = Time.time - _start;
            float t = age / _duration;
            float after = (age - _duration) / inspectSeconds;
            if (after >= 1f)
            {
                _part = GrowthPart.None;
                return offset;
            }

            // Swallow, recoil through the shoulders, then investigate the new weight.
            float tuck = _free * Pulse(t, 0f, 0.22f, 0.49f);
            float kick = _free * Pulse(t, 0.21f, 0.52f, 0.86f);
            float settle = _free * Pulse(t, 0.51f, 0.8f, 1.21f);
            float check = _free * Mathf.SmoothStep(0f, 1f, (t - 0.58f) / 0.46f) *
                Mathf.SmoothStep(1f, 0f, (after - 0.33f) / 0.67f) * (1f - 0.6f * stride);
            float energy = Mathf.Lerp(1f, 0.55f, effort);
            offset.y -= swallowDepth * energy * (tuck - 0.22f * kick + 0.39f * settle);
            Inertia = 0.46f * kick + 0.22f * settle;
            Pitch += energy * (14f * tuck - 12f * kick + 4f * settle);
            Head += 12f * tuck - 17f * kick;
            Spread += 18f * kick;
            Vector2 target = Vector2.zero;
            switch (_part)
            {
                case GrowthPart.ShortArms:
                    Elbow += 48f * kick;
                    Reach += 32f * check;
                    Pitch += 12f * check;
                    target = new Vector2(-14f, 30f);
                    break;
                case GrowthPart.ShortLegs:
                    offset.y -= .035f * kick;
                    offset.x += .048f * settle;
                    Roll += 16f * (kick - settle);
                    Pitch += 15f * check;
                    target = new Vector2(-12f, 36f);
                    break;
                case GrowthPart.SmallHead:
                    Head -= 15f * settle;
                    Twist += 15f * check * Mathf.Sin(9f * after);
                    target = new Vector2(-28f * Mathf.Cos(9f * after), 6f);
                    break;
                case GrowthPart.Slim:
                    Spread -= 14f * kick;
                    Elbow += 30f * check;
                    Twist -= 22f * check;
                    target = new Vector2(18f, 24f);
                    break;
                case GrowthPart.LongArms:
                    Swing += 20f * (kick - settle);
                    Spread += 24f * check;
                    Elbow += 35f * check;
                    target = new Vector2(26f, 27f);
                    break;
                case GrowthPart.LongLegs:
                    offset.y -= .06f * settle;
                    CheckHeel = check * (1f - Mathf.Clamp01(stride * 4f));
                    offset.x -= .055f * CheckHeel;
                    target = new Vector2(16f, 36f);
                    break;
                case GrowthPart.LargeHead:
                    Head += 21f * (settle - kick);
                    Roll += 14f * check * Mathf.Sin(7f * after);
                    target = new Vector2(26f * Mathf.Cos(7f * after), -6f);
                    break;
                case GrowthPart.Broad:
                    Spread += 33f * check;
                    Twist += 16f * check;
                    Pitch -= 9f * settle;
                    target = new Vector2(-23f, 25f);
                    break;
                case GrowthPart.Arms:
                    // Lift the forearms, following one palm then the other.
                    Elbow += 27f * kick + 64f * check;
                    Reach = 17f * check;
                    Spread += 13f * settle - 4f * check;
                    Swing += 12f * (kick - settle);
                    target = new Vector2(Mathf.Lerp(-26f, 26f, (after - 0.02f) / 0.32f), 23f);
                    break;
                case GrowthPart.Gills:
                    Flare = Mathf.Max(kick, settle);
                    Roll += 11f * (kick - settle);
                    Head -= 9f * check;
                    target = new Vector2(-24f, -9f);
                    break;
                case GrowthPart.Belly:
                    offset.y -= 0.052f * settle * energy;
                    Pitch += 13f * check - 6f * kick;
                    Head += 8f * check;
                    Spread += 12f * check;
                    target = new Vector2(0f, 34f);
                    break;
                case GrowthPart.Fins:
                    offset.x += 0.052f * (kick - settle);
                    Roll += 12f * (kick - settle);
                    Twist += 16f * check;
                    // Stand on the left leg and roll the right heel over its toes.
                    CheckHeel = check * (1f - Mathf.Clamp01(stride * 4f)) * (1f - effort);
                    offset.x -= 0.066f * CheckHeel;
                    target = new Vector2(37f, 30f);
                    break;
                case GrowthPart.Plates:
                    float lockIn = Mathf.Sin(8f * Mathf.PI * t) * (kick + settle);
                    Pitch += 14f * settle + 3f * lockIn;
                    Twist -= 25f * check;
                    Spread += 12f * settle;
                    target = new Vector2(-42f, 1f);
                    break;
            }
            gaze = Vector2.Lerp(gaze, target, check);
            return offset;
        }
    }
}
