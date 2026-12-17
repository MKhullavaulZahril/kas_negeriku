using System.Collections.Generic;

namespace BT
{
    /// <summary>
    /// Composite OR (prioritas): mencoba child dari kiri ke kanan,
    /// berhenti pada child pertama yang Success atau Running.
    /// </summary>
    public class Selector : Node
    {
        private readonly Node[] children;
        public Selector(string name, params Node[] children) : base(name) { this.children = children; }
        public override IReadOnlyList<Node> Children => children;
        public override string Kind => "SEL";

        protected override NodeState Evaluate()
        {
            foreach (var child in children)
            {
                var state = child.Tick();
                if (state != NodeState.Failure) return state;
            }
            return NodeState.Failure;
        }
    }
}
