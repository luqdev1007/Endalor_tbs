using System.Text;
using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.WorldMap.Input;
using Endalor.Core.Map;
using Endalor.Core.Map.Pathfinding;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Develop.Runtime.App.WorldMap.Ui
{
    /// <summary>
    /// Подсказка по клетке, пока зажата ПКМ: местность, стоимость, объект (если клетка исследована).
    /// Только читает Core — состояние не меняет.
    /// </summary>
    public sealed class TileTooltipView
    {
        private static readonly Vector2 CursorOffset = new Vector2(24f, -16f);

        private readonly MapPointer _pointer;
        private readonly Camera _camera;
        private readonly MapGridLayout _layout;
        private readonly MapSession _session;
        private readonly StringBuilder _text = new StringBuilder();

        private RectTransform _panel;
        private Text _label;
        private GridPos _shownCell;
        private bool _hasCell;

        public TileTooltipView(MapPointer pointer, Camera camera, MapGridLayout layout, MapSession session)
        {
            _pointer = pointer;
            _camera = camera;
            _layout = layout;
            _session = session;
        }

        public void Build(Canvas canvas)
        {
            _panel = RuntimeUi.CreatePanel(canvas.transform, "TileTooltip", new Color(0.08f, 0.08f, 0.1f, 0.92f));
            _panel.GetComponent<Image>().raycastTarget = false;
            RuntimeUi.Place(_panel, Vector2.zero, Vector2.zero, new Vector2(360f, 110f));
            _panel.pivot = new Vector2(0f, 1f);

            _label = RuntimeUi.CreateText(_panel, "Text", string.Empty, 22, TextAnchor.UpperLeft);
            _label.rectTransform.offsetMin = new Vector2(14f, 10f);
            _label.rectTransform.offsetMax = new Vector2(-14f, -10f);

            _panel.gameObject.SetActive(false);
        }

        public void Tick()
        {
            bool show = _pointer.IsAvailable && _pointer.IsRightHeld && !_pointer.IsOverUi
                        && _layout.TryRaycastCell(_camera.ScreenPointToRay(_pointer.Position), out GridPos cell)
                        && SetCell(cell);

            _panel.gameObject.SetActive(show);

            if (show)
                PlaceAtCursor();
            else
                _hasCell = false;
        }

        private bool SetCell(GridPos cell)
        {
            if (_hasCell && cell == _shownCell)
                return true;

            _shownCell = cell;
            _hasCell = true;
            _label.text = Describe(cell);
            return true;
        }

        private string Describe(GridPos cell)
        {
            _text.Clear();

            if (!_session.IsExplored(cell))
                return "Не исследовано";

            TerrainType terrain = _session.Map.GetTerrain(cell);
            _text.Append(TerrainNames.Of(terrain)).Append('\n');

            if (TerrainRules.IsPassable(terrain))
                _text.Append("Стоимость: ").Append(MovementRules.GetStepCost(terrain, false))
                    .Append(" (по диагонали ").Append(MovementRules.GetStepCost(terrain, true)).Append(')');
            else
                _text.Append("Непроходимо");

            MapObject mapObject = _session.GetVisibleObjectAt(cell);
            if (mapObject != null)
                _text.Append('\n').Append(TerrainNames.Of(mapObject.Type)).Append(": ").Append(mapObject.Amount);

            return _text.ToString();
        }

        private void PlaceAtCursor()
        {
            var canvasRect = (RectTransform)_panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, _pointer.Position, null, out Vector2 local);
            Vector2 position = local + canvasRect.rect.size * 0.5f + CursorOffset;

            // Не выходить за правый и нижний край экрана.
            Vector2 size = _panel.sizeDelta;
            position.x = Mathf.Min(position.x, canvasRect.rect.width - size.x);
            position.y = Mathf.Max(position.y, size.y);
            _panel.anchoredPosition = position;
        }
    }
}
