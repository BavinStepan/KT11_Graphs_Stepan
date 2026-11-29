namespace KT11_Graphs_Stepan;

public class Arc
{
    public string To { get; set; } = "";
    public int Weight { get; set; }
}

public class PathResult
{
    public Dictionary<string, int> Distances { get; set; } = new();
    public Dictionary<string, string?> Previous { get; set; } = new();
    public List<string> Path { get; set; } = new();
    public int Total { get; set; }
}

public class BellmanResult : PathResult
{
    public List<string> Table { get; set; } = new();
    public bool HasNegativeCycle { get; set; }
    public List<string> Cycle { get; set; } = new();
}

public class FloydResult
{
    public int[,] Distances { get; set; } = new int[0, 0];
    public bool HasNegativeCycle { get; set; }
}

public class TreeResult
{
    public List<EdgeInfo> Edges { get; set; } = new();
    public int Total { get; set; }
}

public class NetworkGraph
{
    public const int Infinity = 1000000;

    private readonly List<string> vertices = new();
    private readonly List<EdgeInfo> edges = new();

    public NetworkGraph(MapData map, bool directed)
    {
        IsDirected = directed;

        foreach (VertexInfo vertex in map.Vertices)
        {
            if (vertex.Id != "" && !vertices.Contains(vertex.Id))
                vertices.Add(vertex.Id);
        }

        foreach (EdgeInfo edge in map.Edges)
        {
            if (!vertices.Contains(edge.From)) vertices.Add(edge.From);
            if (!vertices.Contains(edge.To)) vertices.Add(edge.To);
            edges.Add(new EdgeInfo { From = edge.From, To = edge.To, Weight = edge.Weight });
        }
    }

    public bool IsDirected { get; }

    public IReadOnlyList<string> Vertices => vertices;

    public IReadOnlyList<EdgeInfo> Edges => edges;

    public int IndexOf(string id) => vertices.IndexOf(id);

    public void SetWeight(string from, string to, int weight)
    {
        foreach (EdgeInfo edge in edges)
        {
            if (edge.From == from && edge.To == to)
                edge.Weight = weight;
        }
    }

    public void AddEdge(string from, string to, int weight)
    {
        edges.Add(new EdgeInfo { From = from, To = to, Weight = weight });
    }

    public NetworkGraph Clone()
    {
        MapData map = new();

        foreach (string vertex in vertices)
            map.Vertices.Add(new VertexInfo { Id = vertex });

        foreach (EdgeInfo edge in edges)
            map.Edges.Add(new EdgeInfo { From = edge.From, To = edge.To, Weight = edge.Weight });

        return new NetworkGraph(map, IsDirected);
    }

    public List<Arc> Neighbours(string from)
    {
        List<Arc> result = new();

        foreach (EdgeInfo edge in edges)
        {
            if (edge.From == from)
                result.Add(new Arc { To = edge.To, Weight = edge.Weight });
            else if (!IsDirected && edge.To == from)
                result.Add(new Arc { To = edge.From, Weight = edge.Weight });
        }

        return result;
    }

    public PathResult Dijkstra(string start)
    {
        PathResult result = new();

        if (!vertices.Contains(start))
            return result;

        Dictionary<string, int> distance = new();
        Dictionary<string, string?> previous = new();

        foreach (string vertex in vertices)
        {
            distance[vertex] = Infinity;
            previous[vertex] = null;
        }

        distance[start] = 0;
        HashSet<string> visited = new();

        while (true)
        {
            string? current = null;
            int best = Infinity;

            foreach (string vertex in vertices)
            {
                if (visited.Contains(vertex) || distance[vertex] >= best)
                    continue;

                best = distance[vertex];
                current = vertex;
            }

            if (current == null)
                break;

            visited.Add(current);

            foreach (Arc arc in Neighbours(current))
            {
                if (visited.Contains(arc.To))
                    continue;

                int candidate = distance[current] + arc.Weight;

                if (candidate < distance[arc.To])
                {
                    distance[arc.To] = candidate;
                    previous[arc.To] = current;
                }
            }
        }

        foreach (var pair in distance)
        {
            if (pair.Value < Infinity)
                result.Distances[pair.Key] = pair.Value;
        }

        result.Previous = previous;
        return result;
    }

    public List<string> BuildPath(Dictionary<string, string?> previous, string target)
    {
        List<string> path = new();
        string? step = target;

        while (step != null)
        {
            path.Add(step);
            step = previous[step];
        }

        path.Reverse();
        return path;
    }

    public BellmanResult BellmanFord(string start, string target)
    {
        BellmanResult result = new();

        if (!vertices.Contains(start) || !vertices.Contains(target))
            return result;

        Dictionary<string, int> distance = new();
        Dictionary<string, string?> previous = new();

        foreach (string vertex in vertices)
        {
            distance[vertex] = Infinity;
            previous[vertex] = null;
        }

        distance[start] = 0;

        for (int pass = 1; pass <= vertices.Count - 1; pass++)
        {
            bool changed = false;

            foreach (string from in vertices)
            {
                foreach (Arc arc in Neighbours(from))
                {
                    if (distance[from] == Infinity)
                        continue;

                    int candidate = distance[from] + arc.Weight;

                    if (candidate >= distance[arc.To])
                        continue;

                    distance[arc.To] = candidate;
                    previous[arc.To] = from;
                    changed = true;
                }
            }

            result.Table.Add("итерация " + pass + ": " + Text(distance));

            if (!changed)
                break;
        }

        foreach (string from in vertices)
        {
            foreach (Arc arc in Neighbours(from))
            {
                if (distance[from] == Infinity)
                    continue;

                if (distance[from] + arc.Weight < distance[arc.To])
                {
                    result.HasNegativeCycle = true;
                    result.Cycle = FindCycle(previous, arc.To);
                    break;
                }
            }

            if (result.HasNegativeCycle)
                break;
        }

        if (result.HasNegativeCycle)
            return result;

        foreach (var pair in distance)
        {
            if (pair.Value < Infinity)
                result.Distances[pair.Key] = pair.Value;
        }

        if (result.Distances.ContainsKey(target))
        {
            result.Path = BuildPath(previous, target);
            result.Total = distance[target];
        }

        return result;
    }

    public FloydResult Floyd()
    {
        int count = vertices.Count;
        FloydResult result = new();
        result.Distances = new int[count, count];

        for (int i = 0; i < count; i++)
        {
            for (int j = 0; j < count; j++)
                result.Distances[i, j] = i == j ? 0 : Infinity;
        }

        foreach (EdgeInfo edge in edges)
        {
            int from = IndexOf(edge.From);
            int to = IndexOf(edge.To);

            if (from < 0 || to < 0)
                continue;

            if (edge.Weight < result.Distances[from, to])
                result.Distances[from, to] = edge.Weight;

            if (!IsDirected && edge.Weight < result.Distances[to, from])
                result.Distances[to, from] = edge.Weight;
        }

        for (int k = 0; k < count; k++)
        {
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (result.Distances[i, k] >= Infinity || result.Distances[k, j] >= Infinity)
                        continue;

                    int candidate = result.Distances[i, k] + result.Distances[k, j];

                    if (candidate < result.Distances[i, j])
                        result.Distances[i, j] = candidate;
                }
            }
        }

        for (int i = 0; i < count; i++)
        {
            if (result.Distances[i, i] < 0)
                result.HasNegativeCycle = true;
        }

        return result;
    }

    public TreeResult Prim(string start)
    {
        TreeResult result = new();

        if (!vertices.Contains(start))
            return result;

        HashSet<string> tree = new() { start };

        while (true)
        {
            EdgeInfo? best = null;

            foreach (EdgeInfo edge in edges)
            {
                bool fromInside = tree.Contains(edge.From);
                bool toInside = tree.Contains(edge.To);

                if (fromInside == toInside)
                    continue;

                if (best == null || edge.Weight < best.Weight)
                    best = edge;
            }

            if (best == null)
                break;

            tree.Add(tree.Contains(best.From) ? best.To : best.From);
            result.Edges.Add(best);
            result.Total += best.Weight;
        }

        return result;
    }

    public TreeResult Kruskal()
    {
        TreeResult result = new();
        Dictionary<string, string> parent = new();

        foreach (string vertex in vertices)
            parent[vertex] = vertex;

        foreach (EdgeInfo edge in edges.OrderBy(edge => edge.Weight))
        {
            string rootFrom = Root(parent, edge.From);
            string rootTo = Root(parent, edge.To);

            if (rootFrom == rootTo)
                continue;

            parent[rootFrom] = rootTo;
            result.Edges.Add(edge);
            result.Total += edge.Weight;
        }

        return result;
    }

    public int WeightOf(string from, string to)
    {
        foreach (EdgeInfo edge in edges)
        {
            if (edge.From == from && edge.To == to)
                return edge.Weight;

            if (!IsDirected && edge.To == from && edge.From == to)
                return edge.Weight;
        }

        return Infinity;
    }

    public int PathLength(List<string> path)
    {
        int total = 0;

        for (int i = 1; i < path.Count; i++)
            total += WeightOf(path[i - 1], path[i]);

        return total;
    }

    public List<string> PathInTree(TreeResult tree, string from, string to)
    {
        Dictionary<string, string?> previous = new() { [from] = null };
        Queue<string> queue = new();
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();

            foreach (EdgeInfo edge in tree.Edges)
            {
                string? next = null;

                if (edge.From == current)
                    next = edge.To;
                else if (edge.To == current)
                    next = edge.From;

                if (next == null || previous.ContainsKey(next))
                    continue;

                previous[next] = current;
                queue.Enqueue(next);
            }
        }

        if (!previous.ContainsKey(to))
            return new List<string>();

        return BuildPath(previous, to);
    }

    public bool ConnectsAll(TreeResult tree)
    {
        if (tree.Edges.Count != vertices.Count - 1)
            return false;

        return vertices.All(vertex => PathInTree(tree, vertices[0], vertex).Count > 0);
    }

    private static string Text(Dictionary<string, int> distance)
    {
        List<string> parts = new();

        foreach (var pair in distance)
        {
            if (pair.Value < Infinity)
                parts.Add(pair.Key + "=" + pair.Value);
        }

        return string.Join(", ", parts);
    }

    private List<string> FindCycle(Dictionary<string, string?> previous, string startOfCycle)
    {
        List<string> cycle = new();
        string? step = startOfCycle;

        for (int i = 0; i < vertices.Count && step != null; i++)
            step = previous[step];

        if (step == null)
            return cycle;

        string current = step;

        do
        {
            cycle.Add(current);
            current = previous[current] ?? step;
        }
        while (current != step && cycle.Count <= vertices.Count);

        cycle.Reverse();

        if (cycle.Count > 0)
            cycle.Add(cycle[0]);

        return cycle;
    }

    private static string Root(Dictionary<string, string> parent, string city)
    {
        string current = city;

        while (parent[current] != current)
            current = parent[current];

        return current;
    }
}
