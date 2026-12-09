using UnityEngine;

namespace SixSquare
{
    public sealed class RunnerCamera : MonoBehaviour
    {
        public Transform target;
        void LateUpdate()
        {
            if (!target) return;
            Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
            transform.position = target.position - forward * 6 + Vector3.up * 3.2f;
            transform.LookAt(target.position + forward * 2 + Vector3.up * 1.1f);
        }
    }
}
