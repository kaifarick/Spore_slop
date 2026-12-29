using UnityEngine;

namespace SporeSlop.Player
{
    // Each listener hears the displayed rig. No extra commands or gameplay randomness.
    [DisallowMultipleComponent, RequireComponent(typeof(PlyukhGait))]
    public sealed class PlyukhSound : MonoBehaviour
    {
        [SerializeField] AudioSource voice, feet, body;
        [SerializeField] AudioClip[] inhales, exhales, pantIn, pantOut, snuffles, startles, grunts, steps;
        [SerializeField] AudioClip landing, bump, wall, prop, stumble;
        [SerializeField] AudioClip growArms, growGills, growBelly, growFins, growPlates;
        [SerializeField, Range(0f, 1f)] float growthVolume = 0.53f;
        [SerializeField, Range(0f, 1f)] float quietBreath = 0.083f;
        [SerializeField, Range(0f, 1f)] float pantVolume = 0.29f;
        [SerializeField, Range(0f, 1f)] float stepVolume = 0.36f;
        [SerializeField, Range(0f, 1f)] float impactVolume = 0.56f;
        [SerializeField, Range(0f, 1f)] float callVolume = 0.44f;

        System.Random _random;
        PlyukhAppearance _appearance;
        int _lastStep = -1;
        bool _atEdge, _alert, _falling;
        float _phase = -1f, _nextStep, _nextHit, _nextCall, _nextSniff, _voiceUntil;

        void Awake()
        {
            _appearance = GetComponent<PlyukhAppearance>();
            _random = new System.Random(GetInstanceID());
            _nextSniff = Time.time + 4f + (float)_random.NextDouble() * 4f;
        }

        void OnEnable() => _appearance.GrowthStarted += React;

        void OnDisable()
        {
            _appearance.GrowthStarted -= React;
            Silence();
        }

        void React(GrowthPart part, float seconds)
        {
            if (part == GrowthPart.None)
            {
                Silence();
                return;
            }
            AudioClip clip = part switch
            {
                GrowthPart.LongArms or GrowthPart.ShortArms => growArms,
                GrowthPart.LongLegs or GrowthPart.ShortLegs => growFins,
                GrowthPart.LargeHead or GrowthPart.SmallHead => growGills,
                GrowthPart.Broad or GrowthPart.Slim => growPlates,
                GrowthPart.Arms => growArms,
                GrowthPart.Gills => growGills,
                GrowthPart.Belly => growBelly,
                GrowthPart.Fins => growFins,
                GrowthPart.Plates => growPlates,
                _ => null
            };
            if (clip == null || Time.time < _nextHit)
                return;
            // Same spatial source as impacts. A new blow can cut the sound short.
            if (Time.time >= _nextCall)
                Stop(voice);
            float tone = part switch
            {
                GrowthPart.LongArms => .86f, GrowthPart.LongLegs => 1.12f,
                GrowthPart.LargeHead => .78f, GrowthPart.Broad => .82f,
                GrowthPart.ShortArms => 1.18f, GrowthPart.ShortLegs => .83f,
                GrowthPart.SmallHead => 1.23f, GrowthPart.Slim => 1.14f, _ => 1f
            };
            Play(body, clip, growthVolume, tone * Mathf.Clamp(0.65f / seconds, 0.8f, 1.2f));
            _voiceUntil = Mathf.Max(_voiceUntil, Time.time + clip.length / body.pitch);
        }

        internal void MutationPulse(bool sneeze)
        {
            if (!isActiveAndEnabled) return;
            if (sneeze)
            {
                if (!voice || snuffles == null || snuffles.Length == 0) return;
                var clip = Pick(snuffles);
                Play(voice, clip, callVolume, .88f);
                _voiceUntil = Time.time + clip.length / voice.pitch;
            }
            else if (body && growFins)
                Play(body, growFins, growthVolume, 1.35f);
        }

        internal void ShellCue(AudioClip clip, float gain, float pitch)
        {
            if (isActiveAndEnabled && body && clip && Time.time >= _nextHit)
                Play(body, clip, gain, pitch);
        }

        internal void FirstBreath(bool local)
        {
            if (!isActiveAndEnabled || voice == null || snuffles == null || snuffles.Length == 0)
                return;
            var clip = _appearance.Belly > 0 ? Pick(exhales) : Pick(snuffles);
            float pitch = 1.16f - .15f * _appearance.Belly + .1f * _appearance.Gills - .27f * _appearance.SizeDelta.z;
            Play(voice, clip, callVolume * (local ? 1f : .42f), pitch);
            _voiceUntil = Time.time + clip.length / voice.pitch;
            _nextSniff = _voiceUntil + 2f;
        }

        internal void Silence()
        {
            _phase = -1f;
            _atEdge = _alert = _falling = false;
            _voiceUntil = _nextHit = _nextStep = _nextCall = 0f;
            Stop(voice);
            Stop(feet);
            Stop(body);
        }

        static void Stop(AudioSource source)
        {
            if (source == null || source.clip == null)
                return;
            source.Stop();
            source.clip = null;
        }

        AudioClip Pick(AudioClip[] clips) => clips[_random.Next(clips.Length)];

        void Play(AudioSource source, AudioClip clip, float gain, float pitch = 1f)
        {
            float scale = Mathf.Clamp(transform.localScale.y, 0.8f, 1.25f);
            float variation = 0.95f + 0.1f * (float)_random.NextDouble();
            source.pitch = pitch * variation / Mathf.Sqrt(scale);
            source.volume = gain;
            source.clip = clip;
            source.Play();
        }

        internal void Impact(ImpactKind kind, float strength)
        {
            if (!isActiveAndEnabled || Time.time < _nextHit)
                return;
            if (kind == ImpactKind.Startle)
            {
                Call(true, strength);
                return;
            }
            _nextHit = Time.time + 0.22f;
            _nextStep = Time.time + 0.15f;
            AudioClip hit = kind switch
            {
                ImpactKind.Wall => wall,
                ImpactKind.Prop => prop,
                ImpactKind.Stumble or ImpactKind.Toss => stumble,
                _ => bump
            };
            Play(body, hit, impactVolume * Mathf.Lerp(0.42f, 1f, strength));
            if (kind is ImpactKind.Stumble or ImpactKind.Prop or ImpactKind.Toss)
                Call(true, strength);
            else if (strength > 0.24f)
                Call(false, strength);
        }

        void Call(bool startled, float strength)
        {
            if (Time.time < _nextCall)
                return;
            _nextCall = Time.time + (startled ? 1.35f : 0.68f);
            _voiceUntil = Time.time + (startled ? 0.62f : 0.44f);
            Play(voice, Pick(startled ? startles : grunts), callVolume * Mathf.Lerp(0.55f, 1f, strength));
        }

        internal void Air(float seconds, float fallSpeed)
        {
            if (!isActiveAndEnabled)
                return;
            _phase = -1f;
            if (!_falling && seconds > 0.35f && fallSpeed > 9f)
            {
                _falling = true;
                Call(true, 1f);
            }
        }

        internal void Land(float strength)
        {
            if (!isActiveAndEnabled)
                return;
            _falling = false;
            if (strength < 0.12f)
                return;
            Play(feet, landing, impactVolume * Mathf.Lerp(0.36f, 0.94f, strength));
        }

        internal void Ground(float speed, int step, float edge, PlyukhIdle idle)
        {
            if (!isActiveAndEnabled)
                return;
            if (!_atEdge && edge > 0.44f)
            {
                _atEdge = true;
                Call(true, 0.66f);
            }
            if (edge < 0.1f)
                _atEdge = false;

            if (step != 0 && Time.time >= _nextStep)
            {
                _lastStep = (_lastStep + 1 + _random.Next(steps.Length - 1)) % steps.Length;
                float pace = Mathf.Clamp01(speed / 7f);
                float weight = 0.2f * _appearance.Belly + 0.12f * _appearance.Plates - 0.16f * _appearance.Fins;
                Play(feet, steps[_lastStep], stepVolume * Mathf.Lerp(0.38f, 1f, pace) * (1f + weight),
                    1f + step * 0.035f + 0.09f * pace - 0.7f * weight);
            }
            Breathe(idle);
        }

        void Breathe(PlyukhIdle idle)
        {
            // Follow chest phase even during an interruption. Never replay a missed breath.
            float phase = idle.Phase;
            bool inhale = _phase >= 0f && phase < _phase;
            bool exhale = _phase >= 0f && _phase < 0.39f && phase >= 0.39f;
            _phase = phase;
            bool curious = idle.Alert > 0.15f && !_alert;
            _alert = idle.Alert > 0.15f;
            if (Time.time < _voiceUntil || idle.LungWeight < 0.18f)
                return;
            if ((curious || (inhale && Time.time > _nextSniff)) && idle.Effort < 0.24f)
            {
                _nextSniff = Time.time + 8f + 6f * (float)_random.NextDouble();
                _voiceUntil = Time.time + 0.62f;
                Play(voice, Pick(snuffles), quietBreath * (curious ? 2.2f : 1.65f));
                return;
            }
            if (!inhale && !exhale)
                return;
            bool fast = idle.Effort > 0.19f;
            AudioClip clip = inhale ? Pick(fast ? pantIn : inhales) : Pick(fast ? pantOut : exhales);
            float gain = Mathf.Lerp(quietBreath, pantVolume, idle.Effort) * idle.LungWeight;
            gain *= 1f + _appearance.Gills * (inhale ? 0.55f : 0.24f);
            Play(voice, clip, inhale ? gain * 0.78f : gain, fast ? 0.84f + 0.2f * idle.Effort : 1f);
        }
    }
}
