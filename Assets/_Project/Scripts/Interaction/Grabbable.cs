using System.Collections.Generic;
using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.Interaction
{
    /// <summary>
    /// Capability marker: this entity can be targeted for grab interactions.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(250)]
    public class Grabbable : MonoBehaviour
    {
        [Tooltip("Optional mesh child. Only the visible object follows the reach and lift.")]
        [SerializeField] Transform visual;
        [Tooltip("An unmarked cube can use the nearest pair of faces without spinning through the hands.")]
        [SerializeField] bool interchangeableFaces;
        CarryPose _pose;
        GripOffsets _grip;
        Vector3 _releaseOffset;
        bool _thrown;
        Quaternion _releaseRotation;
        float _releaseTime, _returnDuration;

        RigidbodyInterpolation _freeInterpolation;
        public Rigidbody Body { get; private set; }
        public Collider[] Colliders { get; private set; }
        public bool IsHeld => Holder != null;
        PlayerGrab _thrower;
        CharacterController _launchController;
        readonly List<Collider> _launchPairs = new();
        float _launchUntil;
        bool _inFlight;
        internal event System.Action<PlayerGrab, bool> HolderChanged;
        internal PlayerGrab Holder { get; private set; }
        internal RagdollWaistCarry WaistCarry { get; set; }

        internal void FitGrip(GripOffsets offsets)
        {
            _grip = offsets;
            _pose?.Refit(offsets, Body.mass);
        }

        internal void SetHolder(PlayerGrab holder, bool thrown = false)
        {
            RestoreLaunchPairs();
            Holder = holder;
            _inFlight = false;
            _thrower = null;
            Present(holder, thrown, transform.position, transform.rotation);
            HolderChanged?.Invoke(holder, thrown);
        }

        internal void Present(PlayerGrab holder, bool thrown, Vector3 start, Quaternion rotation, bool settled = false)
        {
            if (visual == null)
                return;
            if (_pose != null)
            {
                _releaseOffset = visual.position - transform.position;
                _releaseRotation = visual.rotation;
                _thrown = thrown;
                _releaseTime = Time.time;
                // The throw grant can trail several free samples. Allow more
                // time to close that gap without a burst of apparent velocity.
                if (thrown)
                    _returnDuration = Mathf.Clamp(_releaseOffset.magnitude / 3.7f, .115f, .32f);
                else
                {
                    // After an interrupted reach let the collider fall to the low mesh.
                    float fall = Mathf.Sqrt(Mathf.Max(0f, -2f * _releaseOffset.y) / Mathf.Max(.1f, -Physics.gravity.y));
                    _returnDuration = Mathf.Max(.31f, fall);
                }
                _pose.Release(thrown, visual);
                _pose = null;
            }
            if (holder == null)
                return;
            if (_returnDuration > 0f && !settled)
            {
                start = visual.position;
                rotation = visual.rotation;
            }
            _returnDuration = 0f;
            if (interchangeableFaces)
            {
                var local = Quaternion.Inverse(rotation) * holder.HoldPoint.rotation;
                var up = NearestAxis(local * Vector3.up);
                var forward = NearestAxis(Vector3.ProjectOnPlane(local * Vector3.forward, up));
                rotation *= Quaternion.LookRotation(forward, up);
            }
            _pose = holder.Pose;
            _pose.Take(holder.HoldPoint, start, rotation, Body != null ? Body.mass : 1f, settled, _grip,
                visual.position - start);
        }

        static Vector3 NearestAxis(Vector3 direction)
        {
            var d = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
            if (d.x >= d.y && d.x >= d.z) return Vector3.right * Mathf.Sign(direction.x);
            return d.y >= d.z ? Vector3.up * Mathf.Sign(direction.y) : Vector3.forward * Mathf.Sign(direction.z);
        }

        void LateUpdate()
        {
            if (_launchPairs.Count > 0 && (_launchController == null || !_launchController.enabled ||
                Time.time >= _launchUntil || HasClearedThrower()))
                RestoreLaunchPairs();
            if (visual == null)
                return;
            if (_pose != null)
            {
                if (_pose.SampleFrame == Time.frameCount)
                    visual.SetPositionAndRotation(_pose.Center, _pose.Rotation);
                else
                    visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                return;
            }
            if (_returnDuration <= 0f)
                return;
            float t = Mathf.Clamp01((Time.time - _releaseTime) / _returnDuration);
            float blend = Mathf.SmoothStep(0f, 1f, t);
            // Follow every new flight sample from the first frame. Only the
            // initial hand offset needs blending, not the distance travelled.
            Vector3 position = transform.position + _releaseOffset * (1f - (_thrown ? blend : t * t));
            visual.SetPositionAndRotation(position,
                Quaternion.Slerp(_releaseRotation, transform.rotation, blend));
            if (blend >= 1f)
            {
                visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _returnDuration = 0f;
            }
        }

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            if (Body == null)
                Body = GetComponentInParent<Rigidbody>();

            if (Body != null)
                _freeInterpolation = Body.interpolation;
            Colliders = GetComponentsInChildren<Collider>();
        }

        // Only the physics owner switches modes. Scripted poses (hands, branch, claws)
        // must never replay a previous physics sample after the snap.
        internal void SetKinematic(bool scripted)
        {
            Body.interpolation = scripted ? RigidbodyInterpolation.None : _freeInterpolation;
            Body.isKinematic = scripted;
        }

        internal void MarkThrown(PlayerGrab thrower, CharacterController controller)
        {
            _thrower = thrower;
            _inFlight = true;
            if (controller == null || !controller.enabled)
                return;

            // HoldPoint can overlap the capsule. Move runs every rendered frame, but
            // AddForce won't carry the prop clear until one or more physics ticks.
            _launchController = controller;
            _launchUntil = Time.time + .2f;
            foreach (var col in Colliders)
            {
                if (col == null || !col.enabled || Physics.GetIgnoreCollision(controller, col))
                    continue;
                Physics.IgnoreCollision(controller, col);
                _launchPairs.Add(col);
            }
        }

        bool HasClearedThrower()
        {
            var bounds = _launchController.bounds;
            float margin = _launchController.skinWidth + _launchController.velocity.magnitude * Time.fixedDeltaTime;
            bounds.Expand(2f * margin);
            foreach (var col in _launchPairs)
                if (col != null && bounds.Intersects(col.bounds))
                    return false;
            return true;
        }

        void RestoreLaunchPairs()
        {
            if (_launchController != null)
                foreach (var col in _launchPairs)
                    if (col != null)
                        Physics.IgnoreCollision(_launchController, col, false);
            _launchPairs.Clear();
            _launchController = null;
        }

        void OnCollisionEnter(Collision collision)
        {
            // The release point can overlap the thrower's capsule. The first other solid
            // contact ends the pass, even if it is the floor or the thrower has disconnected.
            if (!_inFlight || (_thrower != null && collision.transform == _thrower.transform))
                return;
            _inFlight = false;
            _thrower = null;
            RestoreLaunchPairs();
            if (collision.contactCount == 0 || !collision.collider.TryGetComponent(out PlayerMovement player))
                return;

            Vector3 normal = collision.GetContact(0).normal;
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            Vector3 direction = Vector3.ProjectOnPlane(-normal, Vector3.up).normalized;
            player.HitByProp(direction, speed);
        }

        void OnDisable()
        {
            RestoreLaunchPairs();
            // The holder handles its own shutdown. Unity forbids detaching children
            // from HoldPoint while the hierarchy is being deactivated.
            if (Holder != null && (transform.parent == null || transform.parent.gameObject.activeInHierarchy))
                Holder.ForceRelease();
            _pose?.Release(false);
            _pose = null;
            _returnDuration = 0f;
            if (visual != null)
                visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _inFlight = false;
            _thrower = null;
        }
    }
}
