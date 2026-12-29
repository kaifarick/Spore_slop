using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One network identity survives eating, every pass and the crab's trip.
    [RequireComponent(typeof(NetworkGrabbable), typeof(MeshCollider))]
    public sealed class SaltNut : NetworkBehaviour
    {
        enum Form : byte { Bud, Nut, Shell, InClaws }
        readonly NetworkVariable<Form> _form = new();
        [SerializeField] GameObject whole, half;
        [SerializeField] Mesh nutHull, shellHull;
        // The carry clip curls the two hands differently. Seat the fingers on
        // the nut's ribs, then support the narrower shell under its lip.
        [SerializeField] GripOffsets nutGrip = new()
        {
            left = new Vector3(.072f, .006f, .024f),
            right = new Vector3(-.022f, .002f, .022f)
        };
        [SerializeField] GripOffsets shellGrip = new()
        {
            left = new Vector3(.098f, .035f, .042f),
            right = new Vector3(-.028f, .045f, .032f)
        };
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip crunch, knock, thud;
        [SerializeField, Min(1)] int nutrition = 35;
        [SerializeField, Min(.1f)] float ripenSeconds = 1.15f;
        [SerializeField, Min(.01f)] float shellMass = .32f;
        [SerializeField, Min(.1f)] float knockSpeed = 1.1f;

        Grabbable _prop;
        MeshCollider _shape;
        ShoreReactions _reactions;
        float _grewAt, _lastHit, _restSince;
        bool _called;
        Vector3 _release, _pilePosition;
        public bool IsShell => _form.Value == Form.Shell || InClaws;
        public bool InClaws => _form.Value == Form.InClaws;
        internal bool Falling { get; private set; }
        public bool Ripe => _form.Value == Form.Nut;
        internal bool Available => _form.Value == Form.Shell && !_prop.IsHeld && !_prop.Body.isKinematic;
        internal bool CanRetire(float timeout) =>
            Available && _prop.Body.IsSleeping() && Time.time - _restSince > timeout;
        internal bool OnPile { get; private set; }

        public override void OnNetworkSpawn()
        {
            _prop = GetComponent<Grabbable>();
            _shape = GetComponent<MeshCollider>();
            _grewAt = Time.time;
            _form.OnValueChanged += Display;
            Display(_form.Value, _form.Value);
            if (IsServer) _prop.HolderChanged += OnGrip;
        }

        public override void OnNetworkDespawn()
        {
            _form.OnValueChanged -= Display;
            if (IsServer) _prop.HolderChanged -= OnGrip;
        }

        void OnGrip(PlayerGrab holder, bool thrown)
        {
            Falling = false;
            OnPile = false;
            _called = false;
            _restSince = Time.time;
        }

        internal void Plant(ShoreReactions reactions, Vector3 velocity)
        {
            _reactions = reactions;
            _release = velocity;
        }

        internal void Detach()
        {
            _form.Value = Form.Nut;
            Falling = true;
            _prop.Body.linearVelocity = _release;
            _prop.Body.angularVelocity = Vector3.Cross(Vector3.up, _release) * 2f;
        }

        void Display(Form previous, Form current)
        {
            bool shell = IsShell;
            whole.SetActive(!shell);
            half.SetActive(shell);
            var fixedPose = current == Form.Bud || InClaws;
            _shape.sharedMesh = shell ? shellHull : nutHull;
            if (shell) _prop.Body.mass = shellMass;
            _prop.FitGrip(shell ? shellGrip : nutGrip);
            if (current != Form.Bud) whole.transform.localScale = Vector3.one;
            if (IsServer)
            {
                _prop.SetKinematic(fixedPose || _prop.IsHeld);
                _shape.enabled = !_prop.Body.isKinematic;
            }
            else
                _shape.enabled = !fixedPose && GetComponent<NetworkGrabbable>().HolderClientId == NetworkGrabbable.NoHolder;
            if (previous == Form.Nut && current == Form.Shell)
                sound.PlayOneShot(crunch);
        }

        void Update()
        {
            if (!IsSpawned || _form.Value != Form.Bud) return;
            float age = (Time.time - _grewAt) / ripenSeconds;
            whole.transform.localScale = Vector3.one * Mathf.SmoothStep(.15f, 1f, age);
            if (IsServer && age >= 1f)
            {
                _form.Value = Form.Nut;
                _prop.Body.linearVelocity = _release;
            }
        }

        bool Open(PlayerGrab grab)
        {
            if (!IsSpawned || !IsServer || !Ripe || !grab.isActiveAndEnabled ||
                _prop.Holder != grab || grab.Held != _prop) return false;
            _form.Value = Form.Shell;
            return true;
        }

        internal bool TryFeed(PlayerGrab grab, PlayerInteraction interaction)
        {
            if (!Ripe || !IsServer || interaction.gameObject != grab.gameObject) return false;
            var animal = interaction.FindAnimal(true);
            if (!animal || !Open(grab)) return false;
            animal.Eat(grab.transform.position);
            return true;
        }

        internal bool TryEat(PlayerGrab grab, CreatureVitals vitals)
        {
            if (vitals.gameObject != grab.gameObject || !Open(grab)) return false;
            vitals.AdjustSatiety(nutrition);
            return true;
        }

        // Recheck the state at contact. No claim is made during approach.
        internal bool Take()
        {
            if (!Available) return false;
            _prop.SetHolder(null);
            _form.Value = Form.InClaws;
            return true;
        }

        internal void Carry(Vector3 position, Quaternion rotation)
        {
            _prop.Body.position = position;
            _prop.Body.rotation = rotation;
        }

        internal void PutDown(Vector3 position, bool pile)
        {
            Falling = false;
            if (_prop.IsHeld) _prop.Holder.ForceRelease();
            _prop.SetHolder(null);
            OnPile = pile;
            _pilePosition = position;
            _called = pile;
            if (InClaws) _form.Value = Form.Shell;
            Carry(position, Quaternion.identity);
            _prop.Body.linearVelocity = Vector3.zero;
            _prop.Body.angularVelocity = Vector3.zero;
            GetComponent<NetworkTransform>().Teleport(position, Quaternion.identity, transform.localScale);
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || !Available) return;
            if (OnPile && (_prop.Body.position - _pilePosition).sqrMagnitude > .25f)
                OnPile = false;
            if (_prop.Body.linearVelocity.sqrMagnitude > .09f)
                _restSince = Time.time;
            else if (Time.time - _restSince > .55f)
                _called = false;
        }

        void OnCollisionEnter(Collision hit)
        {
            if (Falling && IsServer && hit.contactCount > 0)
            {
                Falling = false;
                var normal = hit.GetContact(0).normal;
                if (normal.y > .45f && hit.collider.TryGetComponent(out PlayerMovement player))
                {
                    float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, normal));
                    player.HitByProp(player.Facing * Vector3.back, speed);
                    ImpactRpc(false);
                }
            }
            if (!IsSpawned || !IsServer || _reactions == null || hit.contactCount == 0 ||
                hit.rigidbody != null || hit.collider is CharacterController || Time.time < _lastHit + .19f)
                return;
            var contact = hit.GetContact(0);
            if (contact.normal.y < .65f || Mathf.Abs(Vector3.Dot(hit.relativeVelocity, contact.normal)) < knockSpeed)
                return;
            _lastHit = Time.time;
            bool stone = Available && _reactions.ShellLanded(contact.point, !_called);
            if (stone) _called = true;
            ImpactRpc(stone);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ImpactRpc(bool stone) => sound.PlayOneShot(stone ? knock : thud);
    }
}
