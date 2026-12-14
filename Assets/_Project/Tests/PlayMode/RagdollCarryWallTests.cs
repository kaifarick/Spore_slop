#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SporeSlop.Tests.PlayMode
{
    public class RagdollCarryWallTests
    {
        Scene _scene;
        GameObject _rescuer;
        Component _movement;
        Component _grab;
        Rigidbody _hips;
        Collider _wall;
        Collider[] _bones;
        CharacterJoint[] _joints;
        Vector3[] _previousCenters;
        float _maxStretch, _maxDepth, _previousStep;
        int _deepSteps, _longestDeepContact;
        bool _crossedWall;
        string _deepestBone;


        [UnityTest]
        public IEnumerator CarryIntoWallSlideAndRoundCorner() => CarryRoundCorner(-1f, 0.65f, interruptHold: false);

        [UnityTest]
        public IEnumerator CarryAlongThinWallAndInterruptHold() => CarryRoundCorner(1f, 0.15f, interruptHold: true);

        IEnumerator CarryRoundCorner(float side, float thickness, bool interruptHold)
        {
            _maxStretch = _maxDepth = 0f;
            _deepSteps = _longestDeepContact = 0;
            _crossedWall = false;
            _deepestBone = null;
            _previousStep = Time.captureDeltaTime;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            _scene = SceneManager.CreateScene("Carry wall regression");
            Vector3 origin = Vector3.right * 100f;
            var floor = Block("Floor", origin + Vector3.down * 0.5f, new Vector3(22f, 1f, 22f));
            _wall = Block("Wall", origin + new Vector3(side * (1.325f + thickness / 2f), 1.5f, 0f), new Vector3(thickness, 3f, 6f));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var victim = Spawn(prefab, origin + Vector3.up);
            var ragdoll = victim.GetComponent("PlayerRagdoll");
            var tuning = new SerializedObject(ragdoll);
            tuning.FindProperty("autoRecoverDelay").floatValue = 60f;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            ragdoll.GetType().GetMethod("EnterRagdoll").Invoke(ragdoll, new object[] { null });
            var avatar = victim.GetComponentInChildren<Animator>();
            _hips = avatar.GetBoneTransform(HumanBodyBones.Hips).GetComponent<Rigidbody>();
            _bones = _hips.GetComponentsInChildren<Collider>();
            _joints = _hips.GetComponentsInChildren<CharacterJoint>();
            var parts = _hips.GetComponentsInChildren<Rigidbody>();
            var freeDamping = System.Array.ConvertAll(parts, part => part.angularDamping);
            yield return new WaitForSeconds(1.25f);

            var start = _hips.position;
            start.y = 1f;
            _rescuer = Spawn(prefab, start + Vector3.back * 1.6f);
            _movement = _rescuer.GetComponent("PlayerMovement");
            _movement.GetType().GetMethod("SetCameraTransform").Invoke(_movement, new object[] { floor.transform });
            _grab = _rescuer.GetComponent("PlayerGrab");
            var interaction = _rescuer.GetComponent("PlayerInteraction");
            var currentTarget = interaction.GetType().GetProperty("CurrentTarget");
            Move(Vector2.up);
            for (int i = 0; i < 80 && (Transform)currentTarget.GetValue(interaction) != _hips.transform; i++)
                yield return new WaitForFixedUpdate();
            Interact();
            Assert.That(Held, Is.Not.Null, "The standing rescuer must reach the prone player.");
            Move(Vector2.zero);
            yield return new WaitForSeconds(1.25f);
            float restingRotation = 0f;
            for (int i = 0; i < 40; i++)
            {
                Quaternion previous = _hips.rotation;
                yield return new WaitForFixedUpdate();
                if (i >= 20)
                    restingRotation += Quaternion.Angle(previous, _hips.rotation);
            }
            var head = avatar.GetBoneTransform(HumanBodyBones.Head);
            Vector3 headFromWaist = head.position - _hips.position;
            _previousCenters = System.Array.ConvertAll(_bones, bone => bone.bounds.center);
            Move(Vector2.right * side);
            Bounds waistAtWall = default;
            for (int i = 0; i < 85; i++)
            {
                yield return new WaitForFixedUpdate();
                SampleContacts();
                if (i == 60)
                    waistAtWall = new Bounds(_hips.position, Vector3.zero);
                else if (i > 60)
                    waistAtWall.Encapsulate(_hips.position);
            }
            float bodyGap = float.PositiveInfinity;
            foreach (var bone in _bones)
            {
                float edge = side < 0f ? bone.bounds.min.x - _wall.bounds.max.x : _wall.bounds.min.x - bone.bounds.max.x;
                bodyGap = Mathf.Min(bodyGap, edge);
            }
            Assert.That(bodyGap, Is.LessThan(0.3f), "The carried body must be close enough to exercise the wall.");

            Vector3 atWall = _rescuer.transform.position;
            Move(new Vector2(side * 0.45f, 1f));
            for (int i = 0; i < 150 && _rescuer.transform.position.z < _wall.bounds.max.z + 0.9f; i++)
            {
                yield return new WaitForFixedUpdate();
                SampleContacts();
            }
            Move(Vector2.right * side);
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                SampleContacts();
            }
            Move(Vector2.zero);
            yield return new WaitForSeconds(0.4f);
            float gap = Vector3.Distance(_hips.position, _rescuer.transform.Find("Visual/HoldPoint").position);
            Debug.Log($"[WaistCarry] max joint separation={_maxStretch:F3}m, max wall overlap={_maxDepth:F3}m at {_deepestBone}, consecutive deep steps={_longestDeepContact}, settled waist travel under pressure={waistAtWall.size.magnitude:F3}m, resting hip rotation over 0.4 s={restingRotation:F1}deg, final waist gap={gap:F2}m, head relative to waist={headFromWaist:F2}");
            Assert.That(_rescuer.transform.position.z, Is.GreaterThan(atWall.z + 2f));
            Assert.That((_hips.position.x - _wall.transform.position.x) * side, Is.GreaterThan(thickness / 2f), "The body must follow the rescuer around the end of the wall.");
            Assert.That(Held, Is.Not.Null);
            if (interruptHold)
                ((Behaviour)_grab).enabled = false;
            else
                Interact();
            Assert.That(Held, Is.Null);
            float releaseY = _hips.position.y;
            yield return new WaitForSeconds(0.65f);
            Assert.That(_hips.position.y, Is.LessThan(releaseY - 0.15f), "The released waist must fall freely.");
            for (int i = 0; i < parts.Length; i++)
                Assert.That(parts[i].angularDamping, Is.EqualTo(freeDamping[i]), $"Free damping on {parts[i].name}.");
            Assert.That(_hips.GetComponentsInChildren<ConfigurableJoint>(), Is.Empty, "Both supports must release.");
            var holderController = _rescuer.GetComponent<CharacterController>();
            foreach (var bone in _bones)
                Assert.That(Physics.GetIgnoreCollision(holderController, bone), Is.False, $"Contact was not restored for {bone.name}.");
            Assert.That(waistAtWall.size.magnitude, Is.LessThan(0.10f), "Steady pressure must not shake the waist loose.");
            Assert.That(_maxDepth, Is.LessThan(0.06f), "A limb must not sink visibly into the wall.");
            Assert.That(_crossedWall, Is.False, "No bone center can pass through the wall face.");
            Assert.That(_longestDeepContact, Is.LessThan(3), "Limb penetration over 3 cm must resolve within two physics steps.");
            Assert.That(_maxStretch, Is.LessThan(0.04f), "Adjacent bones must stay joined under load.");
            Assert.That(gap, Is.LessThan(0.5f));
            Assert.That(headFromWaist.y, Is.GreaterThan(-0.05f), "The upper back must be supported.");
            Assert.That(restingRotation, Is.LessThan(32f), "The supported waist must settle without spinning in place.");
        }

        void SampleContacts()
        {
            float depth = 0f;
            for (int i = 0; i < _bones.Length; i++)
            {
                Collider bone = _bones[i];
                Vector3 center = bone.bounds.center;
                Vector3 travel = center - _previousCenters[i];
                _crossedWall |= _wall.bounds.Contains(center);
                if (travel.sqrMagnitude > 0.000001f)
                    _crossedWall |= _wall.Raycast(new Ray(_previousCenters[i], travel.normalized), out _, travel.magnitude);
                _previousCenters[i] = center;

                if (Physics.ComputePenetration(bone, bone.transform.position, bone.transform.rotation,
                        _wall, _wall.transform.position, _wall.transform.rotation, out _, out float distance))
                {
                    if (distance > _maxDepth && distance > depth)
                        _deepestBone = bone.name;
                    depth = Mathf.Max(depth, distance);
                }
            }
            _maxDepth = Mathf.Max(_maxDepth, depth);
            _deepSteps = depth > 0.03f ? _deepSteps + 1 : 0;
            _longestDeepContact = Mathf.Max(_longestDeepContact, _deepSteps);
            foreach (var joint in _joints)
            {
                var a = joint.transform.TransformPoint(joint.anchor);
                var b = joint.connectedBody.transform.TransformPoint(joint.connectedAnchor);
                _maxStretch = Mathf.Max(_maxStretch, Vector3.Distance(a, b));
            }
        }

        Component Held => (Component)_grab.GetType().GetProperty("Held").GetValue(_grab);
        void Interact() => _grab.GetType().GetMethod("Interact").Invoke(_grab, null);
        void Move(Vector2 direction) => _movement.GetType().GetMethod("SetMoveInput").Invoke(_movement, new object[] { direction, false });

        GameObject Spawn(GameObject prefab, Vector3 position)
        {
            var actor = Object.Instantiate(prefab, position, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(actor, _scene);
            ((Behaviour)actor.GetComponent("LocalPlayerInput")).enabled = false;
            return actor;
        }

        Collider Block(string name, Vector3 position, Vector3 size)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            SceneManager.MoveGameObjectToScene(block, _scene);
            block.transform.position = position;
            block.transform.localScale = size;
            return block.GetComponent<Collider>();
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            Time.captureDeltaTime = _previousStep;
            if (_scene.IsValid() && _scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
#endif
