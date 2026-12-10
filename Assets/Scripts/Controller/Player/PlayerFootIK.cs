using UnityEngine;

namespace SixSquare
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerController), typeof(CharacterController))]
    public sealed class PlayerFootIK : MonoBehaviour
    {
        [SerializeField] Transform modelRoot;
        [Tooltip("脚骨到鞋底的补偿距离，单位为米。")]
        [SerializeField, Min(0f)] float soleOffset = 0.06f;
        [Tooltip("单脚允许向上修正的最大距离，单位为米。")]
        [SerializeField, Min(0f)] float maxLift = 0.32f;
        [SerializeField] LayerMask groundLayers = ~0;

        const float ProbeHeight = 0.5f;
        const float SurfaceTolerance = 0.18f;
        readonly RaycastHit[] groundHits = new RaycastHit[16];
        PlayerController player;
        CharacterController motor;
        Leg left;
        Leg right;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            motor = GetComponent<CharacterController>();
            if (!modelRoot || !Leg.TryBind(modelRoot, "L", out left) || !Leg.TryBind(modelRoot, "R", out right))
            {
                Debug.LogWarning("PlayerFootIK could not bind both Bip001 leg chains.", this);
                enabled = false;
            }
        }

        // Restore the authored pose before the Animator evaluates the next frame.
        void Update()
        {
            left?.Restore();
            right?.Restore();
        }

        void OnDisable() => Update();

        void LateUpdate()
        {
            if (!player.isActiveAndEnabled || !player.IsGrounded || player.HasFailed || player.HasFinished) return;
            SolveFoot(left);
            SolveFoot(right);
        }

        void SolveFoot(Leg leg)
        {
            float lift = Mathf.Max(SampleLift(leg.Foot.position), SampleLift(leg.Toe.position));
            if (lift > 0.001f) leg.Solve(Vector3.up * Mathf.Min(maxLift, lift), transform.forward);
        }

        float SampleLift(Vector3 point)
        {
            float baseY = motor.bounds.min.y;
            var origin = new Vector3(point.x, baseY + ProbeHeight, point.z);
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, ProbeHeight + SurfaceTolerance,
                groundLayers, QueryTriggerInteraction.Ignore);
            float lift = 0f;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (hit.point.y > baseY + SurfaceTolerance || hit.normal.y < 0.7f) continue;
                var block = hit.collider.GetComponentInParent<LevelBlock>();
                if (block && block.isActiveAndEnabled && (block.IsRainbow || block.Matches(player.CurrentColor)))
                    lift = Mathf.Max(lift, hit.point.y + soleOffset - point.y);
            }
            return lift;
        }

        sealed class Leg
        {
            readonly Transform thigh;
            readonly Transform calf;
            public readonly Transform Foot;
            public readonly Transform Toe;
            Quaternion thighPose, calfPose, footPose;
            bool solved;

            Leg(Transform thigh, Transform calf, Transform foot, Transform toe)
            {
                this.thigh = thigh;
                this.calf = calf;
                Foot = foot;
                Toe = toe;
            }

            public static bool TryBind(Transform root, string side, out Leg leg)
            {
                string prefix = "Bip001 " + side + " ";
                foreach (var bone in root.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name != prefix + "Thigh") continue;
                    var calf = bone.Find(prefix + "Calf");
                    var foot = calf ? calf.Find(prefix + "Foot") : null;
                    var toe = foot ? foot.Find(prefix + "Toe0") : null;
                    if (!toe) break;
                    leg = new Leg(bone, calf, foot, toe);
                    return true;
                }
                leg = null;
                return false;
            }

            public void Solve(Vector3 offset, Vector3 forward)
            {
                var upper = calf.position - thigh.position;
                var lower = Foot.position - calf.position;
                float upperLength = upper.magnitude;
                float lowerLength = lower.magnitude;
                var reach = upper + lower + offset;
                if (upperLength < 0.001f || lowerLength < 0.001f || reach.sqrMagnitude < 0.000001f) return;

                var axis = reach.normalized;
                // Keep the knee in the plane suggested by the current animated pose.
                var bend = Vector3.ProjectOnPlane(upper, (upper + lower).normalized);
                bend = Vector3.ProjectOnPlane(bend, axis);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.ProjectOnPlane(forward, axis);
                if (bend.sqrMagnitude < 0.000001f) return;

                float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.0001f,
                    upperLength + lowerLength - 0.0001f);
                float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
                float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                var knee = thigh.position + axis * along + bend.normalized * height;
                var ankle = thigh.position + axis * distance;

                thighPose = thigh.localRotation;
                calfPose = calf.localRotation;
                footPose = Foot.localRotation;
                Quaternion animatedFootRotation = Foot.rotation;
                thigh.rotation = Quaternion.FromToRotation(upper, knee - thigh.position) * thigh.rotation;
                calf.rotation = Quaternion.FromToRotation(Foot.position - calf.position, ankle - calf.position) * calf.rotation;
                Foot.rotation = animatedFootRotation;
                solved = true;
            }

            public void Restore()
            {
                if (!solved) return;
                thigh.localRotation = thighPose;
                calf.localRotation = calfPose;
                Foot.localRotation = footPose;
                solved = false;
            }
        }
    }
}
