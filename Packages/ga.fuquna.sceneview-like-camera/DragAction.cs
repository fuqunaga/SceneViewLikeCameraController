using System;
using UnityEngine;

namespace SceneViewLikeCamera
{
    public record DragAction(Func<bool> Condition, Action<Vector2> Process)
    {
        public Func<bool> Condition { get; } = Condition;
        public Action<Vector2> Process { get; } = Process;
    }
}