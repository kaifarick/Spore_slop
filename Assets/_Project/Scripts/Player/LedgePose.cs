using UnityEngine;

namespace SporeSlop.Player
{
    // One instance per visual rig. The host and the replicas use their own displayed positions.
    internal sealed class LedgePose
    {
        readonly Animator _rig;
        readonly LedgeRescue _rescue;
        readonly Transform _model, _hips, _neck, _leftHand, _rightHand, _leftFinger, _rightFinger;
        LedgePhase _previous;
        Vector3 _left, _right, _bodyOffset, _handOffset;
        float _swing, _pitch, _roll, _release;
        float _lookUp, _plantHands, _solvedHeight;
        int _poseFrame = -1;
        bool _lostSupport;

        internal bool Releasing => _release > 0f;
        internal bool GuidingFeet => Releasing && _previous == LedgePhase.Bracing && _release < 0.3f;

        internal LedgePose(Animator rig, LedgeRescue rescue)
        {
            _rig = rig;
            _model = rig.transform;
            _hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            _neck = rig.GetBoneTransform(HumanBodyBones.Neck);
            _leftHand = rig.GetBoneTransform(HumanBodyBones.LeftHand);
            _rightHand = rig.GetBoneTransform(HumanBodyBones.RightHand);
            _leftFinger = rig.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            _rightFinger = rig.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            _rescue = rescue;
        }

        internal void Reset()
        {
            _previous = LedgePhase.Free;
            _release = _swing = 0f;
            _poseFrame = -1;
        }

        internal bool Apply(bool grounded, bool holding)
        {
            var phase = _rescue.Phase;
            if (!_rescue.Busy)
            {
                if (!Releasing)
                {
                    if (_previous != LedgePhase.Bracing && _previous != LedgePhase.Straining &&
                        _previous != LedgePhase.Hanging)
                    {
                        if (_previous != LedgePhase.Free)
                            Reset();
                        return false;
                    }
                    _lostSupport = !grounded;
                }

                bool helper = _previous == LedgePhase.Bracing;
                _lostSupport |= !grounded;
                _release += Time.deltaTime;
                if (holding || (_lostSupport && grounded && _release > 0.18f) ||
                    _release >= (helper ? 0.42f : 0.24f))
                {
                    Reset();
                    return false;
                }
                Release(helper);
                return true;
            }

            _release = 0f;
            bool helperPose = phase == LedgePhase.Bracing || phase == LedgePhase.Helping;
            float pull = helperPose || phase == LedgePhase.Climbing ? _rescue.PullProgress : 0f;
            float grip = 1f - Ease((pull - 0.53f) / 0.32f);
            float lift = Ease((pull - 0.25f) / 0.42f);
            if (helperPose)
            {
                Support(phase, pull, lift);
                grip *= Ease(pull / 0.19f);
            }
            else
            {
                Dangle(phase, pull, grip, lift);
                if (phase == LedgePhase.Slipping)
                    grip *= Ease((_rescue.SlipProgress - 0.25f) / 0.38f);
                _plantHands = grip * (1f - lift);
                _solvedHeight = _model.position.y;
                _poseFrame = Time.frameCount;
            }

            Torso(_bodyOffset, _pitch, _roll);
            var hands = _rescue.Lip + Vector3.up * Mathf.Lerp(0.062f, 1.37f, lift);
            _handOffset = hands - _model.position;
            Vector3 width = _model.right * 0.21f;
            Aim(AvatarIKGoal.LeftHand, hands - width, grip);
            Aim(AvatarIKGoal.RightHand, hands + width, grip);
            _previous = phase;
            return true;
        }

        void Support(LedgePhase phase, float pull, float lift)
        {
            bool bracing = phase == LedgePhase.Bracing;
            float reach = Ease(pull / 0.22f);
            float load = reach * (1f - lift);
            float slide = bracing ? _rescue.BraceProgress : 0f;
            float tug = Arc(slide / 0.26f) + 0.7f * Arc((slide - 0.42f) / 0.26f);
            float rock = Arc((slide - 0.08f) / 0.29f) - Arc((slide - 0.48f) / 0.3f);
            float heave = Arc((pull - 0.36f) / 0.62f);
            _bodyOffset = Vector3.down * (0.42f * load + 0.14f * Arc(pull) + 0.055f * tug)
                + _model.right * (0.085f * rock) + _model.forward * (0.045f * tug - 0.08f * heave);
            _pitch = 71f * load - 24f * heave + 8f * tug;
            _roll = -10f * rock + 7f * heave;

            // The stance foot stays in world space while the other one catches up.
            if (_previous != LedgePhase.Bracing && _previous != LedgePhase.Helping)
            {
                _left = _rig.GetIKPosition(AvatarIKGoal.LeftFoot);
                _right = _rig.GetIKPosition(AvatarIKGoal.RightFoot);
            }
            Step(AvatarIKGoal.LeftFoot, ref _left, 1f, pull, slide, bracing);
            Step(AvatarIKGoal.RightFoot, ref _right, -1f, pull, slide, bracing);
        }

        void Step(AvatarIKGoal foot, ref Vector3 plant, float lead, float pull, float slide, bool bracing)
        {
            Vector3 rest = _rig.GetIKPosition(foot);
            bool front = lead > 0f;
            float stride = front ? pull / 0.18f : (pull - 0.07f) / 0.18f;
            float height = Arc(stride);
            if (pull < 0.25f)
            {
                // Reach in two strides. Even a long approach must stay within leg extension.
                Vector3 goal = rest + _model.forward * (0.13f * lead * Ease(pull / 0.25f));
                plant = Vector3.MoveTowards(goal, plant, 0.24f * (1f - Ease(stride)));
            }
            else
            {
                float step = bracing ? (slide - (front ? 0.08f : 0.48f)) / (front ? 0.29f : 0.30f)
                    : (pull - (front ? 0.56f : 0.28f)) / 0.34f;
                height = Arc(step);
                Vector3 goal = rest + _model.forward * (lead * (bracing ? 0.105f : 0.06f));
                if (step > 0f && step < 1f)
                    plant = Vector3.Lerp(plant, goal, 1f - Mathf.Exp(-Time.deltaTime * 28f * height));
                if (!bracing)
                    plant = Vector3.Lerp(plant, rest, Ease((pull - 0.81f) / 0.19f));
            }
            plant.y = rest.y;
            // The rear shoe tips onto its toe under load. Raise the heel only as far
            // as needed when the controller is sitting flush with the deck.
            if (!front)
            {
                float clearance = 0.047f * _rig.humanScale;
                float lift = Mathf.Clamp(_rescue.Lip.y + clearance - _model.position.y, 0f, clearance);
                plant.y += lift * Ease(pull / 0.22f) * (1f - Ease((pull - 0.5f) / 0.35f));
            }
            Aim(foot, plant + Vector3.up * (0.115f * height), 1f);
        }

        void Dangle(LedgePhase phase, float pull, float grip, float lift)
        {
            // Keep the pendulum clock running across grip, struggle and lift.
            if (phase == LedgePhase.Slipping)
                _swing = 0f;
            else
                _swing += Time.deltaTime;
            float drop = phase == LedgePhase.Slipping ? Ease(_rescue.SlipProgress) : 1f;
            float kick = Mathf.Sin(9.4f * _swing + 0.6f * Mathf.Sin(_swing * 4f)) * grip * drop;
            float swing = Mathf.Sin(8f * _swing) * Mathf.Exp(-2.8f * _swing) * grip;
            // Swing the hips out under anchored shoulders. Throwing the shoulders
            // back with the hips takes the lip beyond the reach of both arms.
            // Let the toes clear the rock before leaning back into the first swing.
            float lean = Mathf.Lerp(2f, 6f, Ease(_swing / 0.14f));
            _pitch = -lean * grip * drop + 10f * swing + 28f * Arc((pull - 0.5f) / 0.5f);
            _roll = kick * 8f;
            float support = drop * (1f - lift);
            _bodyOffset = _model.right * (0.045f * kick) - _model.forward * (0.055f * swing)
                + (Vector3.up * (0.18f - 0.015f * Arc(_swing / 0.31f)) - _model.forward * 0.065f) * support;
            _lookUp = 68f * Ease(drop / 0.8f) * (1f - lift);
            // While hanging, scale around the hands. Fade back to the soles as
            // the front knee takes the load, or through Release on a lost grip.
            Vector3 toLip = _rescue.Lip - _model.position;
            _bodyOffset += toLip * ((1f - _model.localScale.y) * grip * drop / _rig.humanScale);
            // Suspend both feet behind the lip. The forward knee in the jump clip would
            // otherwise drive the toes into the wall even while the player is stationary.
            HangFoot(AvatarIKGoal.LeftFoot, -1f, Mathf.Max(0f, kick), drop, pull);
            HangFoot(AvatarIKGoal.RightFoot, 1f, Mathf.Max(0f, -kick), drop, pull);
        }

        void HangFoot(AvatarIKGoal foot, float side, float kick, float drop, float pull)
        {
            Vector3 position = _model.TransformPoint(side * .14f, .29f + .18f * kick, -.18f - .23f * kick);
            // Bring the leading knee over the lip before extending the trailing leg onto the deck.
            bool lead = foot == AvatarIKGoal.LeftFoot;
            float climb = lead ? Ease((pull - .6f) / .26f) : Ease((pull - .76f) / .24f);
            Vector3 deck = _rescue.Lip + Vector3.up * .1f + _model.forward * (lead ? .49f : .24f)
                + _model.right * (side * .14f);
            Aim(foot, Vector3.Lerp(position, deck, climb), drop);
        }

        // NetworkTransform can lower the replica between IK and LateUpdate.
        // Keep the solved skeleton at the lip for that frame, never move the capsule.
        internal void FinishPose()
        {
            if (_poseFrame != Time.frameCount)
                return;
            if (!Releasing && (_previous == LedgePhase.Slipping || _previous == LedgePhase.Hanging))
            {
                float drop = Mathf.Clamp(_solvedHeight - _model.position.y, 0f, 0.4f);
                _hips.position += Vector3.up * (drop * _plantHands);
            }
            float retain = 1f - Ease(_release / 0.24f);
            if (_neck)
                _neck.rotation = Quaternion.AngleAxis(-_lookUp * retain, _model.right) * _neck.rotation;
            Plant(_leftHand, _leftFinger, _plantHands * retain);
            Plant(_rightHand, _rightFinger, _plantHands * retain);
        }

        void Plant(Transform hand, Transform finger, float weight)
        {
            if (!finger || weight <= 0f)
                return;
            var turn = Quaternion.FromToRotation(finger.position - hand.position, _model.forward + 0.32f * Vector3.up);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * hand.rotation;
        }

        void Release(bool helper)
        {
            float t = _release / (helper ? 0.42f : 0.24f);
            float retain = 1f - Ease(t);
            if (!helper)
                _poseFrame = Time.frameCount;
            float twist = Arc(t) * (helper ? 1f : -0.5f);
            Torso(_bodyOffset * retain, _pitch * retain + 18f * twist, _roll * retain + 32f * twist);
            Vector3 center = _model.position + _handOffset;
            Vector3 reach = _model.right * 0.2f;
            Vector3 spread = _model.right * 0.7f + Vector3.up * (0.38f * twist);
            float open = Ease(t * 1.8f);
            Vector3 shoulders = _rig.bodyPosition + Vector3.up * 0.38f;
            Aim(AvatarIKGoal.LeftHand, Vector3.Lerp(center - reach, shoulders - spread, open), 1f - 0.4f * open);
            Aim(AvatarIKGoal.RightHand, Vector3.Lerp(center + reach, shoulders + spread, open), 1f - 0.4f * open);
            if (!helper)
                return;
            Vector3 trail = _model.forward * -0.3f + Vector3.up * 0.38f;
            Vector3 left = Vector3.Lerp(_left, _rig.GetIKPosition(AvatarIKGoal.LeftFoot), open);
            Vector3 right = Vector3.Lerp(_right, _rig.GetIKPosition(AvatarIKGoal.RightFoot) + trail, open);
            // Guide the trailing toe over the corner before handing both shins back to gravity.
            float clear = _lostSupport ? Ease((_release - 0.115f) / 0.15f) : 0f;
            float extend = _lostSupport ? Ease((_release - 0.265f) / 0.155f) : 0f;
            Vector3 above = _rescue.Lip + _model.right * 0.14f + _model.forward * 0.23f + Vector3.up * 0.22f;
            right = Vector3.Lerp(right, above, clear);
            ReleaseFoot(AvatarIKGoal.LeftFoot, left, retain, extend);
            ReleaseFoot(AvatarIKGoal.RightFoot, right, Mathf.Lerp(retain, 1f, clear), extend);
        }

        void ReleaseFoot(AvatarIKGoal foot, Vector3 position, float weight, float extend)
        {
            Vector3 landing = LocomotionBalance.LandingFoot(_rig, foot);
            Aim(foot, Vector3.Lerp(position, landing, extend), Mathf.Lerp(weight, 0.85f, extend));
        }

        void Torso(Vector3 offset, float pitch, float roll)
        {
            _rig.bodyPosition += offset * _rig.humanScale;
            _rig.bodyRotation = Quaternion.AngleAxis(pitch, _model.right)
                * Quaternion.AngleAxis(roll, _model.forward) * _rig.bodyRotation;
        }

        void Aim(AvatarIKGoal goal, Vector3 position, float weight)
        {
            _rig.SetIKPositionWeight(goal, weight);
            _rig.SetIKPosition(goal, position);
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        static float Arc(float t) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
    }
}
