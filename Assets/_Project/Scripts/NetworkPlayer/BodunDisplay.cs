using UnityEngine;
using Phase = SporeSlop.NetworkPlay.Bodun.Activity;

namespace SporeSlop.NetworkPlay
{
    // Visuals only. Peers sample the same phase clock as the host.
    public sealed class BodunDisplay : MonoBehaviour
    {
        [SerializeField] Transform trunk, head, tuft, grit, ripple;
        [SerializeField] Transform[] legs, ears;
        [SerializeField] AudioSource hooves, bell;
        [SerializeField] AudioClip scuff, strike;
        float _stride, _nod, _crouch, _lift;
        int _scrape;
        bool _posed;

        internal void Ring()
        {
            _scrape = -1;
            bell.PlayOneShot(bell.clip);
        }

        internal void Reply(bool contact)
        {
            hooves.pitch = contact ? .73f : .89f;
            hooves.PlayOneShot(contact ? strike : scuff, contact ? .92f : .65f);
        }

        internal void Show(Phase phase, Vector3 at, Vector3 direction, float age, float t, float skid)
        {
            bool running = phase == Phase.Rush;
            bool walking = phase is Phase.Amble or Phase.Return;
            bool warning = phase == Phase.Warn;
            float dt = Time.deltaTime;
            var facing = Quaternion.LookRotation(direction);
            transform.position = at;
            transform.rotation = _posed && !running
                ? Quaternion.RotateTowards(transform.rotation, facing, 530f * dt) : facing;
            _posed = true;

            float beat = t * Mathf.PI * 6f;
            float heave = Mathf.Sin(t * Mathf.PI);
            float pulse = Mathf.Sin(Time.time * 2.8f);
            float lift = phase == Phase.Flinch ? .19f * heave : 0f;
            _stride += (running ? 21f : walking ? 9f : 0) * dt;
            float step = walking || running ? Mathf.Sin(_stride) : 0;
            float nod = phase switch
            {
                Phase.Graze => 27f + 6f * Mathf.Sin(age * 5.4f),
                Phase.Warn => Mathf.Lerp(-13f, 30f, Mathf.InverseLerp(.12f, .74f, t)) + 5f * Mathf.Sin(beat),
                Phase.Rush => 25f,
                Phase.Butt => -22f * heave,
                Phase.Snort => -32f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 2.45f))
                    - 7f + 6f * Mathf.Sin(beat),
                Phase.Flinch => -24f,
                Phase.Miss => 33f * heave,
                _ => walking ? 6f : -7f
            };
            _nod = Mathf.Lerp(_nod, nod, 1f - Mathf.Exp(-dt * 19f));
            _crouch = Mathf.Lerp(_crouch, running || warning ? 1f : 0f, 1f - Mathf.Exp(-dt * 13f));
            _lift = Mathf.Lerp(_lift, lift, 1f - Mathf.Exp(-dt * 30f));
            float recoil = phase is Phase.Butt or Phase.Snort ? heave : 0;
            trunk.localPosition = new Vector3(0, .66f + pulse * .012f - .09f * _crouch +
                Mathf.Abs(step) * (running ? .087f : .038f) + _lift,
                .12f * skid - .12f * recoil - (warning ? .11f * t : 0f));
            trunk.localRotation = Quaternion.Euler(6f * _crouch - recoil * 8f - 12f * skid,
                12f * skid, step * 3f + 9f * skid * Mathf.Sin(age * 19f));
            head.localRotation = Quaternion.Euler(_nod, phase == Phase.Snort ? 16f * Mathf.Sin(beat) * heave : 0, -step * 4f);
            tuft.localRotation = Quaternion.Euler(-22f * _crouch, Mathf.Sin(Time.time * 5.2f) * 28f, 0);
            for (int i = 0; i < ears.Length; i++)
                ears[i].localRotation = Quaternion.Euler(15f * step, (i == 0 ? 1 : -1) * 46f * _crouch,
                    (i == 0 ? -1 : 1) * (8f * pulse + 14f * recoil));

            float scrape = warning ? Mathf.Max(0, Mathf.Sin(beat)) : 0;
            for (int i = 0; i < legs.Length; ++i)
            {
                float swing = (i == 0 || i == 3 ? 1 : -1) * step;
                float rake = i == 0 && warning ? Mathf.Sin(beat - 1f) : 0;
                legs[i].localPosition = new Vector3((i % 2 == 0 ? -1 : 1) * (.265f + .115f * skid),
                    .39f + Mathf.Max(0, swing) * .12f + _lift + (i == 0 ? scrape * .11f : 0f),
                    (i < 2 ? .35f : -.36f) + .13f * rake + (i < 2 ? .17f : -.09f) * skid);
                legs[i].localRotation = Quaternion.Euler(swing * (running ? 41f : 24f) - rake * 20f - 23f * skid, 0, 0);
            }
            int stroke = Mathf.Min(2, (int)(3f * t));
            if (warning && stroke != _scrape)
            {
                _scrape = stroke;
                hooves.pitch = .86f + _scrape * .09f;
                hooves.PlayOneShot(scuff, .48f);
            }
            float spray = warning ? scrape : running ? Mathf.Abs(step) : 0;
            grit.localPosition = new Vector3(warning ? -.26f : 0, .03f, warning ? .25f : -.55f);
            grit.localScale = Vector3.one * spray;
            ripple.localScale = Vector3.one * (warning ? 1f + .07f * Mathf.Sin(beat) : 0f);
        }
    }
}
