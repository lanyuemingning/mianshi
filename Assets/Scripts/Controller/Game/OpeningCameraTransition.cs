using System.Collections;
using Cinemachine;
using UnityEngine;

namespace SixSquare
{
    [RequireComponent(typeof(CinemachineBrain))]
    public sealed class OpeningCameraTransition : MonoBehaviour
    {
        const float BlendDurationSeconds = 1.5f;
        const float OpeningHoldSeconds = 0.7f;

        [SerializeField] CinemachineVirtualCamera openingShot;
        [SerializeField] CinemachineVirtualCamera gameplayShot;

        bool introPlaying;
        Coroutine intro;

        void Awake()
        {
            var brain = GetComponent<CinemachineBrain>();
            if (brain)
                brain.m_DefaultBlend = new CinemachineBlendDefinition(
                    CinemachineBlendDefinition.Style.EaseInOut, BlendDurationSeconds);
        }

        IEnumerator Start()
        {
            yield return null;
            if (!introPlaying) BeginGameplayShot();
        }

        public void BindPlayer(Transform player)
        {
            if (gameplayShot)
            {
                gameplayShot.Follow = player;
                gameplayShot.LookAt = player;
            }
            if (openingShot)
            {
                openingShot.Follow = player;
                openingShot.LookAt = player;
            }
        }

        public void BeginGameplayShot()
        {
            if (!openingShot || !gameplayShot) return;
            openingShot.enabled = true;
            gameplayShot.enabled = true;
            // Keep the establishing shot live long enough to render, then let the brain blend to the side view.
            openingShot.Priority = 50;
            gameplayShot.Priority = 10;
            introPlaying = true;

            var brain = GetComponent<CinemachineBrain>();
            if (brain)
            {
                brain.enabled = true;
                brain.m_DefaultBlend = new CinemachineBlendDefinition(
                    CinemachineBlendDefinition.Style.EaseInOut, BlendDurationSeconds);
                brain.ManualUpdate();
            }

            if (intro != null) StopCoroutine(intro);
            intro = StartCoroutine(BlendToGameplay());
        }

        IEnumerator BlendToGameplay()
        {
            yield return new WaitForSecondsRealtime(OpeningHoldSeconds);
            if (openingShot && gameplayShot)
                gameplayShot.Priority = openingShot.Priority + 10;
            intro = null;
        }
    }
}
