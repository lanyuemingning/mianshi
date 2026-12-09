using QFramework;

namespace SixSquare
{
    public sealed class JumpCommand : AbstractCommand<JumpKind>
    {
        readonly bool useCoyoteJump;
        public JumpCommand(bool useCoyoteJump = false) => this.useCoyoteJump = useCoyoteJump;
        protected override JumpKind OnExecute() => this.GetSystem<IPlayerSystem>().TryJump(useCoyoteJump);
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
