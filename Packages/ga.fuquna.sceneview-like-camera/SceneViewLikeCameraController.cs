using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SceneViewLikeCamera
{
    public class SceneViewLikeCameraController : MonoBehaviour
    {
        // 各Sensitivityが1のときScene Viewの感覚に近づけるため係数を掛ける
        private const float LookSensitivityFactor = 0.13f;
        private const float PanSensitivityFactor = 0.002f;
        private const float WheelZoomSensitivityFactor = 0.05f;
        private const float DragZoomSensitivityFactor = 0.001f;
        
        [Header("Input Settings")]
        public float dragDeadzone = 5f;
        
        [Header("Sensitivity Settings")]
        public Vector2 lookSensitivity = new(1.0f, 1.0f);
        public float panSensitivity = 1.0f;
        public float wheelZoomSensitivity = 1.0f;
        public float dragZoomSensitivity = 1.0f;

        [Header("Movement Settings")]
        [Tooltip("meters per second")]
        public float moveSpeed = 80f;
        public float shiftSpeedMultiplier = 5f;
        
        [Header("Focus Settings")]
        public float focusDuration = 1f;


        private DragControl _dragControl;
        
        public float DistanceToPivot { get; set; } = 20f;
        public bool IsFocusing { get; private set; }
        public Vector3 Pivot => transform.position + transform.forward * DistanceToPivot;
        
        
        
        #region Unity

        private void Update()
        {
            if (IsFocusing)
            {
                return;
            }
            
            UpdateByInput();
        }
        
        #endregion
        
        
        public void Focus(Vector3 targetPivotPosition, float distance)
        {
            StopAllCoroutines();
            var moveTargetPosition = targetPivotPosition - transform.forward * DistanceToPivot;
            StartCoroutine(FocusRoutine(moveTargetPosition, distance));
        }


        private void UpdateByInput()
        {
            _dragControl ??= InitializeDragControl();
            
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null || keyboard == null)
            {
                return;
            }

            _dragControl.Update(mouse.position.ReadValue());
            
            // Wheel Zoom
            var scroll = mouse.scroll.ReadValue().y * wheelZoomSensitivity * WheelZoomSensitivityFactor;
            Zoom(scroll);
            
            // WASD Movement (Right Click) ---
            if (!keyboard.altKey.isPressed && mouse.rightButton.isPressed)
            {
                var multiplier = keyboard.shiftKey.isPressed ? shiftSpeedMultiplier : 1.0f;
                var moveStep = moveSpeed * multiplier * Time.unscaledDeltaTime;
                var moveDir = Vector3.zero;

                if (keyboard.wKey.isPressed) moveDir += transform.forward;
                if (keyboard.sKey.isPressed) moveDir -= transform.forward;
                if (keyboard.aKey.isPressed) moveDir -= transform.right;
                if (keyboard.dKey.isPressed) moveDir += transform.right;
                if (keyboard.eKey.isPressed) moveDir += transform.up;
                if (keyboard.qKey.isPressed) moveDir -= transform.up;

                if (moveDir.sqrMagnitude > 0)
                {
                    var delta = moveDir * moveStep;
                    transform.position += delta;
                    
                    var forwardMove = Vector3.Dot(delta, transform.forward);
                    DistanceToPivot -= forwardMove;
                    DistanceToPivot = Mathf.Max(DistanceToPivot, 1.0f);
                }
            }
        }
        
        private DragControl InitializeDragControl()
        {
            var dragControl = new DragControl { Deadzone = dragDeadzone };
            
            // 1. Look Around: Altなし + 右クリック
            dragControl.AddConditionAndProcess(new DragAction(() => !Alt() && RightButton(), LookAround));
            
            // 2. Orbit: Alt + 左クリック
            dragControl.AddConditionAndProcess(new DragAction(() => Alt() && LeftButton(), Orbit));

            // 3. Pan: 中クリック
            dragControl.AddConditionAndProcess(new DragAction(MiddleButton, Pan));
            
            // 4. Zoom: Alt + 右クリック
            dragControl.AddConditionAndProcess(new DragAction(() => Alt() && RightButton(), ZoomWithPointer));
            
            return dragControl;

            bool Alt()
                => Keyboard.current?.altKey.isPressed ?? false;
            
            bool LeftButton()
                => Mouse.current?.leftButton.isPressed ?? false;
            
            bool RightButton()
                => Mouse.current?.rightButton.isPressed ?? false;
            
            bool MiddleButton()
                => Mouse.current?.middleButton.isPressed ?? false;
            
            void LookAround(Vector2 delta)
            {
                var scaledDelta = Vector2.Scale(delta, lookSensitivity * LookSensitivityFactor);
                transform.Rotate(Vector3.right, -scaledDelta.y);
                transform.Rotate(Vector3.up, scaledDelta.x, Space.World);
            }
            
            void Orbit(Vector2 delta)
            {
                var oldPivot = Pivot;
                
                LookAround(delta);
                
                transform.position = oldPivot - transform.forward * DistanceToPivot;
            }

            void Pan(Vector2 delta)
            {
                var panScale = DistanceToPivot * panSensitivity * PanSensitivityFactor;
                var scaledDelta = -delta * panScale;
                transform.position += transform.rotation * scaledDelta;
            }

            void ZoomWithPointer(Vector2 delta)
            {
                // マウスのXYで絶対値が大きいほうを採用
                var zoomDelta = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                    ? delta.x
                    : -delta.y;
                var scroll = zoomDelta * dragZoomSensitivity * DragZoomSensitivityFactor;
                Zoom(scroll);
            }
        }

        private void Zoom(float scroll)
        {
            if (!(Mathf.Abs(scroll) > 0.0001f))
            {
                return;
            }
            
            var zoomStep = scroll * DistanceToPivot;
            transform.position += transform.forward * zoomStep;
            DistanceToPivot -= zoomStep;
            DistanceToPivot = Mathf.Max(DistanceToPivot, float.Epsilon);
        }


        private IEnumerator FocusRoutine(Vector3 targetPosition, float distance)
        {
            IsFocusing = true;
            DistanceToPivot = distance;
            
            var startTime = Time.unscaledTime;
            var startPosition = transform.position;

            while (Time.unscaledTime - startTime < focusDuration)
            {
                var rate = (Time.unscaledTime - startTime) / focusDuration;
                transform.position = Vector3.Lerp(startPosition, targetPosition, rate);
                
                yield return null;
            }
            
            transform.position = targetPosition;
            IsFocusing = false;
        }
    }
}