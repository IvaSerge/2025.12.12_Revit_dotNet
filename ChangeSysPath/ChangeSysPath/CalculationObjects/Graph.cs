
namespace ChangeSysPath.CalculationObjects
{
    /// <summary>
    /// Represents a directed graph for finding shortest paths using Breadth-First Search (BFS).
    /// Edges are unidirectional, and no weights are stored since BFS finds paths based on edge count.
    /// </summary>
    internal class Graph
    {
        // Dictionary to store edges: key is a node, value is a list of connected nodes (possible next nodes)
        private readonly Dictionary<string, List<string>> edges;

        /// <summary>
        /// Initializes a new instance of the Graph class with a list of node connections.
        /// </summary>
        /// <param name="netLinks">A list of tuples representing unidirectional edges between nodes (from_node, to_node).</param>
        public Graph(List<Tuple<string, string>> netLinks)
        {
            edges = new Dictionary<string, List<string>>();
            AddEdges(netLinks);
        }

        /// <summary>
        /// Adds multiple unidirectional edges to the graph from a list of node pairs.
        /// </summary>
        /// <param name="nodes">A list of tuples representing edges as (from_node, to_node).</param>
        private void AddEdges(List<Tuple<string, string>> nodes)
        {
            foreach (var nod in nodes)
            {
                AddEdge(nod.Item1, nod.Item2);
            }
        }

        /// <summary>
        /// Adds a unidirectional edge between two nodes.
        /// Updates the edges dictionary for the specified direction only.
        /// </summary>
        /// <param name="fromNode">The starting node of the edge.</param>
        /// <param name="toNode">The ending node of the edge.</param>
        private void AddEdge(string fromNode, string toNode)
        {
            if (!edges.ContainsKey(fromNode))
            {
                edges[fromNode] = new List<string>();
            }
            edges[fromNode].Add(toNode);
        }

        /// <summary>
        /// Finds the shortest path between two nodes using Breadth-First Search (BFS).
        /// Suitable for unweighted graphs where the shortest path is based on the number of edges.
        /// </summary>
        /// <param name="initial">The starting node.</param>
        /// <param name="end">The destination node.</param>
        /// <returns>A List<string> representing the shortest path from initial to end node in terms of number of edges.
        /// Returns an empty list if no path exists.</returns>
        public List<string> FindShortestPath(string initial, string end)
        {
            var previous = new Dictionary<string, string>();
            var queue = new Queue<string>();
            var visited = new HashSet<string>();

            queue.Enqueue(initial);
            visited.Add(initial);
            previous[initial] = null;

            while (queue.Count > 0)
            {
                string currentNode = queue.Dequeue();
                if (currentNode == end) break;

                var destinations = edges.ContainsKey(currentNode) ? edges[currentNode] : new List<string>();
                foreach (var nextNode in destinations)
                {
                    if (!visited.Contains(nextNode))
                    {
                        visited.Add(nextNode);
                        previous[nextNode] = currentNode;
                        queue.Enqueue(nextNode);
                    }
                }
            }

            // Reconstruct path if end node was reached
            if (!previous.ContainsKey(end))
            {
                return new List<string>();
            }

            var path = new List<string>();
            string current = end;
            while (current != null)
            {
                path.Add(current);
                current = previous[current];
            }
            path.Reverse();
            return path;
        }
    }
}