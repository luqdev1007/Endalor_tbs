using System;
using System.Collections.Generic;
using _Project.Develop.Runtime.App.Common;
using _Project.Develop.Runtime.App.Navigation;
using Endalor.Core.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Events;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// HUD карты: день, полоса очков хода, золото, «Конец дня», «В меню», подсказка по управлению.
    /// Значения читает из MapState по событиям ядра; «Конец дня» — EndDayCommand.
    /// </summary>
    public sealed class WorldMapHud : IDisposable
    {
        private const float BarWidth = 360f;
        private const float BarHeight = 22f;

        private readonly SceneViewRoot _viewRoot;
        private readonly GameNavigation _gameNavigation;
        private readonly MapSession _session;
        private readonly UnityEventBus _eventBus;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        private Text _dayText;
        private Text _pointsText;
        private Text _goldText;
        private RectTransform _barFill;

        public WorldMapHud(SceneViewRoot viewRoot, GameNavigation gameNavigation, MapSession session, UnityEventBus eventBus)
        {
            _viewRoot = viewRoot;
            _gameNavigation = gameNavigation;
            _session = session;
            _eventBus = eventBus;
        }

        public Canvas Canvas { get; private set; }

        public void Build()
        {
            RuntimeUi.CreateEventSystem(_viewRoot.Root);
            Canvas = RuntimeUi.CreateCanvas("WorldMapHud", _viewRoot.Root);
            Transform root = Canvas.transform;

            var menuButton = RuntimeUi.CreateButton(root, "MenuButton", "В меню", _gameNavigation.OpenMainMenu);
            RuntimeUi.Place((RectTransform)menuButton.transform, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(200f, 64f));

            BuildTopBar(root);

            var endDayButton = RuntimeUi.CreateButton(root, "EndDayButton", "Конец дня", EndDay);
            RuntimeUi.Place((RectTransform)endDayButton.transform, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(260f, 80f));

            Text hint = RuntimeUi.CreateText(root, "ControlsHint",
                "ЛКМ — путь, повторно — идти · ЛКМ/пробел в движении — стоп, пробел — продолжить · ПКМ (удерживать) — клетка · " +
                "колесо — зум · СКМ — поворот и наклон, щелчок СКМ — сброс · перетаскивание ЛКМ / край экрана — сдвиг",
                18, TextAnchor.LowerLeft);
            hint.color = new Color(1f, 1f, 1f, 0.7f);
            RuntimeUi.Place(hint.rectTransform, Vector2.zero, new Vector2(24f, 24f), new Vector2(1300f, 30f));

            Refresh();
            _subscriptions.Add(_eventBus.Subscribe<HeroStepped>(_ => Refresh()));
            _subscriptions.Add(_eventBus.Subscribe<DayEnded>(_ => Refresh()));
            _subscriptions.Add(_eventBus.Subscribe<GoldPicked>(_ => Refresh()));
        }

        public void Dispose()
        {
            foreach (IDisposable subscription in _subscriptions)
                subscription.Dispose();
        }

        private void BuildTopBar(Transform root)
        {
            RectTransform bar = RuntimeUi.CreatePanel(root, "TopBar", new Color(0.1f, 0.1f, 0.12f, 0.85f));
            RuntimeUi.Place(bar, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(980f, 72f));
            bar.GetComponent<Image>().raycastTarget = false;

            _dayText = RuntimeUi.CreateText(bar, "Day", string.Empty, 28, TextAnchor.MiddleLeft);
            RuntimeUi.Place(_dayText.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(160f, 40f));
            _dayText.rectTransform.pivot = new Vector2(0f, 0.5f);

            RectTransform barBack = RuntimeUi.CreatePanel(bar, "MovePointsBar", new Color(0.25f, 0.25f, 0.28f, 1f));
            RuntimeUi.Place(barBack, new Vector2(0.5f, 0.5f), new Vector2(-40f, 0f), new Vector2(BarWidth, BarHeight));
            barBack.pivot = new Vector2(0.5f, 0.5f);
            barBack.GetComponent<Image>().raycastTarget = false;

            _barFill = RuntimeUi.CreatePanel(barBack, "Fill", new Color(0.35f, 0.85f, 0.4f, 1f));
            _barFill.anchorMin = new Vector2(0f, 0f);
            _barFill.anchorMax = new Vector2(0f, 1f);
            _barFill.pivot = new Vector2(0f, 0.5f);
            _barFill.anchoredPosition = Vector2.zero;
            _barFill.GetComponent<Image>().raycastTarget = false;

            _pointsText = RuntimeUi.CreateText(barBack, "Points", string.Empty, 18, TextAnchor.MiddleCenter);

            _goldText = RuntimeUi.CreateText(bar, "Gold", string.Empty, 28, TextAnchor.MiddleRight);
            RuntimeUi.Place(_goldText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(240f, 40f));
            _goldText.rectTransform.pivot = new Vector2(1f, 0.5f);
        }

        private void EndDay()
        {
            CommandResult result = _session.Execute(new EndDayCommand());

            if (!result.IsSuccess)
                Debug.LogWarning($"Конец дня отклонён: {result.Error}");
        }

        private void Refresh()
        {
            int points = _session.State.MovePoints;
            int maxPoints = _session.Map.Settings.HeroMovePoints;

            _dayText.text = $"День {_session.State.Day}";
            _pointsText.text = $"{points} / {maxPoints}";
            _barFill.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01((float)points / maxPoints), 0f);
            _goldText.text = $"Золото: {_session.State.Gold}";
        }
    }
}
