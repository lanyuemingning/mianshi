using QFramework;

namespace SixSquare
{
    public enum JumpKind { None, First, Double }

    public interface IPlayerSystem : ISystem
    {
        void Reset(bool grounded);
        void SetGrounded(bool grounded);
        void ResetJumpForBounce();
        JumpKind TryJump(bool useCoyoteJump, bool canDoubleJump = true);
        bool SelectColor(GameColor color);
    }

    public sealed class PlayerSystem : AbstractSystem, IPlayerSystem
    {
        IPlayerModel model;
        protected override void OnInit() => model = this.GetModel<IPlayerModel>();

        public void Reset(bool grounded)
        {
            model.SetColor(GameDefine.StartingColor);
            model.SetMotion(grounded, grounded ? 0 : 1);
        }

        public void SetGrounded(bool grounded)
        {
            if (grounded == model.IsGrounded) return;
            // Walking off a ledge spends the ground jump.
            model.SetMotion(grounded, grounded ? 0 : 1);
        }

        public void ResetJumpForBounce() => model.SetMotion(false, 1);

        public JumpKind TryJump(bool useCoyoteJump, bool canDoubleJump = true)
        {
            if (model.JumpsUsed >= 2) return JumpKind.None;
            var isFirstJump = model.IsGrounded || (useCoyoteJump && model.JumpsUsed == 1);
            if (!isFirstJump && !canDoubleJump) return JumpKind.None;
            var kind = isFirstJump ? JumpKind.First : JumpKind.Double;
            model.SetMotion(false, isFirstJump ? 1 : 2);
            return kind;
        }

        public bool SelectColor(GameColor color)
        {
            if (color == model.CurrentColor) return false;
            model.SetColor(color);
            return true;
        }
    }
}
