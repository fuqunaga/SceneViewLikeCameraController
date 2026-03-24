using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SceneViewLikeCamera
{
    /// <summary>
    /// ドラッグ操作の状態を管理するクラス
    ///
    /// ConditionとProcessをセットで管理し、ConditionがtrueのままポインターがDeadzoneを超えて移動するとProcessが呼ばれる
    /// </summary>
    public class DragControl
    {
        private readonly List<DragAction> _conditionAndProcesses = new();
        private DragAction _currentAction;
        private bool _isDragging;
        private Vector2 _currentActionStartPosition;
        private Vector2 _lastPointerPosition;

        
        public float Deadzone { get; set; }
        
        
        public void AddConditionAndProcess(DragAction dragAction)
        {
            _conditionAndProcesses.Add(dragAction);
        }
        
        public void StopCurrentAction()
        {
            _currentAction = null;
            _isDragging = false;
        }

        private void StartAction(DragAction dragAction, Vector2 startPosition)
        {
            _currentAction = dragAction;
            _isDragging = false;
            _currentActionStartPosition = startPosition;
        }

        public void Update(Vector2 pointerPosition)
        {
            // currentActionがnullのときは、条件を満たすアクションがないか探す
            if (_currentAction == null)
            {
                var action = _conditionAndProcesses.FirstOrDefault(action => action.Condition());
                if (action != null)
                {
                    StartAction(action, pointerPosition);
                }
            }
            // currentActionがnullでないとき
            else
            {
                // 条件を満たさなくなったらアクションを停止
                if (!_currentAction.Condition())
                {
                    StopCurrentAction();
                }
                else
                {
                    // ドラッグ開始前は、ポインターがDeadzoneを超えて移動したらドラッグ開始
                    _isDragging |= Vector2.Distance(_currentActionStartPosition, pointerPosition) > Deadzone;

                    if (_isDragging)
                    {
                        _currentAction.Process(pointerPosition - _lastPointerPosition);
                    }
                }
            }
            
            _lastPointerPosition = pointerPosition;
        }
    }
}