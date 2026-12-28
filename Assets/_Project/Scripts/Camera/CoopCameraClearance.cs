using SporeSlop.NetworkPlay;
using SporeSlop.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SporeSlop.PlayerCamera
{
    // Keep input yaw independent of framing. WorldDirection reads the output camera.
    [DisallowMultipleComponent]
    public sealed class CoopCameraClearance : CinemachineExtension
    {
        [Tooltip("Static scenery without gameplay collision, queried only by this camera.")]
        [SerializeField] MeshFilter[] scenery = System.Array.Empty<MeshFilter>();
        [SerializeField, Min(.05f)] float radius = .22f;
        [SerializeField, Min(.01f)] float returnTime = .19f;
        [Tooltip("Additional sideways and forward travel while the hands support a prop.")]
        [SerializeField] Vector2 carryOffset = new(.8f, .55f);
        [SerializeField, Min(.01f)] float carryTime = .18f;
        [Tooltip("Right, up and forward travel to see over the boulder during a push.")]
        [SerializeField] Vector3 pushOffset = new(-.65f, 2.5f, 1.15f);
        [SerializeField, Min(.01f)] float pushTime = .25f;
        [Tooltip("Extra height and forward travel when looking along the brook.")]
        [SerializeField] Vector2 brookOffset = new(1.7f, 1.15f);
        [SerializeField, Min(.01f)] float brookTime = .3f;
        [Header("Orbit and ledge")]
        [SerializeField, Min(1f)] float maxAutoTiltSpeed = 95f;
        [SerializeField, Range(0, .2f)] float turnLookAhead = .1f;
        [SerializeField, Min(.01f)] float verticalTime = .12f;
        [SerializeField] Vector3 rescueOffset = new(.25f, 1.45f, 1.8f);
        [Tooltip("Lowest camera pivot on this map. The fade hides the out-of-bounds return below it.")]
        [SerializeField] float lowestPivot = .75f;
        [SerializeField] Image fallFade;

        readonly RaycastHit[] _hits = new RaycastHit[32];
        Scene _sceneryScene;
        PhysicsScene _sceneryPhysics;
        Transform _target;
        PlayerGrab _grab;
        LedgeRescue _ledge;
        PlayerMovement _movement;
        Vector3 _correction;
        float _carry, _peek;
        float _push, _pushVelocity;
        float _brook, _brookVelocity, _pair, _passenger, _foliage, _foliageVelocity;
        HazelBranch[] _branches;
        float _lift, _liftVelocity, _braceGrace, _pivotHeight, _verticalSpeed;
        float _yaw, _anticipation, _tilt;
        Vector3 _previousTarget;

        // Put the authored silhouettes in a query-only physics scene. A cliff or a
        // frond here cannot change a jump, intercept a throw or become a ledge.
        void BuildScenery()
        {
            if (scenery.Length == 0 || _sceneryScene.IsValid()) return;
            _sceneryScene = SceneManager.CreateScene("Camera scenery " + GetInstanceID(),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            _sceneryPhysics = _sceneryScene.GetPhysicsScene();
            foreach (var mesh in scenery)
            {
                if (!mesh || !mesh.sharedMesh || !mesh.gameObject.activeInHierarchy) continue;
                var proxy = new GameObject(mesh.name);
                SceneManager.MoveGameObjectToScene(proxy, _sceneryScene);
                var source = mesh.transform;
                proxy.transform.SetPositionAndRotation(source.position, source.rotation);
                proxy.transform.localScale = source.lossyScale;
                proxy.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }
        }

        void OnDisable()
        {
            ReleaseTarget();
            if (_sceneryScene.IsValid() && _sceneryScene.isLoaded && SceneManager.loadedSceneCount > 1)
                SceneManager.UnloadSceneAsync(_sceneryScene);
            _sceneryScene = default;
            _sceneryPhysics = default;
        }

        void ReleaseTarget()
        {
            _branches = null;
            _target = null;
            _grab = null;
            _movement = null;
            _ledge = null;
            if (fallFade) fallFade.enabled = false;
        }

        bool AtLip => _ledge && _ledge.Phase is LedgePhase.Slipping or LedgePhase.Hanging
            or LedgePhase.Straining or LedgePhase.Climbing;

        float RescueWeight(Quaternion heading)
        {
            if (!_ledge || !_movement) return 0f;
            // From shore the rim can hide even the local player's hands. The lip
            // and body position are available on both clients without a new RPC.
            if (AtLip)
            {
                // Once the body clears the lip, the horizontal vector flips inland.
                // Stop using it before that crossing so the view cannot lift a second time.
                if (_ledge.transform.position.y > _ledge.Lip.y + .4f) return 0f;
                var outward = Vector3.ProjectOnPlane(_ledge.transform.position - _ledge.Lip, Vector3.up);
                float across = Vector3.Dot(heading * Vector3.forward, outward.normalized);
                return .75f * Mathf.InverseLerp(.2f, .9f, across);
            }
            // Start when the owner sees the prompt and keep the view through the lift.
            bool helping = _ledge.Phase is LedgePhase.Helping or LedgePhase.Bracing;
            if (!helping && (_ledge.Phase != LedgePhase.Free || _ledge.Offer == RescueOffer.None))
                return 0f;
            float alignment = Vector3.Dot(heading * Vector3.forward, _movement.Facing * Vector3.forward);
            return Mathf.InverseLerp(.05f, .8f, alignment);
        }

        // Use the local player's replicated contact, never a nearby player's push
        // or a stationary brace. Give the orbit back when looking away.
        float PushWeight(Quaternion heading)
        {
            if (!_movement || !_movement.Pushing) return 0f;
            var toward = _movement.Pushing.transform.position - _movement.transform.position;
            toward.y = 0f;
            float alignment = Vector3.Dot(heading * Vector3.forward, toward.normalized);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.4f, .82f, alignment));
        }

        // A soft crown has no solid collider. Evaluate the original sight line,
        // never the corrected eye, so the camera does not hunt from side to side.
        float ClearShoulders(Vector3 eye, Quaternion heading)
        {
            if (!_movement || !_movement.Ride || !_movement.Ride.Paired) return 0f;
            _branches ??= Object.FindObjectsByType<HazelBranch>(FindObjectsSortMode.None);
            Vector3 shoulder = _movement.transform.position +
                Vector3.up * (_movement.OnShoulders ? .1f : .65f);
            var ray = eye - shoulder;
            float correction = 0f;
            foreach (var branch in _branches)
            {
                if (!branch || !branch.isActiveAndEnabled) continue;
                var crown = branch.CrownCentre - shoulder;
                float t = Vector3.Dot(crown, ray) / Mathf.Max(.001f, ray.sqrMagnitude);
                if (t <= 0f || t >= 1f) continue;
                Vector3 gap = crown - ray * t;
                float side = Mathf.InverseLerp(-.25f, .08f, Vector3.Dot(gap, heading * Vector3.right));
                correction = Mathf.Max(correction, side * Mathf.InverseLerp(1.2f, .62f, gap.magnitude));
            }
            return correction;
        }

        // Use the local shoreline, not the current, camera yaw or another
        // player's actions. Looking around should never pump the camera.
        float BrookWeight(float pitch)
        {
            var route = _movement ? _movement.Route : null;
            var brook = route ? route.Brook : null;
            if (!brook || !brook.isActiveAndEnabled) return 0f;
            // Keep room for manual look at both limits of the tilt axis.
            float angle = Mathf.InverseLerp(-24f,12f,pitch)
                * Mathf.Lerp(1f, .32f, Mathf.InverseLerp(21f,55f,pitch));
            return brook.ForkProximity(_movement.transform.position) * angle;
        }

        // Leave the hands at the lip in view as the body drops. A missed grip can
        // take the root below the level and the guest can see an interpolated return.
        float TrackHeight(float y, float dt, bool reset)
        {
            float goal = y;
            if (AtLip)
                goal = Mathf.Max(goal, _ledge.Lip.y + .75f);
            if (fallFade)
            {
                goal = Mathf.Max(goal, lowestPivot);
                float depth = lowestPivot - y;
                float dark = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.6f, 4.5f, depth));
                var colour = fallFade.color;
                float last = fallFade.enabled ? colour.a : 0f;
                // A guest may receive intermediate poses on the way back to spawn.
                float reveal = !reset && depth <= 0f ? dt * 3.6f : 0f;
                colour.a = Mathf.Max(dark, last - reveal);
                fallFade.color = colour;
                fallFade.enabled = colour.a > 0f;
            }
            if (reset)
            {
                _verticalSpeed = 0f;
                _pivotHeight = goal;
            }
            else if (dt > 0f)
                _pivotHeight = Mathf.SmoothDamp(_pivotHeight, goal, ref _verticalSpeed, verticalTime,
                    Mathf.Infinity, dt);
            return _pivotHeight - y;
        }

        // Sample ahead along the orbit to start tucking in before hitting a
        // corner. The real sweep below still has the final say on clearance.
        Vector3 AnticipateTurn(Vector3 pivot, Vector3 eye, float yaw, float dt, bool reset)
        {
            float change = Mathf.DeltaAngle(_yaw, yaw);
            _yaw = yaw;
            if (reset) _anticipation = 0f;
            var arm = eye - pivot;
            float shorten = 0f;
            if (!reset && dt > 0f && Mathf.Abs(change) > dt * 40f && turnLookAhead > 0f)
            {
                float arc = Mathf.Clamp(change / dt * turnLookAhead, -32f, 32f);
                for (int i = 1; i <= 2; ++i)
                {
                    var end = pivot + Quaternion.Euler(0, arc * (.5f * i), 0) * arm;
                    if (Sweep(pivot, end, out var hit))
                        shorten = Mathf.Max(shorten, Mathf.Min(1.25f, arm.magnitude - hit.distance));
                }
            }
            _anticipation = Mathf.MoveTowards(_anticipation, shorten, dt * (shorten > _anticipation ? 10f : 5f));
            return Vector3.MoveTowards(eye, pivot, _anticipation);
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !Application.isPlaying) return;
            var follow = vcam.Follow;
            if (!follow)
            {
                ReleaseTarget();
                return;
            }
            bool reset = _target != follow || deltaTime < 0f || !vcam.PreviousStateIsValid ||
                (follow.position - _previousTarget).sqrMagnitude > 9f;
            _previousTarget = follow.position;
            deltaTime = Mathf.Max(0, deltaTime);
            if (_target != follow)
            {
                ReleaseTarget();
                _target = follow;
                _grab = follow.GetComponentInParent<PlayerGrab>();
                _ledge = follow.GetComponentInParent<LedgeRescue>();
                _movement = follow.GetComponentInParent<PlayerMovement>();
                BuildScenery();
            }

            // The carry pose is shared by the authoritative holder and the guest replica.
            float holding = _grab && _grab.Pose.Active ? 1f : 0f;
            _carry = reset ? holding : Mathf.Lerp(_carry, holding, 1f - Mathf.Exp(-deltaTime / carryTime));
            float yaw = state.RawOrientation.eulerAngles.y;
            var heading = Quaternion.Euler(0, yaw, 0);
            Vector3 pivot = follow.position - Vector3.up * 1.1f;
            float rise = TrackHeight(pivot.y, deltaTime, reset);
            pivot.y += rise;
            float rescue = RescueWeight(heading);
            if (reset)
            {
                _lift = rescue;
                _liftVelocity = 0;
                _braceGrace = 0;
            }
            else if (deltaTime > 0f)
            {
                // Bracing ends just before gravity takes over. Bridge that short gap
                // so a failed pull doesn't lower the camera, then lift it again.
                _braceGrace = _ledge && _ledge.Phase == LedgePhase.Bracing
                    ? .24f : Mathf.Max(0, _braceGrace - deltaTime);
                bool fallingTogether = rescue < _lift && _ledge && _ledge.Phase == LedgePhase.Free
                    && (_braceGrace > 0 || rise > .1f);
                if (!fallingTogether)
                    _lift = Mathf.SmoothDamp(_lift, rescue, ref _liftVelocity, .22f, Mathf.Infinity, deltaTime);
            }
            // A narrow window crops the hands when we move closer. Keep the
            // shoulder separation, easing out the forward travel below 4:3.
            float room = Mathf.InverseLerp(1f, 4f/3f, state.Lens.Aspect);
            var neutral = state.GetCorrectedPosition() + Vector3.up * rise
                + heading * new Vector3(carryOffset.x, 0, carryOffset.y * room) * _carry;
            // Both players keep their own yaw. Ease the lower camera up and both
            // cameras back so the second head doesn't hide the route.
            float seat = _movement && _movement.OnShoulders ? 1f : 0f;
            float pair = seat > 0f || (_movement && _movement.CarryingPartner) ? 1f : 0f;
            float followPair = reset ? 1f : 1f - Mathf.Exp(-deltaTime / carryTime);
            _pair = Mathf.Lerp(_pair, pair, followPair);
            _passenger = Mathf.Lerp(_passenger, seat, followPair);
            neutral += heading * (new Vector3(.25f, .52f, -.91f) * _pair
                + new Vector3(0, -.49f, .43f) * _passenger);
            float foliage = ClearShoulders(neutral, heading);
            if (reset) _foliageVelocity = 0f;
            _foliage = reset ? foliage : Mathf.SmoothDamp(_foliage, foliage, ref _foliageVelocity,
                .21f, Mathf.Infinity, deltaTime);
            neutral -= heading * Vector3.right * (2.86f * _foliage);
            float push = PushWeight(heading);
            float pitch = Mathf.DeltaAngle(0f, state.RawOrientation.eulerAngles.x);
            float brook = BrookWeight(pitch);
            if (reset)
            {
                _push = push;
                _pushVelocity = 0f;
                _brook = brook;
                _brookVelocity = 0f;
            }
            else if (deltaTime > 0f)
            {
                _push = Mathf.SmoothDamp(_push, push, ref _pushVelocity, pushTime, Mathf.Infinity, deltaTime);
                _brook = Mathf.SmoothDamp(_brook, brook, ref _brookVelocity, brookTime, Mathf.Infinity, deltaTime);
            }
            float overview = _brook * (1f - _push) * (1f - _lift);
            var offset = rescueOffset * _lift + pushOffset * _push
                + new Vector3(0, brookOffset.x, brookOffset.y) * overview;
            var home = AnticipateTurn(pivot, neutral + heading * offset, yaw, deltaTime, reset);

            // Catch a new obstruction immediately. Ease out in local space, with one
            // last sweep so a previous correction can't carry the lens through a corner.
            Vector3 safe = Clear(pivot, home, heading);
            Vector3 adjustment = Quaternion.Inverse(heading) * (safe - home);
            _correction = reset ? adjustment :
                Vector3.Lerp(_correction, adjustment, 1f - Mathf.Exp(-deltaTime / returnTime));
            Vector3 eye = home + heading * _correction;
            if ((eye - safe).sqrMagnitude > .00001f)
            {
                eye = Clear(pivot, eye, heading);
                _correction = Quaternion.Inverse(heading) * (eye - home);
            }
            else
            {
                eye = safe;
                _correction = adjustment;
            }

            // A side wall can put the head back in front of the prop. Look over it
            // without swapping shoulders. Keep the extra lift clear of overhangs.
            Vector3 relative = Quaternion.Inverse(heading) * (eye - pivot);
            float blocked = Mathf.InverseLerp(.4f, 1.25f, -_correction.x)
                * Mathf.InverseLerp(.6f, 1.8f, -relative.z);
            _peek = reset ? blocked : Mathf.Lerp(_peek, blocked, 1f - Mathf.Exp(-deltaTime / carryTime));
            if (_peek * _carry > .001f)
            {
                float advance = Mathf.Clamp(-relative.z - 1.05f, 0f, 1.6f);
                eye = Clear(pivot, eye + heading * new Vector3(0, 1.1f, advance) * (_peek * _carry), heading);
            }
            state.PositionCorrection += eye - state.GetCorrectedPosition();

            // Preserve the vertical framing of a point just beyond the hands.
            // Apply the difference only, so input still controls the look angle.
            // The higher river view also needs the opposite bank below the HUD.
            Vector3 aim = pivot + heading * new Vector3(0, -.35f, 1.15f + 1.12f * overview);
            float Elevation(Vector3 point) => Mathf.Atan2(point.y - aim.y,
                Vector3.Dot(aim - point, heading * Vector3.forward)) * Mathf.Rad2Deg;
            float down = Mathf.Lerp(15f * Mathf.InverseLerp(.85f, 2.8f, rise), 5f, _lift);
            float tilt = Mathf.Clamp(Elevation(eye) - Elevation(neutral) + down, -10f, 32f + 5f * _lift);
            float step = Mathf.Min(maxAutoTiltSpeed * deltaTime, 6f);
            _tilt = reset ? tilt : Mathf.MoveTowards(_tilt, tilt, step);
            state.OrientationCorrection *= Quaternion.Euler(Mathf.Min(_tilt, 65f - pitch), 0, 0);
        }

        Vector3 Clear(Vector3 pivot, Vector3 eye, Quaternion heading)
        {
            if (!Sweep(pivot, eye, out var hit)) return eye;
            Vector3 stop = Vector3.MoveTowards(pivot, eye, Mathf.Max(0f, hit.distance - .025f));
            // Slide along a side wall before shortening the view. Close to a rear
            // wall, narrow the shoulder offset so the player stays in the frame.
            Vector3 along = stop + Vector3.ProjectOnPlane(eye - stop, hit.normal);
            var local = Quaternion.Inverse(heading) * (along - pivot);
            float width = Mathf.Max(.38f, -local.z * .8f);
            local.x = Mathf.Clamp(local.x, -width, width);
            along = pivot + heading * local;
            return Sweep(pivot, along, out var next)
                ? Vector3.MoveTowards(pivot, along, Mathf.Max(0f, next.distance - .025f)) : along;
        }

        bool Sweep(Vector3 origin, Vector3 eye, out RaycastHit nearest)
        {
            nearest = default;
            Vector3 direction = eye - origin;
            float length = direction.magnitude;
            if (length < .001f) return false;
            direction /= length;
            bool found = _sceneryScene.IsValid() && _sceneryPhysics.IsValid() && _sceneryPhysics.SphereCast(origin, radius,
                direction, out nearest, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (found) length = nearest.distance;
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, _hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                var hit = _hits[i];
                if (hit.distance > length || hit.collider is CharacterController ||
                    hit.collider.GetComponentInParent<PlayerGrab>() ||
                    hit.collider.GetComponentInParent<Interaction.Grabbable>()) continue;
                nearest = hit;
                length = hit.distance;
                found = true;
            }
            return found;
        }
    }
}
