using SporeSlop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SporeSlop.NetworkPlay
{
    // Project the public count outside the rim. Only the local player's choice is ever raised.
    internal sealed class ClutchLabels : System.IDisposable
    {
        readonly NetworkPlayerView _view;
        readonly Transform _nest;
        readonly int[] _counts;
        readonly Tag[] _tags;
        readonly Rect[] _bodies;
        RectTransform _root;
        bool _visible;
        sealed class Tag
        {
            public RectTransform Box, Player, Thread;
            public Vector3 Edge;
            public Text Label, Name;
            public NetworkGenes Owner;
            public int Count;
        }

        public ClutchLabels(NetworkPlayerView view, Transform nest, int[] counts)
        {
            _view = view;
            _nest = nest;
            _counts = counts;
            _tags = new Tag[counts.Length];
            _bodies = new Rect[counts.Length];
        }

        public bool Visible
        {
            set
            {
                if (_visible == value) return;
                _visible = value;
                if (value)
                {
                    if (!_root)
                    {
                        _root = PlaytestUI.Box(_view.Hud.transform, "Clutches", 0, 0, 0, 0, Color.clear);
                        _root.SetAsFirstSibling();
                    }
                    Canvas.preWillRenderCanvases += Draw;
                }
                else Canvas.preWillRenderCanvases -= Draw;
                if (_root) _root.gameObject.SetActive(value);
            }
        }

        RectTransform Badge(string title, int width, Color tint, out Text label)
        {
            var box = PlaytestUI.Box(_root, title, 0, 0, width, 26, new Color(.05f,.105f,.11f,.94f));
            box.GetComponent<Image>().raycastTarget = false;
            label = PlaytestUI.Label(box, "", 0, 0, width, 17, tint);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.fontStyle = FontStyle.Bold;
            return box;
        }

        Tag Create(int mark)
        {
            var tag = new Tag();
            var color = NestShells.Accent(mark);
            tag.Edge = NestShells.Sector(mark) * new Vector3(0, .28f, 1.48f);
            tag.Box = Badge($"Place {mark}", 100, color, out tag.Label);
            tag.Thread = PlaytestUI.Box(tag.Box, "Thread", 0, 0, 1, 2, color);
            tag.Thread.GetComponent<Image>().raycastTarget = false;
            tag.Player = Badge($"Player {mark}", 76, color, out tag.Name);
            return tag;
        }

        void Draw()
        {
            if (!_root || !_nest || !_view || !_view.ShowClutches) return;
            Vector2 size = ((RectTransform)_view.Hud.transform).rect.size;
            _nestInfo = BoundsOf(_view.Hud.NestPanel);
            _actionInfo = BoundsOf(_view.Hud.ActionPanel);
            Project(_nest.position + Vector3.up * .28f, size, out var centre);
            for (int i = 1; i < _bodies.Length; i++)
            {
                var player = _view.Clutches[i];
                _bodies[i] = default;
                if (!player || !Project(player.transform.position, size, out var middle)) continue;
                Project(player.transform.position + Vector3.up * 1.07f, size, out var top);
                Project(player.transform.position - Vector3.up * 1.07f, size, out var feet);
                float radius = (top.y - feet.y) * .22f;
                _bodies[i] = Rect.MinMaxRect(middle.x - radius, feet.y, middle.x + radius, top.y);
            }
            for (int i = 1; i < _tags.Length; ++i)
            {
                var owner = _view.Clutches[i];
                var tag = _tags[i];
                if (!owner)
                {
                    if (tag != null)
                    {
                        tag.Box.gameObject.SetActive(false);
                        tag.Player.gameObject.SetActive(false);
                    }
                    continue;
                }
                tag ??= _tags[i] = Create(i);
                if (tag.Owner != owner || tag.Count != _counts[i])
                {
                    tag.Owner = owner;
                    tag.Count = _counts[i];
                    tag.Name.text = $"Игрок {owner.OwnerClientId}";
                    tag.Label.text = $"{(owner.IsLocalPlayer ? "Вы" : tag.Name.text)}  ·  {tag.Count}";
                    tag.Box.sizeDelta = new Vector2(tag.Label.preferredWidth + 18, 26);
                    tag.Player.sizeDelta = new Vector2(tag.Name.preferredWidth + 14, 26);
                }

                bool show = Project(_nest.TransformPoint(tag.Edge), size, out var edge);
                if (show) Place(tag, i, edge, centre, size);
                else tag.Box.gameObject.SetActive(false);
                // Match a friend's marker to the number already displayed in their HUD.
                Vector2 name = default;
                bool nearby = show && !owner.IsLocalPlayer &&
                    (owner.transform.position - _nest.position).sqrMagnitude <= 25f &&
                    Project(owner.transform.position + Vector3.up * 1.22f, size, out name) &&
                    name.y < size.y * .5f - 105 &&
                    !_nestInfo.Overlaps(new Rect(name - tag.Player.sizeDelta * .5f, tag.Player.sizeDelta));
                tag.Player.gameObject.SetActive(nearby);
                if (nearby) tag.Player.anchoredPosition = name;
            }
        }

        Rect _nestInfo, _actionInfo;

        Rect BoundsOf(RectTransform panel)
        {
            if (!panel.gameObject.activeSelf) return default;
            var rect = panel.rect;
            rect.position += (Vector2)_root.InverseTransformPoint(panel.position);
            return rect;
        }

        // Keep text beyond the eggs even when looking across the nest at a shallow angle.
        void Place(Tag tag, int mark, Vector2 edge, Vector2 centre, Vector2 size)
        {
            Vector2 half = tag.Box.sizeDelta * .5f;
            Vector2 dir = edge - centre;
            dir.y *= 2f;
            dir.Normalize();
            Vector2 pos = edge + Vector2.Scale(dir, half + new Vector2(26, 36));
            // Text on another body reads as that player's name. Prefer the gap below
            // their feet for the two side sectors and keep the far sector above the rim.
            foreach (var body in _bodies)
            {
                if (body.width <= 0 || !body.Overlaps(new Rect(pos - half, tag.Box.sizeDelta))) continue;
                float below = body.yMin - half.y - 7;
                float above = body.yMax + half.y + 7;
                if (dir.y < .45f && edge.y - below < 180 && below > -size.y * .5f + 20)
                {
                    pos.y = below;
                    if (Mathf.Abs(dir.x) > .85f) pos.x = edge.x + dir.x * 17;
                }
                else if (dir.y > 0 && above - edge.y < 115 && above < size.y * .5f - 100)
                    pos.y = above;
                else
                    pos.x = body.center.x + Mathf.Sign(pos.x - body.center.x) * (body.width * .5f + half.x + 4);
            }
            for (int i = 1; i < mark; i++)
            {
                var previous = _tags[i]?.Box;
                if (!previous || !previous.gameObject.activeSelf) continue;
                Vector2 delta = pos - previous.anchoredPosition;
                if (Mathf.Abs(delta.x) < half.x + previous.sizeDelta.x * .5f + 3 && Mathf.Abs(delta.y) < 31)
                    pos.y = previous.anchoredPosition.y + Mathf.Sign(delta.y) * 31;
            }
            pos.x = Mathf.Clamp(pos.x, -size.x * .5f + half.x + 6, size.x * .5f - half.x - 6);
            pos.y = Mathf.Clamp(pos.y, -size.y * .5f + 20, size.y * .5f - 100);
            var box = new Rect(pos - half, tag.Box.sizeDelta);
            if (_nestInfo.width > 0 && _nestInfo.Overlaps(box)) pos.y = _nestInfo.yMin - half.y - 6;
            if (_actionInfo.width > 0 && _actionInfo.Overlaps(box)) pos.y = _actionInfo.yMax + half.y + 6;
            tag.Box.gameObject.SetActive(true);
            tag.Box.anchoredPosition = pos;
            var line = edge - pos;
            float margin = Mathf.Max(Mathf.Abs(line.x) / half.x, Mathf.Abs(line.y) / half.y);
            tag.Thread.gameObject.SetActive(margin > 1);
            if (margin <= 1) return;
            tag.Thread.anchoredPosition = line * (.5f + .5f / margin);
            tag.Thread.sizeDelta = new Vector2(line.magnitude * (1f - 1f / margin), 2f);
            tag.Thread.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
        }

        bool Project(Vector3 world, Vector2 size, out Vector2 position)
        {
            Vector3 p = _view.Output.WorldToViewportPoint(world);
            position = new Vector2((p.x - .5f) * size.x, (p.y - .5f) * size.y);
            return p.z > 0 && p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1;
        }

        public void Dispose()
        {
            Visible = false;
            if (_root) Object.Destroy(_root.gameObject);
        }
    }
}
