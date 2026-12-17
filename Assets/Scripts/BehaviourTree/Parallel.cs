using System.Collections.Generic;

namespace BT
{
    public enum ParallelPolicy { RequireAll, RequireOne }

    /// <summary>
    /// Composite paralel: SEMUA child di-tick setiap frame.
    /// RequireOne : Success jika minimal satu Success; Failure jika semua Failure.
    /// RequireAll : Failure jika ada yang Failure; Success jika semua Success.
    /// </summary>
    public class Parallel : Node
    {
        private readonly Node[] children;
        private readonly ParallelPolicy policy;

        public Parallel(string name, ParallelPolicy policy, params Node[] children) : base(name)
        {
            this.policy = policy;
            this.children = children;
        }

        public override IReadOnlyList<Node> Children => children;
        public override string Kind => "PAR";

        protected override NodeState Evaluate()
        {
            int success = 0, failure = 0, running = 0;
            foreach (var child in children)
            {
                switch (child.Tick())
                {
                    case NodeState.Success: success++; break;
                    case NodeState.Failure: failure++; break;
                    default: running++; break;
                }
            }

            if (policy == ParallelPolicy.RequireOne)
            {
                if (success > 0) return NodeState.Success;
                if (running > 0) return NodeState.Running;
                return NodeState.Failure;
            }

            if (failure > 0) return NodeState.Failure;
            if (running > 0) return NodeState.Running;
            return NodeState.Success;
        }
    }
}
