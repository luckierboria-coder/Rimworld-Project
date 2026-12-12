using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    public enum MSFPatrolLoopMode : byte
    {
        Loop,
        PingPong
    }

    /// <summary>
    /// A patrol route is ordered map coordinates only. It never owns or creates
    /// Thing, Building, Designation or terrain objects to represent its nodes.
    /// </summary>
    public sealed class MSFPatrolRoute : IExposable
    {
        private static readonly Color[] Palette =
        {
            new Color(0.95f, 0.35f, 0.30f),
            new Color(0.30f, 0.65f, 0.95f),
            new Color(0.40f, 0.85f, 0.45f),
            new Color(0.98f, 0.80f, 0.25f),
            new Color(0.75f, 0.45f, 0.95f),
            new Color(0.98f, 0.60f, 0.25f),
            new Color(0.35f, 0.90f, 0.85f),
            new Color(0.95f, 0.55f, 0.80f)
        };

        public int id;
        public string name;
        public int priority = 2;
        public MSFPatrolLoopMode loopMode = MSFPatrolLoopMode.Loop;
        public int colorIndex;
        // -1 means inherit the global patrol dwell setting.
        public int defaultDwellTicks = -1;
        public List<IntVec3> nodes = new List<IntVec3>();
        // Aligned with nodes; -1 means inherit route/global dwell.
        public List<int> nodeDwellTicks = new List<int>();

        public MSFPatrolRoute() { }

        internal MSFPatrolRoute(int routeId)
        {
            id = routeId;
            colorIndex = (routeId - 1) % Palette.Length;
        }

        public int Id => id;
        public int Priority
        {
            get => priority;
            set => priority = Mathf.Clamp(value, 0, 4);
        }
        public int NodeCount => nodes?.Count ?? 0;
        public Color Color => Palette[((colorIndex % Palette.Length) + Palette.Length) % Palette.Length];
        public string Label => name.NullOrEmpty() ? "MFSF_RouteDefaultName".Translate(id).ToString() : name;

        public void ExposeData()
        {
            Scribe_Values.Look(ref id, "id");
            Scribe_Values.Look(ref name, "name");
            Scribe_Values.Look(ref priority, "priority", 2);
            Scribe_Values.Look(ref loopMode, "loopMode", MSFPatrolLoopMode.Loop);
            Scribe_Values.Look(ref colorIndex, "colorIndex");
            Scribe_Values.Look(ref defaultDwellTicks, "defaultDwellTicks", -1);
            Scribe_Collections.Look(ref nodes, "nodes", LookMode.Value);
            Scribe_Collections.Look(ref nodeDwellTicks, "nodeDwellTicks", LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                nodes ??= new List<IntVec3>();
                nodeDwellTicks ??= new List<int>();
                while (nodeDwellTicks.Count < nodes.Count) nodeDwellTicks.Add(-1);
                if (nodeDwellTicks.Count > nodes.Count)
                    nodeDwellTicks.RemoveRange(nodes.Count, nodeDwellTicks.Count - nodes.Count);
                priority = Mathf.Clamp(priority, 0, 4);
                colorIndex = ((colorIndex % Palette.Length) + Palette.Length) % Palette.Length;
                defaultDwellTicks = Mathf.Clamp(defaultDwellTicks, -1, 3600);
                for (int i = 0; i < nodeDwellTicks.Count; i++)
                    nodeDwellTicks[i] = Mathf.Clamp(nodeDwellTicks[i], -1, 3600);
                if (loopMode != MSFPatrolLoopMode.Loop && loopMode != MSFPatrolLoopMode.PingPong)
                    loopMode = MSFPatrolLoopMode.Loop;
            }
        }

        public int IndexOf(IntVec3 cell) => nodes?.IndexOf(cell) ?? -1;

        public bool AddNode(IntVec3 cell)
        {
            if (nodes == null) nodes = new List<IntVec3>();
            if (nodeDwellTicks == null) nodeDwellTicks = new List<int>();
            if (nodes.Contains(cell)) return false;
            nodes.Add(cell);
            nodeDwellTicks.Add(-1);
            return true;
        }

        public bool InsertNode(int index, IntVec3 cell)
        {
            if (nodes == null) nodes = new List<IntVec3>();
            if (nodeDwellTicks == null) nodeDwellTicks = new List<int>();
            if (nodes.Contains(cell)) return false;
            index = Mathf.Clamp(index, 0, nodes.Count);
            nodes.Insert(index, cell);
            nodeDwellTicks.Insert(index, -1);
            return true;
        }

        public bool RemoveNodeAt(int index)
        {
            if (nodes == null || index < 0 || index >= nodes.Count) return false;
            nodes.RemoveAt(index);
            if (nodeDwellTicks != null && index < nodeDwellTicks.Count)
                nodeDwellTicks.RemoveAt(index);
            return true;
        }

        public bool MoveNode(int index, int delta)
        {
            if (nodes == null || index < 0 || index >= nodes.Count) return false;
            int destination = Mathf.Clamp(index + delta, 0, nodes.Count - 1);
            if (destination == index) return false;
            IntVec3 cell = nodes[index];
            int dwell = nodeDwellTicks != null && index < nodeDwellTicks.Count
                ? nodeDwellTicks[index] : -1;
            nodes.RemoveAt(index);
            if (nodeDwellTicks != null && index < nodeDwellTicks.Count)
                nodeDwellTicks.RemoveAt(index);
            nodes.Insert(destination, cell);
            nodeDwellTicks.Insert(destination, dwell);
            return true;
        }

        public bool SetNodeDwellTicks(int index, int ticks)
        {
            if (nodes == null || index < 0 || index >= nodes.Count) return false;
            while (nodeDwellTicks.Count < nodes.Count) nodeDwellTicks.Add(-1);
            nodeDwellTicks[index] = Mathf.Clamp(ticks, -1, 3600);
            return true;
        }

        public int DwellTicksForNode(int index, int globalDefault)
        {
            if (index >= 0 && nodeDwellTicks != null && index < nodeDwellTicks.Count &&
                nodeDwellTicks[index] >= 0) return nodeDwellTicks[index];
            if (defaultDwellTicks >= 0) return defaultDwellTicks;
            return Mathf.Clamp(globalDefault, 0, 3600);
        }

        public bool TryNextIndex(int currentIndex, int currentDirection,
            out int nextIndex, out int nextDirection)
        {
            nextIndex = -1;
            nextDirection = currentDirection < 0 ? -1 : 1;
            int count = NodeCount;
            if (count < 2 || currentIndex < 0 || currentIndex >= count) return false;

            if (loopMode == MSFPatrolLoopMode.Loop)
            {
                nextDirection = 1;
                nextIndex = (currentIndex + 1) % count;
                return true;
            }

            int candidate = currentIndex + nextDirection;
            if (candidate < 0 || candidate >= count)
            {
                nextDirection = -nextDirection;
                candidate = currentIndex + nextDirection;
            }
            if (candidate < 0 || candidate >= count) return false;
            nextIndex = candidate;
            return true;
        }
    }
}
