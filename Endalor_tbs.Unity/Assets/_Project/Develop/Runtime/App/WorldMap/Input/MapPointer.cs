using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace _Project.Develop.Runtime.App.WorldMap.Input
{
    /// <summary>
    /// Состояние мыши за кадр и разбор жестов ЛКМ: короткое нажатие — клик, смещение больше порога — перетаскивание.
    /// Нажатия поверх UI в карту не идут. Читается один раз в начале кадра (WorldMapLoop).
    /// </summary>
    public sealed class MapPointer
    {
        private readonly float _dragThreshold;

        private bool _leftTracking;
        private Vector2 _leftPressPosition;
        private bool _middleTracking;
        private Vector2 _middlePressPosition;

        public MapPointer(WorldMapViewConfig config)
        {
            _dragThreshold = config.Camera.DragThresholdPixels;
        }

        public bool IsAvailable { get; private set; }

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        public Vector2 Delta => Position - PreviousPosition;

        public float Scroll { get; private set; }

        /// <summary>Курсор над элементом UI — карта ввод игнорирует.</summary>
        public bool IsOverUi { get; private set; }

        public bool IsInsideScreen { get; private set; }

        public bool IsLeftDragging { get; private set; }

        /// <summary>ЛКМ отпущена без перетаскивания в этом кадре.</summary>
        public bool LeftClicked { get; private set; }

        public bool IsMiddleHeld { get; private set; }

        /// <summary>СКМ зажата и сдвинута дальше порога — вращение камеры.</summary>
        public bool IsMiddleDragging { get; private set; }

        /// <summary>СКМ отпущена без перетаскивания в этом кадре.</summary>
        public bool MiddleClicked { get; private set; }

        public bool IsRightHeld { get; private set; }

        public bool RightPressed { get; private set; }

        public void Update()
        {
            Mouse mouse = Mouse.current;
            LeftClicked = false;
            MiddleClicked = false;
            RightPressed = false;
            Scroll = 0f;

            IsAvailable = mouse != null;
            if (!IsAvailable)
                return;

            PreviousPosition = Position;
            Position = mouse.position.ReadValue();
            IsInsideScreen = Position.x >= 0f && Position.y >= 0f && Position.x <= Screen.width && Position.y <= Screen.height;

            EventSystem eventSystem = EventSystem.current;
            IsOverUi = eventSystem != null && eventSystem.IsPointerOverGameObject();

            if (!IsOverUi)
                Scroll = mouse.scroll.ReadValue().y;

            UpdateLeft(mouse.leftButton);

            IsMiddleHeld = mouse.middleButton.isPressed;
            UpdateMiddle(mouse.middleButton);
            IsRightHeld = mouse.rightButton.isPressed && !(mouse.rightButton.wasPressedThisFrame && IsOverUi);
            RightPressed = mouse.rightButton.wasPressedThisFrame && !IsOverUi;
        }

        private void UpdateMiddle(ButtonControl button)
        {
            if (button.wasPressedThisFrame && !IsOverUi)
            {
                _middleTracking = true;
                _middlePressPosition = Position;
                IsMiddleDragging = false;
            }

            if (_middleTracking && button.isPressed && !IsMiddleDragging
                && (Position - _middlePressPosition).sqrMagnitude > _dragThreshold * _dragThreshold)
                IsMiddleDragging = true;

            if (_middleTracking && button.wasReleasedThisFrame)
            {
                MiddleClicked = !IsMiddleDragging;
                _middleTracking = false;
                IsMiddleDragging = false;
            }
        }

        private void UpdateLeft(ButtonControl button)
        {
            if (button.wasPressedThisFrame && !IsOverUi)
            {
                _leftTracking = true;
                _leftPressPosition = Position;
                IsLeftDragging = false;
            }

            if (_leftTracking && button.isPressed && !IsLeftDragging
                && (Position - _leftPressPosition).sqrMagnitude > _dragThreshold * _dragThreshold)
                IsLeftDragging = true;

            if (_leftTracking && button.wasReleasedThisFrame)
            {
                LeftClicked = !IsLeftDragging;
                _leftTracking = false;
                IsLeftDragging = false;
            }
        }
    }
}
