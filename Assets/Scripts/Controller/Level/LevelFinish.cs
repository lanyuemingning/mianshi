using UnityEngine;

namespace SixSquare
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class LevelFinish : MonoBehaviour
    {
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
