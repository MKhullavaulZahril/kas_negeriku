using System.Collections.Generic;

namespace BT
{
    /// <summary>Decorator: membalik Success dan Failure dari child.</summary>
    public class Inverter : Node
    {
        private readonly Node[] child;
        public Inverter(string name, Node child) : base(name) { this.child = new[] { child }; }
        public override IReadOnlyList<Node> Children => child;
        public override string Kind => "INV";

        protected override NodeState Evaluate()
        {
            switch (child[0].Tick())
            {
                case NodeState.Success: return NodeState.Failure;
                case NodeState.Failure: return NodeState.Success;
                default: return NodeState.Running;
            }
        }
    }
}
