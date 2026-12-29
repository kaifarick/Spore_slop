using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.NetworkPlay
{
    // One local cursor. The host checks the same footprint and the version that was previewed.
    internal sealed class NestPlacement
    {
        readonly NetworkGenes _actor;
        readonly ForageRoute _route;
        readonly NetworkPlayerView _view;
        readonly NestSite _site;
        uint _revision;
        ulong _item;
        Vector3 _point;
        NestSite.Reason _reason;
        float _nextSample, _until;
        string _warning;
        (int metres, int side, NestStage stage, bool close) _last;
        string _bearing;
        float _nextSearch;
        uint _searchVersion;
        string _guide;
        static readonly string[] Directions = { "вперёд", "вправо", "справа", "сзади справа",
            "сзади", "сзади слева", "слева", "влево" };

        internal NestPlacement(NetworkGenes actor, ForageRoute route)
        {
            _actor = actor;
            _route = route;
            _view = route.GetComponent<NetworkPlayerView>();
            _site = route.GetComponent<NestSite>();
        }

        internal bool Active { get; private set; }
        internal string Message => Time.time < _until ? _warning : null;

        internal void Reject(string text)
        {
            _warning = text;
            _until = Time.time + 1.4f;
        }

        internal void Cancel()
        {
            if (!Active) return;
            Active = false;
            if (_route && _route.Build && _site) _site.Apply(_route.Build.State);
        }

        internal void Use()
        {
            var build = _route.Build;
            if (!build || build.Ready) return;
            if (Active)
            {
                if (_revision != build.State.Revision || _item != _actor.Supply) { Cancel(); return; }
                if (_reason != NestSite.Reason.Clear) return;
                Cancel();
                _actor.BuildRpc(_item, _revision, _point);
            }
            else if (!build.Started)
            {
                _until = 0;
                _revision = build.State.Revision;
                _item = _actor.Supply;
                Active = true;
                Sample();
            }
            else if (_route.InRange(_actor.transform.position))
                _actor.BuildRpc(_actor.Supply, build.State.Revision, build.State.Point);
        }

        internal void Tick()
        {
            if (!Active) return;
            if (!_route.Build || _route.Build.State.Revision != _revision || _item != _actor.Supply ||
                !_view.AcceptsInput || _actor.Prompt.Action == NestAction.Choosing)
            {
                Cancel();
                return;
            }
            if (Time.unscaledTime >= _nextSample) Sample();
        }

        Vector3 Forward()
        {
            var flat = _view.WorldDirection(Vector2.up);
            return new Vector3(flat.x, 0, flat.y);
        }

        void Sample()
        {
            var at = _actor.transform.position;
            var target = at - Vector3.up + Forward() * _site.Reach;
            _reason = _site.Check(at, target, out _point);
            _site.Preview(_point, _reason == NestSite.Reason.Clear);
            _nextSample = Time.unscaledTime + .065f;
        }

        internal string Locate()
        {
            if (Keyboard.current?.nKey.isPressed != true || !_view.AcceptsInput || !_route.Build) return null;
            var build = _route.Build;
            if (build.Ready) return Destination();
            if (_searchVersion == build.State.Revision && Time.unscaledTime < _nextSearch) return _guide;
            _nextSearch = Time.unscaledTime + .2f;
            _searchVersion = build.State.Revision;
            // Only search while N is held. A friend carrying a piece is also a valid landmark.
            Vector3 at = _actor.transform.position;
            NestSupply fork = null, grass = null;
            foreach (var obj in _actor.NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (!obj.TryGetComponent<NestSupply>(out var item) || item.Kind == build.State.Stage) continue;
                if (item.Kind == NestStage.Fork) fork = Nearer(fork, item);
                else grass = Nearer(grass, item);
            }
            NestSupply Nearer(NestSupply a, NestSupply b) => !a ||
                (b.transform.position - at).sqrMagnitude < (a.transform.position - at).sqrMagnitude ? b : a;
            string Find(NestSupply item, string title)
            {
                if (!item) return "";
                if (_actor.Supply == item.NetworkObjectId) return title + " в лапах";
                var delta = item.transform.position - at;
                return $"{title} {Directions[Side(delta)]} {Mathf.CeilToInt(delta.magnitude)} м";
            }
            return _guide = build.Started
                ? Destination() + "\n" + (fork ? Find(fork, "Ветка") : Find(grass, "Трава"))
                : Find(fork, "Ветка") + "   ·   " + Find(grass, "Трава") + "\nE  Взять материал     Q  Выбрать место";
        }

        int Side(Vector3 delta)
        {
            delta.y = 0;
            return (Mathf.RoundToInt(Vector3.SignedAngle(Forward(), delta, Vector3.up) / 45f) + 8) % 8;
        }

        internal string Destination()
        {
            var build = _route.Build;
            if (!build || !build.Started) return "Нет гнезда  ·  Нужны ветка и трава";
            var delta = build.State.Point - _actor.transform.position;
            delta.y = 0;
            int side = Side(delta);
            var key = (Mathf.CeilToInt(delta.magnitude), side, build.State.Stage, _route.InRange(_actor.transform.position));
            if (_last == key && _bearing != null) return _bearing;
            _last = key;
            string what = build.Ready ? "Гнездо" : "Основа гнезда";
            return _bearing = _last.close
                ? what + "  ·  Вы на месте" : $"{what}  ·  {Directions[side]}  ·  {_last.metres} м";
        }

        internal string Hint(NestStage material)
        {
            var build = _route.Build;
            if (!build || build.Ready) return "Гнездо готово  ·  E отпустить";
            if (Active)
                return _reason == NestSite.Reason.Clear ?
                    "Q  ·  Заложить гнездо\n<size=17>Мышь  Направление     G  Отмена</size>" :
                    NestSite.Explain(_reason) + "\n<size=17>Смените место     G  Отмена</size>";
            if (!build.Started)
                return material == NestStage.Grass ? "Пучок травы\nQ  ·  Выбрать место" : "Развилка\nQ  ·  Выбрать место";
            if (material == build.State.Stage)
                return material == NestStage.Fork ? "Ветка уже есть  ·  Нужна трава" : "Трава уже есть  ·  Нужна ветка";
            return build.CanFinish(_actor.transform.position, material)
                ? "Q  ·  Завершить гнездо" : Destination();
        }
    }
}
