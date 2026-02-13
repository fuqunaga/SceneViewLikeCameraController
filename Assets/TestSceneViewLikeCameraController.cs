using UnityEngine;

namespace SceneViewLikeCamera.Samples
{
    [RequireComponent(typeof(SceneViewLikeCameraController))]
    public class TestSceneViewLikeCameraController : MonoBehaviour
    {
        public GameObject target;
        public float distance = 20f;
        
        private SceneViewLikeCameraController _sceneViewLikeCameraController;

        private void Start()
        {
            _sceneViewLikeCameraController = GetComponent<SceneViewLikeCameraController>();
        }

        [ContextMenu("FocusToTarget")]
        private void FocusToTarget()
        {
            var position = target != null ? target.transform.position : Vector3.zero;
            
            _sceneViewLikeCameraController.Focus(position, distance);
        }
    }
}