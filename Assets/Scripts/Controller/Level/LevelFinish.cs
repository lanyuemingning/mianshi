using UnityEngine;

namespace SixSquare
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class LevelFinish : MonoBehaviour
    {
        [SerializeField] string courseId = "Level_1";
        public string CourseId => courseId;
        public void SetCourseId(string value) => courseId = value;

        void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player) player.ReachFinish(this);
        }
    }
}
