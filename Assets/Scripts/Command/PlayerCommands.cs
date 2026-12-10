using QFramework;

namespace SixSquare
{
    internal sealed class ResetJumpForBounceCommand : AbstractCommand
    {
        protected override void OnExecute() => this.GetSystem<IPlayerSystem>().ResetJumpForBounce();
    }

    public sealed class JumpCommand : AbstractCommand<JumpKind>
    {
        readonly bool useCoyoteJump;
        readonly bool canDoubleJump;

        public JumpCommand(bool useCoyoteJump = false, bool canDoubleJump = true)
        {
            this.useCoyoteJump = useCoyoteJump;
            this.canDoubleJump = canDoubleJump;
        }

        protected override JumpKind OnExecute() => this.GetSystem<IPlayerSystem>().TryJump(useCoyoteJump, canDoubleJump);
    }

    public sealed class SelectColorCommand : AbstractCommand<bool>
    {
        readonly GameColor color;
        public SelectColorCommand(GameColor color) => this.color = color;
        protected override bool OnExecute() => this.GetSystem<IPlayerSystem>().SelectColor(color);
    }

    internal sealed class ResetPlayerCommand : AbstractCommand
    {
        readonly bool grounded;
        public ResetPlayerCommand(bool grounded) => this.grounded = grounded;
        protected override void OnExecute() => this.GetSystem<IPlayerSystem>().Reset(grounded);
    }

    internal sealed class SetGroundedCommand : AbstractCommand
    {
        readonly bool grounded;
        public SetGroundedCommand(bool grounded) => this.grounded = grounded;
        protected override void OnExecute() => this.GetSystem<IPlayerSystem>().SetGrounded(grounded);
    }
}
