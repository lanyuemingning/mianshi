using QFramework;
using UnityEngine;

namespace SixSquare
{
    public enum PlayerFailureReason
    {
        None,
        ColorMismatch,
        AirborneTimeout
    }

    public struct PlayerFailedEvent
    {
        public GameObject Player;
        public PlayerFailureReason Reason;

        public PlayerFailedEvent(GameObject player, PlayerFailureReason reason)
        {
            Player = player;
            Reason = reason;
        }
    }
}
