
namespace ChangeSysPath.CalculationObjects
{
    /// <summary>
    /// Represents a directed graph with weighted edges for finding shortest paths using Dijkstra's algorithm.
    /// Edges are assumed to be bidirectional with equal weights in both directions.
    /// </summary>
    internal class Graph
    {
        // Dictionary to store edges: key is a node, value is a list of connected nodes (possible next nodes)
        private readonly Dictionary<string, List<string>> edges;

        // Dictionary to store weights: key is a tuple of (from_node, to_node), value is the weight between them
        private readonly Dictionary<(string, string), int> weights;

        /// <summary>
        /// Initializes a new instance of the Graph class with a list of node connections.
        /// this.edges is a dict of all possible next nodes
        /// e.g. {'X': ['A', 'B', 'C', 'E'], ...}
        /// this.weights has all the weights between two nodes,
        /// with the two nodes as a tuple as the key
        /// e.g. {('X', 'A'): 7, ('X', 'B'): 2, ...}
        /// </summary>
        /// <param name="netLinks">A list of tuples representing bidirectional edges between nodes (from_node, to_node).</param>
        public Graph(List<Tuple<string, string>> netLinks)
        {
            edges = new Dictionary<string, List<string>>();
            weights = new Dictionary<(string, string), int>();
            AddEdges(netLinks);
        }

        /// <summary>
        /// Adds multiple bidirectional edges to the graph from a list of node pairs.
        /// Each edge is assigned a default weight of 1.
        /// </summary>
        /// <param name="nodes">A list of tuples representing edges as (from_node, to_node).</param>
        private void AddEdges(List<Tuple<string, string>> nodes)
        {
            foreach (var nod in nodes)
            {
                AddEdge(nod.Item1, nod.Item2, 1);
            }
        }

        /// <summary>
        /// Adds a bidirectional edge between two nodes with a specified weight.
        /// Updates the edges and weights dictionaries for both directions.
        /// </summary>
        /// <param name="fromNode">The starting node of the edge.</param>
        /// <param name="toNode">The ending node of the edge.</param>
        /// <param name="weight">The weight of the edge between the nodes.</param>
        private void AddEdge(string fromNode, string toNode, int weight)
        {
            // Ensure the fromNode exists in edges dictionary with a list of connected nodes
            if (!edges.ContainsKey(fromNode))
            {
                edges[fromNode] = new List<string>();
            }

            // Add toNode to the list of connected nodes for fromNode
            edges[fromNode].Add(toNode);

            // Add the weight for the edge (fromNode -> toNode)
            weights[(fromNode, toNode)] = weight;
        }

        /// <summary>
        /// Finds the shortest path between two nodes using Dijkstra's algorithm.
        /// Returns a list of nodes representing the path from start to end.
        /// </summary>
        /// <param name="initial">The starting node.</param>
        /// <param name="end">The destination node.</param>
        /// <returns>A List<string> representing the shortest path from initial to end node.
        /// Returns a list with a single string "Route Not Possible" if no path exists.</returns>
        public List<string> Dijkstra(string initial, string end)
        {
            // Dictionary to store shortest paths: key is node, value is tuple of (previous node, total weight to this node)
            var shortestPaths = new Dictionary<string, (string Previous, int Weight)>();
            shortestPaths[initial] = (null, 0);

            var visited = new HashSet<string>();
            string currentNode = initial;

            while (currentNode != end)
            {
                visited.Add(currentNode);
                var destinations = edges.ContainsKey(currentNode) ? edges[currentNode] : new List<string>();
                int weightToCurrentNode = shortestPaths[currentNode].Weight;

                // Evaluate each connected node (destination) from current node
                foreach (var nextNode in destinations)
                {
                    int weight = weights[(currentNode, nextNode)] + weightToCurrentNode;
                    if (!shortestPaths.ContainsKey(nextNode))
                    {
                        shortestPaths[nextNode] = (currentNode, weight);
                    }
                    else
                    {
                        int currentShortestWeight = shortestPaths[nextNode].Weight;
                        if (currentShortestWeight > weight)
                        {
                            shortestPaths[nextNode] = (currentNode, weight);
                        }
                    }
                }

                // Find unvisited nodes with known paths
                var nextDestinations = shortestPaths
                    .Where(kv => !visited.Contains(kv.Key))
                    .ToDictionary(kv => kv.Key, kv => kv.Value);

                if (nextDestinations.Count == 0)
                {
                    return new List<string> { "Route Not Possible" };
                }

                // Select the unvisited node with the lowest total weight as the next current node
                currentNode = nextDestinations
                    .OrderBy(kv => kv.Value.Weight)
                    .First()
                    .Key;
            }

            // Reconstruct the shortest path by working backwards from the end node
            var path = new List<string>();
            currentNode = end;

            while (currentNode != null)
            {
                path.Add(currentNode);
                currentNode = shortestPaths[currentNode].Previous;
            }

            // Reverse the path to get it from start to end
            path.Reverse();
            return path;
        }
    }
}