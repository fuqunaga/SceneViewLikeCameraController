using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SceneViewLikeCamera
{
    public class SceneViewLikeCameraController : MonoBehaviour
    {
        [Header("Sensitivity Settings")]
        public Vector2 lookSensitivity = new(1.0f, 1.0f);
        public float panSensitivity = 1.0f;
        public float zoomSensitivity = 1.0f;

        [Header("Movement Settings")]
        [Tooltip("meters per second")]
        public float moveSpeed = 80f;
        public float shiftSpeedMultiplier = 5f;
        
        [Header("Focus Settings")]
        public float focusDuration = 1f;

        
        public float DistanceToPivot { get; set; } = 20f;
        public bool IsFocusing { get; private set; }
        
        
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
            if (mouse == null || keyboard == null) return;

            var mouseDelta = mouse.delta.ReadValue() * 0.13f;　// マウスの移動量を調整。目視でSceneViewに合わせたマジックナンバー
            var isAltPressed = keyboard.altKey.isPressed;

            // --- 1. Rotation (Orbit or Look Around) ---
            if ((isAltPressed && mouse.leftButton.isPressed) || mouse.rightButton.isPressed)
            {
                // 現在の回転から角度を抽出
                var euler = transform.eulerAngles;
                var yaw = euler.y + mouseDelta.x * lookSensitivity.x;
                var pitch = euler.x - mouseDelta.y * lookSensitivity.y;

                // Unityの角度(0-360)をクランプ用に調整 (-180から180)
                if (pitch > 180) pitch -= 360;
                pitch = Mathf.Clamp(pitch, -89f, 89f);

                var targetRotation = Quaternion.Euler(pitch, yaw, 0);

                if (isAltPressed && mouse.leftButton.isPressed)
                {
                    // Orbit: 注視点（pivot）を中心に回転
                    var pivot = transform.position + transform.forward * DistanceToPivot;
                    transform.rotation = targetRotation;
                    transform.position = pivot - transform.forward * DistanceToPivot;
                }
                else
                {
                    // Look Around: カメラ自身を中心に回転
                    transform.rotation = targetRotation;
                }
            }

            // --- 2. Pan (Middle Click) ---
            if (mouse.middleButton.isPressed)
            {
                var panScale = DistanceToPivot * 0.01f * panSensitivity;
                transform.position -= transform.right * (mouseDelta.x * panScale);
                transform.position -= transform.up * (mouseDelta.y * panScale);
            }

            // --- 3. Zoom (Scroll or Alt + Right Click) ---
            var scroll = mouse.scroll.ReadValue().y * 0.05f;
            if (isAltPressed && mouse.rightButton.isPressed) scroll += mouseDelta.x * 0.1f;

            if (Mathf.Abs(scroll) > 0.001f)
            {
                var zoomStep = scroll * DistanceToPivot * zoomSensitivity;
                transform.position += transform.forward * zoomStep;
                DistanceToPivot -= zoomStep;
                DistanceToPivot = Mathf.Max(DistanceToPivot, 0.1f);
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