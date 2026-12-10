using UnityEngine;

namespace SixSquare
{
    public enum GameColor { Red, Blue }

    public enum BlockColor { Red = 0, Blue = 1, Black = 2, Rainbow = 3 }

    public static class GameDefine
    {
        public const GameColor StartingColor = GameColor.Red;
        public static readonly Color32 RedColor = new Color32(255, 66, 76, 255);
        public static readonly Color32 BlueColor = new Color32(48, 146, 255, 255);
        public static Color DisplayColor(GameColor value) => value == GameColor.Red ? RedColor : BlueColor;
    }
}
