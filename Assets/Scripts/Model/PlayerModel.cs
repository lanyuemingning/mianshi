using QFramework;

namespace SixSquare
{
    public interface IPlayerModel : IModel
    {
        GameColor CurrentColor { get; }
        bool IsGrounded { get; }
        int JumpsUsed { get; }
        void SetColor(GameColor color);
        void SetMotion(bool grounded, int jumpsUsed);
    }

    public sealed class PlayerModel : AbstractModel, IPlayerModel
    {
        public GameColor CurrentColor { get; private set; }
        public bool IsGrounded { get; private set; }
        public int JumpsUsed { get; private set; }

        protected override void OnInit()
        {
            SetColor(GameDefine.StartingColor);
            SetMotion(false, 1);
        }

        public void SetColor(GameColor color) => CurrentColor = color;

        public void SetMotion(bool grounded, int jumpsUsed)
        {
            IsGrounded = grounded;
            JumpsUsed = jumpsUsed;
        }
    }
}
