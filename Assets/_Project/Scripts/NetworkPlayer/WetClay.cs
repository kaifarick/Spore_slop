using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // A flat strip and its sloping outlet share grip and a single visible mesh.
    // No second ground collider, trigger bookkeeping or per-player surface state.
    [DisallowMultipleComponent]
    public sealed class WetClay : MonoBehaviour
    {
        [SerializeField] PhysicsMaterial sliding;
        [SerializeField, Range(.1f, 1f)] float traction = .24f;
        [SerializeField, Range(.1f, 1f)] float rollingResistance = .28f;
        [SerializeField, Range(.1f, 1f)] float propDrag = .46f;
        [SerializeField, Range(.1f, 1.4f)] float overrun = 1.05f;

        // Near and far z at half-metre intervals along local x.
        static readonly Vector2[] Banks = {
            new(-.07f,.06f), new(-.57f,.66f), new(-.76f,1.02f), new(-.81f,1.25f),
            new(-.72f,1.19f), new(-.94f,.94f), new(-.86f,.77f), new(-.91f,.92f),
            new(-.72f,.81f), new(-.88f,.7f), new(-.92f,.73f), new(-.84f,.65f),
            new(-1.04f,.81f), new(-1.09f,.76f), new(-.9f,.99f), new(-.95f,.84f),
            new(-.67f,.54f), new(-.18f,.18f), new(-.02f,.02f)
        };

        public static float Length => (Banks.Length - 1) * .5f;

        public static Vector2 Section(float x)
        {
            float u = Mathf.Clamp(x, 0f, Length) * 2f;
            int i = Mathf.Min((int)u, Banks.Length - 2);
            return Vector2.Lerp(Banks[i], Banks[i + 1], u - i);
        }

        public float Coverage(Vector3 contact)
        {
            return Coverage(contact, 0f);
        }

        internal float Coverage(Vector3 contact, float descent)
        {
            if (!isActiveAndEnabled) return 0;
            var p = transform.InverseTransformPoint(contact);
            float margin = 0;
            if (p.x > 0 && p.x < Length && p.y >= -.14f && p.y <= .14f + descent)
            {
                var banks = Section(p.x);
                margin = Mathf.Min(Mathf.Min(p.z - banks.x, banks.y - p.z), Mathf.Min(p.x, Length - p.x));
            }
            if (contact.z > ClearingSlope.Start && contact.z < ClearingSlope.End)
            {
                var banks = ClearingSlope.Section(contact.z);
                float inside = Mathf.Min(contact.x - banks.x, banks.y - contact.x);
                if (inside > 0)
                {
                    float lift = contact.y - ClearingSlope.Height(contact.x, contact.z);
                    if (lift >= -.14f && lift <= .14f + descent)
                        margin = Mathf.Max(margin, inside);
                }
            }
            return Mathf.SmoothStep(0f, 1f, margin / .22f);
        }

        internal float Slip(Vector3 sole, float stagger) =>
            Coverage(sole) * (1f - traction) * Mathf.Lerp(.55f, 1f, Mathf.InverseLerp(.35f, 1f, stagger));
        internal float Resistance(Vector3 contact) => Mathf.Lerp(1f, rollingResistance, Coverage(contact));
        internal float Overrun(Vector3 hooves) => overrun * Coverage(hooves);
        internal PhysicsMaterial Sliding => sliding;
        internal float PropDrag => propDrag;
    }
}
