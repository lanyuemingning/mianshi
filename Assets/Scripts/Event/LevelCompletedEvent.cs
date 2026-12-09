using UnityEngine;

namespace SixSquare
{
    public readonly struct LevelCompletedEvent
    {
        public GameObject Player { get; }
        public LevelFinish Finish { get; }

        public LevelCompletedEvent(GameObject player, LevelFinish finish)
        {
            Player = player;
            Finish = finish;
        }
    }
}
