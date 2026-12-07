using _Project.Develop.Runtime.App.WorldMap.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Develop.Runtime.App.WorldMap.CameraControl
{
    /// <summary>
    /// Камера стратегической карты: точка фокуса на земле, поворот вокруг неё (yaw, без ограничений),
    /// наклон (pitch, в пределах MinPitch..MaxPitch — без сальто), зум дистанцией.
    /// Сдвиг — у края экрана, перетаскиванием ЛКМ, WASD; поворот и наклон — средней кнопкой (Q/E, R/F);
    /// щелчок средней кнопкой — сброс к «север сверху, стартовый наклон»; зум — колесом.
    /// Фокус не выходит за границы карты. Всё сглажено.
    /// </summary>
    public sealed class StrategyCameraController
    {
        private readonly Camera _camera;
        private readonly MapPointer _pointer;
        private readonly MapGridLayout _layout;
        private readonly StrategyCameraSettings _settings;

        private Vector3 _focus;
        private Vector3 _targetFocus;
        private Vector3 _focusVelocity;
        private float _distance;
        private float _targetDistance;
        private float _distanceVelocity;
        private float _yaw;
        private float _targetYaw;
        private float _yawVelocity;
        private float _pitch;
        private float _targetPitch;
        private float _pitchVelocity;
        private bool _isFollowing;

        public StrategyCameraController(Camera camera, MapPointer pointer, MapGridLayout layout, WorldMapViewConfig config)
        {
            _camera = camera;
            _pointer = pointer;
            _layout = layout;
            _settings = config.Camera;
        }

        public void SnapTo(Vector3 focus)
        {
            _camera.fieldOfView = _settings.FieldOfView;
            _targetFocus = _focus = ClampToMap(focus);
            _targetDistance = _distance = Mathf.Clamp(_settings.StartDistance, _settings.MinDistance, _settings.MaxDistance);
            _targetPitch = _pitch = ClampPitch(_settings.Pitch);
            _targetYaw = _yaw = 0f;
            _focusVelocity = Vector3.zero;
            _distanceVelocity = 0f;
            _yawVelocity = 0f;
            _pitchVelocity = 0f;
            Apply();
        }

        /// <summary>Мягко вести фокус к цели (герой). Ручной сдвиг игрока отменяет следование.</summary>
        public void Follow(Vector3 target)
        {
            _isFollowing = true;
            _targetFocus = ClampToMap(target);
        }

        public void Tick(float deltaTime)
        {
            HandleZoom();
            HandleRotation(deltaTime);
            HandlePan(deltaTime);

            float smooth = _isFollowing ? _settings.FollowSmoothTime : _settings.SmoothTime;
            _focus = Vector3.SmoothDamp(_focus, _targetFocus, ref _focusVelocity, smooth, Mathf.Infinity, deltaTime);
            _distance = Mathf.SmoothDamp(_distance, _targetDistance, ref _distanceVelocity, _settings.SmoothTime, Mathf.Infinity, deltaTime);
            _yaw = Mathf.SmoothDamp(_yaw, _targetYaw, ref _yawVelocity, _settings.RotationSmoothTime, Mathf.Infinity, deltaTime);
            _pitch = Mathf.SmoothDamp(_pitch, _targetPitch, ref _pitchVelocity, _settings.RotationSmoothTime, Mathf.Infinity, deltaTime);
            Apply();
        }

        private void HandleZoom()
        {
            if (!_pointer.IsAvailable || Mathf.Approximately(_pointer.Scroll, 0f))
                return;

            float steps = Mathf.Sign(_pointer.Scroll);
            _targetDistance = Mathf.Clamp(_targetDistance * (1f - steps * _settings.ZoomStep),
                _settings.MinDistance, _settings.MaxDistance);
        }

        private void HandleRotation(float deltaTime)
        {
            if (_pointer.IsAvailable && _pointer.MiddleClicked)
                ResetRotation();

            if (_pointer.IsAvailable && _pointer.IsMiddleDragging)
            {
                Vector2 delta = _pointer.Delta;
                _targetYaw += delta.x * _settings.RotateDegreesPerPixel;
                float pitchSign = _settings.InvertPitch ? 1f : -1f;
                _targetPitch = ClampPitch(_targetPitch + pitchSign * delta.y * _settings.PitchDegreesPerPixel);
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.qKey.isPressed)
                _targetYaw -= _settings.KeyboardRotateSpeed * deltaTime;

            if (keyboard.eKey.isPressed)
                _targetYaw += _settings.KeyboardRotateSpeed * deltaTime;

            if (keyboard.rKey.isPressed)
                _targetPitch = ClampPitch(_targetPitch + _settings.KeyboardPitchSpeed * deltaTime);

            if (keyboard.fKey.isPressed)
                _targetPitch = ClampPitch(_targetPitch - _settings.KeyboardPitchSpeed * deltaTime);
        }

        // Север сверху кратчайшим поворотом: yaw не ограничен, поэтому целимся в ближайший кратный 360°.
        private void ResetRotation()
        {
            _targetYaw = Mathf.Round(_targetYaw / 360f) * 360f;
            _targetPitch = ClampPitch(_settings.Pitch);
        }

        private float ClampPitch(float pitch)
        {
            float min = Mathf.Min(_settings.MinPitch, _settings.MaxPitch);
            float max = Mathf.Max(_settings.MinPitch, _settings.MaxPitch);
            return Mathf.Clamp(pitch, min, max);
        }

        private void HandlePan(float deltaTime)
        {
            if (_pointer.IsAvailable && _pointer.IsLeftDragging)
            {
                DragPan();
                return;
            }

            Vector2 direction = Vector2.zero;

            if (_pointer.IsAvailable && _settings.EdgePanEnabled && _pointer.IsInsideScreen && Application.isFocused)
                direction += EdgeDirection(_pointer.Position);

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) direction.y += 1f;
                if (keyboard.sKey.isPressed) direction.y -= 1f;
                if (keyboard.dKey.isPressed) direction.x += 1f;
                if (keyboard.aKey.isPressed) direction.x -= 1f;
            }

            if (direction == Vector2.zero)
                return;

            direction = Vector2.ClampMagnitude(direction, 1f);
            Quaternion yaw = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 move = yaw * new Vector3(direction.x, 0f, direction.y) * (_settings.PanSpeed * _distance * deltaTime);
            MoveTargetBy(move);
        }

        // Точка земли под курсором остаётся под курсором («хватаем карту»).
        private void DragPan()
        {
            if (!TryGround(_pointer.PreviousPosition, out Vector3 previous) || !TryGround(_pointer.Position, out Vector3 current))
                return;

            MoveTargetBy(previous - current);
        }

        private void MoveTargetBy(Vector3 offset)
        {
            _isFollowing = false;
            _targetFocus = ClampToMap(_targetFocus + offset);
        }

        private Vector2 EdgeDirection(Vector2 position)
        {
            float zone = _settings.EdgeZonePixels;
            var direction = Vector2.zero;

            if (position.x <= zone) direction.x -= 1f;
            if (position.x >= Screen.width - zone) direction.x += 1f;
            if (position.y <= zone) direction.y -= 1f;
            if (position.y >= Screen.height - zone) direction.y += 1f;

            return direction;
        }

        private bool TryGround(Vector2 screenPosition, out Vector3 point)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, Vector3.zero);

            if (ground.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }

            point = default;
            return false;
        }

        private Vector3 ClampToMap(Vector3 focus) =>
            new Vector3(Mathf.Clamp(focus.x, 0f, _layout.Width), 0f, Mathf.Clamp(focus.z, 0f, _layout.Height));

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            _camera.transform.SetPositionAndRotation(_focus - rotation * Vector3.forward * _distance, rotation);
        }
    }
}
