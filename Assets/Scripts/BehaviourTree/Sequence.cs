using System.Collections.Generic;

namespace BT
{
    /// <summary>
    /// Composite AND: child dijalankan berurutan. Failure jika ada yang gagal,
    /// Running jika ada yang masih berjalan, Success jika semua berhasil.
    /// </summary>
    public class Sequence : Node
    {
        private readonly Node[] children;
        public Sequence(string name, params Node[] children) : base(name) { this.children = children; }
        public override IReadOnlyList<Node> Children => children;
        public override string Kind => "SEQ";

        protected override NodeState Evaluate()
        {
            foreach (var child in children)
            {
                var state = child.Tick();
                if (state == NodeState.Failure) return NodeState.Failure;
                if (state == NodeState.Running) return NodeState.Running;
            }
            return NodeState.Success;
        }
    }
}
