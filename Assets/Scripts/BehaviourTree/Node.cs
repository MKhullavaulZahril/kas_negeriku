using System.Collections.Generic;
using UnityEngine;

namespace BT
{
    public enum NodeState { Running, Success, Failure }

    /// <summary>Kelas dasar semua node Behaviour Tree.</summary>
    public abstract class Node
    {
        private static readonly Node[] NoChildren = new Node[0];

        public readonly string Name;
        public NodeState LastState { get; private set; }
        public int LastTickFrame { get; private set; } = -1;

        public virtual IReadOnlyList<Node> Children => NoChildren;
        public virtual string Kind => "NODE";

        protected Node(string name) { Name = name; }

        /// <summary>Dipanggil setiap frame oleh parent / root.</summary>
        public NodeState Tick()
        {
            LastTickFrame = Time.frameCount;
            LastState = Evaluate();
            return LastState;
        }

        protected abstract NodeState Evaluate();
    }
}
