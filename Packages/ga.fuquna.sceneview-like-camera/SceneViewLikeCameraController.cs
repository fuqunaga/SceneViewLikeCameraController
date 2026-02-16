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
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null || keyboard == null)
            {
                return;
            }

            var mouseDelta = mouse.delta.ReadValue();
            var isAltPressed = keyboard.altKey.isPressed;

            // --- 1. Rotation (Orbit or Look Around) ---
            // Orbit: 注視点（pivot）を中心に回転
            // Look Around: カメラ自身を中心に回転
            var orbiting = isAltPressed && mouse.leftButton.isPressed;
            var lookingAround = !isAltPressed && mouse.rightButton.isPressed;
            if (orbiting || lookingAround)
            {
                var oldPivot = Pivot;
                
                var delta = Vector2.Scale(mouseDelta, lookSensitivity * LookSensitivityFactor);
                transform.Rotate(Vector3.right, -delta.y);
                transform.Rotate(Vector3.up, delta.x, Space.World);
                
                if (orbiting)
                {
                    transform.position = oldPivot - transform.forward * DistanceToPivot;
                }
            }

            // --- 2. Pan (Middle Click) ---
            if (mouse.middleButton.isPressed)
            {
                var panScale = DistanceToPivot * panSensitivity * PanSensitivityFactor;
                var delta = -mouseDelta * panScale;
                transform.position += transform.rotation * delta;
            }

            // --- 3. Zoom (Scroll or Alt + Right Click) ---
            var scroll = mouse.scroll.ReadValue().y * wheelZoomSensitivity * WheelZoomSensitivityFactor;
            if (isAltPressed && mouse.rightButton.isPressed)
            {
                // マウスのXYで絶対値が大きいほうを採用
                var delta = Mathf.Abs(mouseDelta.x) > Mathf.Abs(mouseDelta.y) 
                    ? mouseDelta.x 
                    : -mouseDelta.y;
                scroll += delta * dragZoomSensitivity * DragZoomSensitivityFactor;
            }

            if (Mathf.Abs(scroll) > 0.0001f)
            {
                var zoomStep = scroll * DistanceToPivot;
                transform.position += transform.forward * zoomStep;
                DistanceToPivot -= zoomStep;
                DistanceToPivot = Mathf.Max(DistanceToPivot, float.Epsilon);
            }

            // --- 4. WASD Movement (Right Click) ---
            if (mouse.rightButton.isPressed)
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