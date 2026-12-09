using System.Collections;
using Cinemachine;
using UnityEngine;

namespace SixSquare
{
    [RequireComponent(typeof(CinemachineBrain))]
    public sealed class OpeningCameraTransition : MonoBehaviour
    {
        private const float BlendDurationSeconds = 1.5f;

        [SerializeField] private CinemachineVirtualCamera openingShot;
        [SerializeField] private CinemachineVirtualCamera gameplayShot;

        private IEnumerator Start()
        {
            var brain = GetComponent<CinemachineBrain>();
            brain.m_DefaultBlend = new CinemachineBlendDefinition(
                CinemachineBlendDefinition.Style.EaseInOut, BlendDurationSeconds);

            // Let the brain present the opening shot once before requesting the blend.
            yield return null;
            gameplayShot.Priority = openingShot.Priority + 1;
        }
    }
}
