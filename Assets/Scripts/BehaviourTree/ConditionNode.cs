using System;

namespace BT
{
    /// <summary>Leaf: memeriksa kondisi. True = Success, False = Failure.</summary>
    public class ConditionNode : Node
    {
        private readonly Func<bool> condition;
        public ConditionNode(string name, Func<bool> condition) : base(name) { this.condition = condition; }
        public override string Kind => "CON";
        protected override NodeState Evaluate() => condition() ? NodeState.Success : NodeState.Failure;
    }
}
