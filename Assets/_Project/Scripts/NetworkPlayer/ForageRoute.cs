using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace SporeSlop.NetworkPlay
{
    [RequireComponent(typeof(NetworkManager))]
    public sealed class ForageRoute : MonoBehaviour
    {
        [SerializeField] Transform nest;
        [SerializeField, Min(0.1f)] float radius = 1.65f;
        [SerializeField, Min(1)] int goal = 1;
        [SerializeField] Text objective;
        [SerializeField] Text guidance;
        [SerializeField] RectTransform bearing;
        [SerializeField] Camera view;
        [SerializeField] GameObject[] stored;
        [SerializeField] IslandBrook brook;
        [SerializeField] Transform habitats;
        public Transform Habitats => habitats;

        NetworkManager _network;
        int _shown = -1;
        float _noticeUntil;
        internal NetworkForage Run { get; set; }
        internal WetClay Clay => Run ? Run.Clay : null;
        internal NetworkNest Nest { get; set; }
        internal NestBuild Build { get; set; }
        internal Transform NestPoint => nest;
        internal IslandBrook Brook => brook;
        public int Goal => goal;

        void Awake() => _network = GetComponent<NetworkManager>();

        internal bool AtNest(Vector3 position) => (Build ? Build.Ready : isActiveAndEnabled) && InRange(position);

        internal bool InRange(Vector3 position)
        {
            Vector3 offset = position - nest.position;
            return offset.y > 0f && offset.y < 1.75f &&
                   offset.x * offset.x + offset.z * offset.z <= radius * radius;
        }

        void LateUpdate()
        {
            var player = _network.LocalClient?.PlayerObject;
            bool playing = Run != null && player != null && _network.IsConnectedClient;
            var panel = objective.transform.parent.gameObject;
            if (panel.activeSelf != playing)
                panel.SetActive(playing);
            int count = playing ? Run.Delivered : 0;
            if (_shown != count)
            {
                _noticeUntil = _shown >= 0 && count > _shown ? Time.time + 2.5f : 0f;
                _shown = count;
                for (int i = 0; i < stored.Length; i++)
                    stored[i].SetActive(i < count);
                objective.text = $"СОЛЯНАЯ БУХТА     {count} / {goal}";
            }
            if (!playing)
                return;

            var fruit = Run.Target;
            if (count >= goal || fruit == null)
            {
                guidance.text = count >= goal ? "Вылазка завершена" : "Семя созревает";
                bearing.gameObject.SetActive(false);
                return;
            }

            var position = player.transform.position;
            bool carried = fruit.HolderClientId != NetworkGrabbable.NoHolder;
            bool mine = fruit.HolderClientId == player.OwnerClientId;
            bool deposit = mine && AtNest(position);
            Vector3 delta = (carried ? nest.position : fruit.transform.position) - position;
            delta.y = 0f;
            int distance = Mathf.CeilToInt(delta.magnitude);
            bearing.gameObject.SetActive(!deposit && distance > 1);
            float angle = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg - view.transform.eulerAngles.y;
            bearing.localRotation = Quaternion.Euler(0, 0, -angle);

            guidance.text = deposit ? "E   Сдать семя в гнездо" :
                Time.time < _noticeUntil ? "Семя в гнезде! Ещё одно" :
                mine ? $"В гнездо   ·   {distance} м" :
                carried ? $"Помоги донести   ·   {distance} м" :
                distance <= 1 && player.GetComponent<PlayerInteraction>().DetectInteractable() == fruit.transform
                    ? "E   Поднять семя" : $"Янтарное семя   ·   {distance} м";
        }
    }
}
