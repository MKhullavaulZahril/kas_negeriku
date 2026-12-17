using System.Collections.Generic;
using UnityEngine;

namespace BT
{
    /// <summary>
    /// Decorator: child hanya boleh dijalankan jika masa tunggu sudah lewat.
    /// Saat masih cooldown -> Failure. Cooldown dimulai ketika child Success.
    /// </summary>
    public class Cooldown : Node
    {
        private readonly Node[] child;
        private readonly float duration;
        private float readyAt;

        public Cooldown(string name, float duration, Node child) : base(name)
        {
            this.duration = duration;
            this.child = new[] { child };
        }

        public override IReadOnlyList<Node> Children => child;
        public override string Kind => "CD";

        protected override NodeState Evaluate()
        {
            if (Time.time < readyAt) return NodeState.Failure;
            var state = child[0].Tick();
            if (state == NodeState.Success) readyAt = Time.time + duration;
            return state;
        }
    }
}
