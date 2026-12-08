using UnityEngine;

namespace MagicCastle
{
    /// <summary>摄像机平滑跟随玩家。挂在 Main Camera 上。</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        [Tooltip("越大跟得越紧")]
        public float smooth = 6f;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
        }
    }
}
