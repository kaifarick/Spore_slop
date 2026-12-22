using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SporeSlop.Player
{
    /// <summary>Two yielding supports under the waist and upper back of a dynamic humanoid.</summary>
    [Serializable]
    internal sealed class RagdollWaistCarry
    {
        [Tooltip("Spring and damping of each hand supporting the body.")]
        [SerializeField, Min(0f)] float stiffness = 3200f;
        [SerializeField, Min(0f)] float damping = 260f;
        [Tooltip("Maximum force per drive axis, in newtons. Lets the grip yield at obstacles.")]
        [SerializeField, Min(0f)] float handForce = 750f;
        [Tooltip("Maximum torque at the waist, in newton metres.")]
        [SerializeField, Min(0f)] float waistTorque = 250f;
        [Tooltip("Natural angular frequency of the waist support in radians per second.")]
        [SerializeField, Min(0f)] float waistFrequency = 18f;

        [Tooltip("Distance from the shoulder-blade joint line to the back surface, as a fraction of shoulder width.")]
        [SerializeField, Min(0f)] float backDepthToShoulderWidth = 0.25f;

        [Tooltip("Keep the supported torso this far from obstacles when reaching from the rescuer.")]
        [SerializeField, Min(0.01f)] float torsoClearance = 0.32f;

        readonly RaycastHit[] _obstacles = new RaycastHit[24];
        [Tooltip("Angular damping of the supported body while lifting and carrying.")]
        [SerializeField, Min(0f)] float supportedAngularDamping = 10f;

        Rigidbody[] _parts;
        float[] _freeAngularDamping;
        [Tooltip("Maximum facing speed while supporting the body (degrees per second).")]
        [SerializeField, Min(1f)] float turnRate = 180f;

        [Tooltip("Release when an obstruction or displacement pulls the waist this far outside the grip.")]
        [SerializeField, Min(0.01f)] float releaseDistance = 0.65f;

        float _acquireDeadline;
        bool _inHands;
        Vector3 _pickupOffset;
        Quaternion _pickupRotation;
        internal float TurnRate => turnRate;
        Collider[] _bones;
        Rigidbody _hips, _upperBack, _frame;
        Vector3 _restWaistInModel, _restBackInModel;
        Vector3 _waistOffset, _backOffset;
        Vector3 _waistHandLocal, _backHandLocal;
        Vector3 _holdOffset;
        Quaternion _hipsInBodySpace;
        ConfigurableJoint _waistSupport, _backSupport;
        Transform _model, _handPoint, _facing, _rescuer;

        // The chest faces up and the head rests higher than the hips, toward the rescuer's left.
        static readonly Vector3 TorsoDirection = (Vector3.left + 0.55f * Vector3.up).normalized;
        static readonly Quaternion CradlePose = Quaternion.LookRotation(
            Vector3.ProjectOnPlane(Vector3.up + 0.25f * Vector3.forward, TorsoDirection), TorsoDirection);

        internal void Bind(Animator animator, Rigidbody hips, Rigidbody[] parts, Collider[] bones)
        {
            if (_hips != null || animator == null || hips == null)
                return;

            _hips = hips;
            _bones = bones;
            _parts = parts;
            _freeAngularDamping = new float[parts.Length];
            _model = animator.transform;
            Quaternion worldToBody = Quaternion.Inverse(_model.rotation);
            _hipsInBodySpace = worldToBody * hips.rotation;
            Vector3 dorsal = -animator.transform.forward;
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            float backDepth = Vector3.Distance(left.position, right.position) * backDepthToShoulderWidth;
            var box = hips.GetComponent<BoxCollider>();
            _waistHandLocal = box != null
                ? BoxSurfacePoint(box, dorsal)
                : hips.transform.InverseTransformVector(dorsal * backDepth);
            _restWaistInModel = _model.InverseTransformVector(WaistHandPosition - hips.transform.position);
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null)
                chest = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (chest == null)
                return;

            _upperBack = chest.GetComponentInParent<Rigidbody>();
            Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            Vector3 shoulderBlades = neck != null ? Vector3.Lerp(chest.position, neck.position, 0.8f) : chest.position;
            if (_upperBack == hips)
                _upperBack = null;
            if (_upperBack != null)
            {
                Vector3 backHand = shoulderBlades + dorsal * backDepth;
                _backHandLocal = _upperBack.transform.InverseTransformPoint(backHand);
                _restBackInModel = _model.InverseTransformVector(backHand - hips.transform.position);
            }
        }

        // Intersect a ray from the box centre with its first face, in the box's own axes.
        static Vector3 BoxSurfacePoint(BoxCollider box, Vector3 worldDirection)
        {
            Vector3 d = box.transform.InverseTransformVector(worldDirection);
            Vector3 half = box.size * 0.5f;
            if (half.x <= 0f || half.y <= 0f || half.z <= 0f)
                return box.center;
            float farthestAxis = Mathf.Max(Mathf.Abs(d.x / half.x), Mathf.Abs(d.y / half.y));
            farthestAxis = Mathf.Max(farthestAxis, Mathf.Abs(d.z / half.z));
            return box.center + d / farthestAxis;
        }

        internal Vector3 WaistHandPosition => _hips.transform.TransformPoint(_waistHandLocal);
        internal Vector3 BackHandPosition => _upperBack != null
            ? _upperBack.transform.TransformPoint(_backHandLocal) : WaistHandPosition;

        internal void Grab(Transform handPoint, Transform facing, Transform rescuer)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                _freeAngularDamping[i] = _parts[i].angularDamping;
                _parts[i].angularDamping = Mathf.Max(_freeAngularDamping[i], supportedAngularDamping);
            }
            _inHands = false;
            _acquireDeadline = Time.fixedTime + 1.6f;
            _rescuer = rescuer;
            _handPoint = handPoint;
            _facing = facing;
            var frame = new GameObject("Waist carry grip");
            SceneManager.MoveGameObjectToScene(frame, _hips.gameObject.scene);
            // Attach in the fallen pose first. Identity joint targets then preserve the authored
            // bone-to-body rotation as the support turns into the carry pose.
            frame.transform.SetPositionAndRotation(_hips.position, _hips.rotation * Quaternion.Inverse(_hipsInBodySpace));
            Quaternion worldToModel = Quaternion.Inverse(_model.rotation);
            _waistOffset = worldToModel * _model.TransformVector(_restWaistInModel);
            _backOffset = worldToModel * _model.TransformVector(_restBackInModel);
            Quaternion facingYaw = FacingYaw;
            _holdOffset = FitToRescuer(facingYaw);
            _pickupOffset = Quaternion.Inverse(facingYaw) * (_hips.position - WaistTarget(facingYaw));
            _pickupRotation = Quaternion.Inverse(facingYaw) * frame.transform.rotation;
            _frame = frame.AddComponent<Rigidbody>();
            _frame.isKinematic = true;
            _waistSupport = Support(_hips, _waistHandLocal, _waistOffset);
            _waistSupport.rotationDriveMode = RotationDriveMode.Slerp;
            // Acceleration drive gives bodies with different rotational inertia the
            // same settling response. The torque limit still lets the grip yield.
            _waistSupport.slerpDrive = new JointDrive
            {
                useAcceleration = true,
                positionSpring = waistFrequency * waistFrequency,
                positionDamper = 2f * waistFrequency,
                maximumForce = waistTorque
            };
            if (_upperBack != null)
                _backSupport = Support(_upperBack, _backHandLocal, _backOffset);
        }

        ConfigurableJoint Support(Rigidbody body, Vector3 anchor, Vector3 handOffset)
        {
            var joint = body.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = _frame;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = anchor;
            joint.connectedAnchor = handOffset;
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Free;
            joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free;
            joint.xDrive = joint.yDrive = joint.zDrive = new JointDrive
            {
                positionSpring = stiffness, positionDamper = damping, maximumForce = handForce
            };
            return joint;
        }

        internal bool TryFollow()
        {
            Quaternion facing = FacingYaw;
            // Lift in the rescuer's frame. Walking and turning do not restart the pickup
            // or leave a world-space target permanently chasing the hand.
            _pickupOffset = Vector3.MoveTowards(_pickupOffset, Vector3.zero, 7f * Time.fixedDeltaTime);
            _pickupRotation = Quaternion.RotateTowards(_pickupRotation, CradlePose, 240f * Time.fixedDeltaTime);
            Vector3 target = WaistTarget(facing);
            Vector3 waist = target + facing * _pickupOffset;
            float separation = Vector3.Distance(target, _hips.position);
            if (!_inHands && separation < 0.3f)
                _inHands = true;
            if ((_inHands && separation > releaseDistance) || (!_inHands && Time.fixedTime >= _acquireDeadline))
                return false;

            Quaternion rotation = facing * _pickupRotation;
            // Both hands must remain on the reachable side of a wall, including through a turn.
            waist += ObstacleCorrection(waist + rotation * _waistOffset);
            if (_backSupport != null)
                waist += ObstacleCorrection(waist + rotation * _backOffset);
            _frame.MovePosition(waist);
            _frame.MoveRotation(rotation);
            return true;
        }

        Vector3 ObstacleCorrection(Vector3 target)
        {
            Vector3 origin = _rescuer.position;
            origin.y = target.y;
            Vector3 reach = target - origin;
            float length = reach.magnitude;
            if (length < 0.001f)
                return Vector3.zero;

            Vector3 direction = reach / length;
            int count = Physics.SphereCastNonAlloc(origin, torsoClearance, direction, _obstacles,
                length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = length;
            Vector3 correction = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _obstacles[i];
                if (hit.distance >= nearest || hit.transform.IsChildOf(_rescuer) || hit.transform.IsChildOf(_hips.transform))
                    continue;

                nearest = hit.distance;
                correction = hit.normal * (Vector3.Dot(direction * (nearest - length), hit.normal) + 0.01f);
            }
            return correction;
        }

        // Fit the loaded pose once, with room for the elbows to bend under load.
        Vector3 FitToRescuer(Quaternion facing)
        {
            Vector3 offset = facing * Vector3.right * (Vector3.Distance(_waistOffset, _backOffset) / 3f);
            var animator = _rescuer.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                Quaternion rotation = facing * CradlePose;
                Vector3 goal = _handPoint.position + offset;
                offset += ArmReachCorrection(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                    HumanBodyBones.RightHand, goal + rotation * _waistOffset);
                if (_upperBack != null)
                    offset += ArmReachCorrection(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
                        HumanBodyBones.LeftHand, _handPoint.position + offset + rotation * _backOffset);
            }
            return Quaternion.Inverse(facing) * offset;
        }

        static Vector3 ArmReachCorrection(Animator animator, HumanBodyBones upper, HumanBodyBones lower,
            HumanBodyBones hand, Vector3 goal)
        {
            Vector3 shoulder = animator.GetBoneTransform(upper).position;
            Vector3 elbow = animator.GetBoneTransform(lower).position;
            float length = Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, animator.GetBoneTransform(hand).position);
            Vector3 reach = goal - shoulder;
            return Vector3.ClampMagnitude(reach, length * 0.85f) - reach;
        }

        Quaternion FacingYaw => Quaternion.LookRotation(Vector3.ProjectOnPlane(_facing.forward, Vector3.up));
        Vector3 WaistTarget(Quaternion facing) => _handPoint.position + facing * _holdOffset;

        internal Vector3 LimitTravel(Vector3 travel)
        {
            float length = travel.magnitude;
            if (length < 0.0001f)
                return travel;

            // Sweep towards the attempted step and reserve room for the carried body in front
            // of each wall. Keeping the tangential component lets the rescuer slide past it.
            Vector3 origin = _rescuer.position;
            origin.y = _hips.worldCenterOfMass.y;
            int count = Physics.SphereCastNonAlloc(origin, torsoClearance, travel / length, _obstacles,
                length + 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _obstacles[i];
                if (Mathf.Abs(hit.normal.y) > 0.5f || hit.transform.IsChildOf(_rescuer) || hit.transform.IsChildOf(_hips.transform))
                    continue;

                Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                float inward = -Vector3.Dot(travel, normal);
                if (inward <= 0f)
                    continue;

                Vector3 extentAxis = new Vector3(Mathf.Abs(normal.x), 0f, Mathf.Abs(normal.z));
                // The outside hand sweeps faster than the waist as the rescuer turns.
                // Make room only while sliding, never bounce off a head-on stop.
                float slide = (travel + normal * inward).magnitude;
                float retreat = Mathf.Min(2f * inward, slide);
                float free = inward;
                foreach (Collider bone in _bones)
                {
                    Bounds bounds = bone.bounds;
                    float gap = Vector3.Dot(bounds.center - hit.point, normal) - Vector3.Dot(bounds.extents, extentAxis);
                    free = Mathf.Min(free, Mathf.Max(-retreat, gap - 0.2f));
                }
                travel += normal * (inward - free);
            }
            return travel;
        }

        internal void Release()
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] != null)
                    _parts[i].angularDamping = _freeAngularDamping[i];
            }
            RemoveSupport(_waistSupport);
            RemoveSupport(_backSupport);
            _waistSupport = _backSupport = null;
            if (_frame != null)
                Object.Destroy(_frame.gameObject);
            _frame = null;
        }

        static void RemoveSupport(ConfigurableJoint joint)
        {
            if (joint == null)
                return;

            // Destroy is deferred. Stop applying forces on this physics step.
            joint.xDrive = joint.yDrive = joint.zDrive = joint.slerpDrive = default;
            Object.Destroy(joint);
        }
    }
}
