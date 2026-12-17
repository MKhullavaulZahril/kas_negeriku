using System;

namespace BT
{
    /// <summary>Leaf: menjalankan aksi (bergerak, menyerang, dsb).</summary>
    public class ActionNode : Node
    {
        private readonly Func<NodeState> action;
        public ActionNode(string name, Func<NodeState> action) : base(name) { this.action = action; }
        public override string Kind => "ACT";
        protected override NodeState Evaluate() => action();
    }
}
