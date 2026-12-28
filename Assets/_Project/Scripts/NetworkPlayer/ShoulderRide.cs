using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // After both motors and the animation bridge, before the final skin palette.
    [DefaultExecutionOrder(220), DisallowMultipleComponent]
    public sealed class ShoulderRide : NetworkBehaviour
    {
        enum Phase : byte { Free, Offering, Invited, Carrier, Passenger }
        struct Link : INetworkSerializeByMemcpy
        {
            public ulong Other;
            public uint Token;
            public Phase Role;
        }

        [SerializeField, Min(.8f)] float reach = 1.55f;
        [SerializeField, Min(.5f)] float offerSeconds = 2.2f;
        [SerializeField, Range(.5f, 1f)] float loadedSpeed = .8f;
        [SerializeField, Range(0f, 4f)] float stepOffSpeed = 2.25f;
        [SerializeField] Vector2 seat = new(.7f, .57f); // rear clearance and height above the lower root

        readonly NetworkVariable<Link> _link = new();
        readonly NetworkVariable<Vector2> _lean = new();
        PlayerMovement _motor;
        NetworkGenes _genes;
        PlayerGrab _grab;
        ShoulderRide _partner;
        ShoulderPose _pose;
        RideClearance _space;
        uint _serial;
        float _until, _retry;
        bool _jumpOff;

        public bool Carrying => _link.Value.Role == Phase.Carrier;
        public bool Riding => _link.Value.Role == Phase.Passenger;
        public bool Paired => Carrying || Riding;
        internal float LoadedSpeed => loadedSpeed;
        internal string Hint => _link.Value.Role switch
        {
            Phase.Offering => "Ждём напарника    ·    T отменить",
            Phase.Invited => "T    ·    Забраться на плечи",
            Phase.Carrier => "T    ·    Спустить напарника",
            Phase.Passenger => "WASD · Наклон\nПробел · Спрыгнуть",
            _ => null
        };

        public override void OnNetworkSpawn()
        {
            _motor = GetComponent<PlayerMovement>();
            _genes = GetComponent<NetworkGenes>();
            _grab = GetComponent<PlayerGrab>();
            _pose = new ShoulderPose(GetComponentInChildren<Animator>());
            if (!IsServer) return;
            _space = new RideClearance(GetComponent<CharacterController>());
            _motor.Impact += Impact;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
            {
                _motor.Impact -= Impact;
                Interrupt();
            }
            _partner = null;
        }

        void OnDisable() => Interrupt();

        ShoulderRide Resolve(ulong id) =>
            NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var item)
                ? item.GetComponent<ShoulderRide>() : null;

        // Bind a press to the player and gesture actually seen. Two crossing offers
        // or a late cancel must never act as an acceptance.
        internal void Press()
        {
            if (!IsSpawned || !IsOwner) return;
            var seen = _link.Value;
            if (seen.Role == Phase.Free)
            {
                float best = float.NegativeInfinity;
                foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
                {
                    if (obj == NetworkObject || !obj.TryGetComponent<ShoulderRide>(out var other) ||
                        other._link.Value.Role != Phase.Free) continue;
                    Vector3 delta = other.transform.position - transform.position;
                    float aim = Vector3.Dot(_motor.Facing * Vector3.forward, delta.normalized);
                    float score = aim - .28f * delta.magnitude;
                    if (aim < .3f || score <= best || delta.sqrMagnitude > reach * reach) continue;
                    best = score;
                    seen.Other = obj.NetworkObjectId;
                }
                if (float.IsNegativeInfinity(best)) return;
            }
            PressRpc(seen);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void PressRpc(Link seen)
        {
            var now = _link.Value;
            if (!isActiveAndEnabled || seen.Role != now.Role || seen.Token != now.Token) return;
            if (now.Role == Phase.Free)
            {
                if (Time.time < _retry || !Ready) return;
                var other = Resolve(seen.Other);
                if (!other || other == this || other._link.Value.Role != Phase.Free || !CanMeet(other)) return;
                if (Vector3.Dot(_motor.Facing * Vector3.forward,
                    (other.transform.position - transform.position).normalized) < .15f) return;
                _until = Time.time + offerSeconds;
                _retry = _until + .65f;
                _partner = other;
                other._partner = this;
                SetPair(Phase.Offering, Phase.Invited, ++_serial);
            }
            else if (seen.Other == now.Other && _partner)
            {
                if (now.Role == Phase.Invited) _partner.Board();
                else if (now.Role == Phase.Offering || now.Role == Phase.Carrier) Interrupt();
            }
            GetComponent<NetworkPlayerVitals>().Activity();
        }

        bool Available => isActiveAndEnabled && IsSpawned && _genes.Alive && _grab.isActiveAndEnabled &&
            !_grab.Log && !_grab.Held && !_grab.ReadyToCatch && _genes.Prompt.Action != NestAction.Choosing;
        bool Ready => Available && _motor.StableForRide;
        bool CanMeet(ShoulderRide other)
        {
            if (!Ready || !other.Ready) return false;
            var delta = other.transform.position - transform.position;
            return Mathf.Abs(delta.y) < .55f && delta.sqrMagnitude <= reach * reach &&
                _space.Visible(other.transform);
        }

        Vector3 Seat => transform.position + _motor.Facing * new Vector3(0, seat.y, -seat.x);

        void SetPair(Phase own, Phase guest, uint token)
        {
            _link.Value = new Link { Other = _partner.NetworkObjectId, Token = token, Role = own };
            _partner._link.Value = new Link { Other = NetworkObjectId, Token = token, Role = guest };
        }

        void Board()
        {
            if (_link.Value.Role != Phase.Offering || !_partner || Time.time >= _until ||
                !CanMeet(_partner) || !_space.CanBoard(_partner.transform, Seat))
            {
                Interrupt();
                return;
            }
            SetPair(Phase.Carrier, Phase.Passenger, _link.Value.Token);
            _partner._motor.BoardShoulders();
            Follow();
        }

        void Follow()
        {
            var rider = _partner._motor;
            rider.FollowShoulders(Seat, _motor.Facing);
            Vector3 input = rider.CarryInput;
            _lean.Value = new Vector2(input.x, input.z);
        }

        internal void RequestJumpOff() => _jumpOff = true;

        void Update()
        {
            if (!IsSpawned || !IsServer || _link.Value.Role == Phase.Free) return;
            if (!_partner || !_partner.Available || !Available)
            {
                Interrupt();
                return;
            }
            if (_link.Value.Role == Phase.Offering)
            {
                if (Time.time >= _until || !CanMeet(_partner)) Interrupt();
                return;
            }
            if (!Carrying) return;
            // Keep the previous clear seat if a turn, step or low roof would trap the rider.
            if (!_space.CanFollow(_partner.transform.position, Seat))
            {
                Separate(false, false);
                return;
            }
            Follow();
            if (_partner._jumpOff) Separate(true, false);
        }

        void Impact(ImpactKind kind, Vector3 direction, float strength)
        {
            if (kind is ImpactKind.Stumble or ImpactKind.Toss || kind == ImpactKind.Prop && strength >= .85f)
                Interrupt();
        }

        internal void Interrupt()
        {
            if (!_motor || !IsServer || _link.Value.Role == Phase.Free) return;
            if ((Riding || _link.Value.Role == Phase.Invited) && _partner)
                _partner.Separate(false, false);
            else
                Separate(false, Carrying);
        }

        void Separate(bool jump, bool putDown)
        {
            var guest = _partner;
            bool seated = Carrying;
            _partner = null;
            _link.Value = default;
            _lean.Value = default;
            if (!guest) return;
            guest._partner = null;
            guest._jumpOff = false;
            guest._link.Value = default;
            if (!seated) return;
            Vector3 position = guest.transform.position;
            if (jump)
                position = _space.JumpStart(position, _motor.Facing, guest._motor.CarryInput);
            else if (putDown && _motor.IsGrounded)
                position = _space.Dismount(position, _motor.Facing);
            guest._motor.LeaveShoulders(position, _motor.TravelVelocity, jump, stepOffSpeed);
        }

        void LateUpdate()
        {
            if (!IsSpawned || _pose == null) return;
            if (Carrying && !IsServer && (!_partner || _partner.NetworkObjectId != _link.Value.Other))
                _partner = Resolve(_link.Value.Other);
            bool together = Carrying && _partner && _partner.Riding && _partner._link.Value.Other == NetworkObjectId;
            if (!Riding)
                _pose.Apply(_link.Value.Role == Phase.Offering, together ? _partner._pose : null, _lean.Value);
        }
    }
}
