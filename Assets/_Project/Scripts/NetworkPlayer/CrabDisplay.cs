using UnityEngine;
using Phase = SporeSlop.NetworkPlay.CollectorCrab.Activity;

namespace SporeSlop.NetworkPlay
{
    public sealed class CrabDisplay : MonoBehaviour
    {
        [SerializeField] Transform torso;
        [SerializeField] Transform[] claws, eyes, legs;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip clicks;
        public Vector3 Crown => torso.TransformPoint(0, .47f, 0);
        float _glanceUntil, _protectUntil, _stride;
        float _turnSpeed, _eyeYaw, _eyeSpeed;
        Vector3 _otherSound;

        public void Glance(Vector3 point, bool protect)
        {
            _otherSound = point;
            _glanceUntil = Time.time + .4f;
            if (protect) _protectUntil = Time.time + .5f;
        }

        public void Reply(bool empty)
        {
            voice.pitch = empty ? .78f : 1;
            voice.PlayOneShot(clicks);
        }

        void Face(Phase phase, Vector3 direction)
        {
            direction.y = 0;
            bool tracking = phase is Phase.Watch or Phase.Beg or Phase.Flee;
            bool held = phase is Phase.Held or Phase.Flight;
            float heading = transform.eulerAngles.y;
            float angle = direction.sqrMagnitude > .025f
                ? Mathf.DeltaAngle(heading, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg) : 0f;
            // Near a half-turn, small changes behind the crab should not flip its turn direction.
            if (Mathf.Abs(angle) > 160f && Mathf.Abs(_turnSpeed) > 30f)
                angle = Mathf.Sign(_turnSpeed) * 160f;
            float limit = held ? 540f : tracking ? 215f : 170f;
            float desired = Mathf.Clamp(angle * (held ? 15f : 8f), -limit, limit);
            float dt = Mathf.Min(.05f, Time.deltaTime);
            _turnSpeed = Mathf.MoveTowards(_turnSpeed, desired, (held ? 5200f : 1350f) * dt);
            transform.rotation = Quaternion.Euler(0, heading + _turnSpeed * dt, 0);
            _eyeYaw = Mathf.SmoothDamp(_eyeYaw, Mathf.Clamp(angle, -45f, 45f), ref _eyeSpeed, .09f, 360f);
        }

        public void Show(Phase phase, Vector3 at, Vector3 focus, float t, float fraction, bool carrying, bool moving)
        {
            transform.position = at;
            Face(phase, focus - at);

            bool slow = phase is Phase.Roam or Phase.Beg;
            if (moving) _stride += Time.deltaTime * (slow ? 16 : 28);
            float step = moving ? Mathf.Sin(_stride) : 0;
            float beat = Mathf.Sin(fraction * Mathf.PI);
            float click = phase == Phase.Listen ? Mathf.Max(0, Mathf.Sin(t * 34f)) : 0;
            float look = phase == Phase.Puzzled ? Mathf.Sin(t * 10) : 0;
            float blend = Mathf.SmoothStep(0, 1, fraction);
            float lift = phase == Phase.Lift ? blend : phase == Phase.Lower ? 1 - blend : carrying ? 1 : 0;
            float sift = phase == Phase.Sift ? beat * (.5f + .5f * Mathf.Sin(t * 13)) : 0;
            float dip = phase == Phase.Pinch ? blend : phase == Phase.Lift ? 1 - blend : sift * .51f;
            float guard = carrying ? Mathf.Clamp01((_protectUntil - Time.time) * 5) : 0;
            float shy = phase == Phase.Flee ? beat : guard;
            float beg = phase == Phase.Beg ? beat : 0;
            float alert = phase == Phase.Eat ? beat * (.65f + .35f * Mathf.Cos(t * 18f)) : 0;
            float curious = phase == Phase.Watch ? beat : beg;
            float tuck = phase == Phase.Flight ? 1f : phase == Phase.Held ? .6f + .24f * Mathf.Sin(t * 9f) : 0;
            float wobble = phase == Phase.Held ? Mathf.Sin(t * 7) * .32f : 0;

            torso.localPosition = Vector3.up * (.27f + .033f * Mathf.Abs(step) +
                .013f * Mathf.Sin(t * 4) + click * .05f - .105f * dip - .08f * shy +
                .02f * curious + .04f * alert);
            torso.localRotation = Quaternion.Euler(dip * 14 - 14 * shy - 15 * alert - curious * 10,
                look * 32, step * 5 + look * 14 + curious * 9 + wobble * 15);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float fiddle = phase == Phase.Home ? Mathf.Max(0, Mathf.Sin(t * 2.4f + side) - .65f) : 0;
                float ask = beg * (.65f + .35f * Mathf.Sin(15 * t) * side);
                float cover = carrying ? 0 : shy;
                claws[i].localPosition = new Vector3(side * (.42f - .17f * dip - .13f * lift - .24f * cover - .09f * ask),
                    .02f + lift * .39f + .12f * click + fiddle * .26f + look * side * .09f +
                    .26f * cover + ask * .25f + alert * .18f,
                    .17f + .2f * dip - .17f * lift + .15f * cover + ask * .13f);
                claws[i].localRotation = Quaternion.Euler(-22 * lift, side * 13,
                    side * (18 - 24 * click + 36 * dip - 27 * lift + 35 * cover - 45 * ask - 29 * alert));
                float yaw = _eyeYaw;
                if (i == 1 && Time.time < _glanceUntil)
                    yaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, _otherSound - at, Vector3.up), -65, 65);
                eyes[i].localRotation = Quaternion.Euler(12 * dip + 24 * shy - curious * 18,
                    yaw + look * 40, side * (8 + 5 * look + 27 * shy - alert * 9));
            }
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler((i % 2 == 0 ? 1 : -1) * (32 * step + tuck * 45), 0, 0);
        }
    }
}
