using UnityEngine;

namespace SporeSlop.Player
{
    // All motion is additive on the displayed skeleton. Foot targets, root motion
    // and the live controller stay with LocomotionBalance and PlayerMovement.
    public sealed partial class PlyukhGait
    {
        float _hatchTime, _nestTarget, _bow, _side;
        Vector3 _nestPoint;
        bool _hatching;
        float _curl, _stretch, _shake, _inspect, _showArms, _openGills, _nod;

        internal void WatchNest(Vector3 point, float weight)
        {
            _nestTarget = weight;
            _nestPoint = point;
        }

        internal void HatchAt(float time, int mark)
        {
            _hatching = true;
            _hatchTime = time;
            _side = mark % 2 == 0 ? -1 : 1;
            _skin.GetComponent<CreatureBlink>()?.WakeAt(time + .07f);
        }

        static float Rise(float t, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        Vector3 HatchPose(float free, float speed, ref Vector2 gaze)
        {
            _curl = _stretch = _shake = _inspect = _showArms = _openGills = _nod = 0f;
            _bow = Mathf.MoveTowards(_bow, _nestTarget, Time.deltaTime * 4f);
            if (!_hatching && _bow <= 0f) return Vector3.zero;
            float weight = free * (1f - Rise(speed, .12f, 1.65f));
            if (!_hatching)
            {
                var toNest = transform.InverseTransformDirection(_nestPoint - _head.position);
                float turn = Mathf.Atan2(toNest.x, Mathf.Max(.65f, toNest.z)) * Mathf.Rad2Deg;
                _curl = _bow * weight;
                gaze = Vector2.Lerp(gaze, new Vector2(Mathf.Clamp(turn, -32, 32), 27), _curl);
                return new Vector3(0, -.125f, .046f) * _curl;
            }

            float t = Time.time - _hatchTime;
            if (t > 2.45f || speed > 1.65f || free < .05f)
            {
                _hatching = false;
                return Vector3.zero;
            }
            // Uncoil, catch the weight, shake off the shell, notice the new body.
            _curl = weight * (1f - Rise(t, -.055f, .19f) + .47f * Rise(t, .26f, .43f) * (1 - Rise(t, .43f, .75f)));
            _stretch = weight * Rise(t, -.03f, .21f) * (1 - Rise(t, .21f, .63f));
            _shake = weight * _side * Mathf.Sin((t - .47f) * 23f) * Rise(t, .47f, .63f) * (1 - Rise(t, .65f, 1.1f));
            _inspect = weight * Rise(t, .97f, 1.3f) * (1 - Rise(t, 1.86f, 2.45f));
            _showArms = _body.Arms > 0 || Mathf.Abs(_body.SizeDelta.x) > .01f ? _inspect : 0;
            _openGills = Mathf.Max(_stretch, _inspect * _body.Gills);
            bool feet = _body.Fins > 0 || _body.Belly > 0 || Mathf.Abs(_body.SizeDelta.y) > .01f;
            _nod = _inspect * (feet ? 19 : 6);
            float glance = _side * Mathf.Lerp(-19f, 22f, Rise(t, 1.41f, 1.66f));
            gaze = Vector2.Lerp(gaze, new Vector2(glance, feet ? 29f : _showArms > 0 ? 17f : -3f), _inspect);
            return new Vector3(_side * .035f * _inspect, -.21f * _curl + .04f * _stretch - .035f * _inspect,
                .055f * _curl - .026f * _stretch);
        }

        void FinishHatch()
        {
            float pitch = 23f * _curl - 15f * _stretch + _nod;
            float reach = 33f * _curl + 24f * _stretch + 52f * _showArms;
            float lift = 49f * _stretch + 13f * _inspect;
            Rotate(_spine, .46f * pitch, 7f * _shake, 0);
            Rotate(_chest, .54f * pitch, 5f * _shake, 5f * _shake);
            Rotate(_leftArm, -reach, 0, -lift);
            Rotate(_rightArm, -reach, 0, lift);
            Rotate(_leftForearm, -23f * _curl - 21f * _showArms, 0, 0);
            Rotate(_rightForearm, -23f * _curl - 17f * _showArms, 0, 0);
            Rotate(_head, 14f * _curl - 9f * _stretch, -22f * _shake, 13f * _shake + 8f * _side * _inspect);
        }
    }
}
