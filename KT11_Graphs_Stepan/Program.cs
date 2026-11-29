namespace KT11_Graphs_Stepan;

internal class Program
{
    private const int Infinity = NetworkGraph.Infinity;

    [STAThread]
    private static void Main()
    {
        NetworkGraph channels;
        NetworkGraph cables;

        try
        {
            channels = new NetworkGraph(MapFiles.Load("graph1.json"), true);
            cables = new NetworkGraph(MapFiles.Load("graph2.json"), false);

            if (channels.Vertices.Count == 0 || cables.Vertices.Count == 0)
            {
                Console.WriteLine("Файлы graph1.json или graph2.json пустые.");
                Console.ReadLine();
                return;
            }

            Console.WriteLine("Каналы связи: " + channels.Vertices.Count + " корпусов, " + channels.Edges.Count + " каналов");
            Console.WriteLine("Кабельные участки: " + cables.Vertices.Count + " корпусов, " + cables.Edges.Count + " участков");
        }
        catch (Exception error)
        {
            Console.WriteLine("Не удалось прочитать данные: " + error.Message);
            Console.ReadLine();
            return;
        }

        bool work = true;

        while (work)
        {
            PrintMenu();
            string choice = Console.ReadLine() ?? "";

            switch (choice)
            {
                case "1":
                    GraphDrawer.Show(channels, "Сеть каналов связи между корпусами");
                    break;
                case "2":
                    CaseDijkstra(channels);
                    break;
                case "3":
                    CaseBellmanBonus(channels);
                    break;
                case "4":
                    CaseBellmanNegativeCycle(channels);
                    break;
                case "5":
                    CaseFloyd(channels);
                    break;
                case "6":
                    GraphDrawer.Show(cables, "Участки для прокладки кабеля");
                    break;
                case "7":
                    CasePrim(cables);
                    break;
                case "8":
                    CaseKruskal(cables);
                    break;
                case "9":
                    CaseTreeCheck(cables);
                    break;
                case "10":
                    CasePathQuestion(cables);
                    break;
                case "0":
                    work = false;
                    break;
                default:
                    Console.WriteLine("Нет такого пункта.");
                    break;
            }
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("=== СЕТЬ МЕЖДУ КОРПУСАМИ ===");
        Console.WriteLine("1 - граф каналов связи");
        Console.WriteLine("2 - Дейкстра: задержки от A");
        Console.WriteLine("3 - Беллман-Форд: бонус D -> E = -2");
        Console.WriteLine("4 - Беллман-Форд: добавить E -> B = -4");
        Console.WriteLine("5 - Флойд-Уоршелл: матрица и сверка строки A");
        Console.WriteLine("6 - граф кабельных участков");
        Console.WriteLine("7 - Прим из A");
        Console.WriteLine("8 - Краскал");
        Console.WriteLine("9 - проверка результатов MST");
        Console.WriteLine("10 - вопрос про путь A -> B");
        Console.WriteLine("0 - выход");
        Console.Write("Выбор: ");
    }

    private static void CaseDijkstra(NetworkGraph channels)
    {
        PathResult result = channels.Dijkstra("A");

        Console.WriteLine("Минимальная задержка от A до каждого корпуса:");

        foreach (string vertex in channels.Vertices)
        {
            if (!result.Distances.TryGetValue(vertex, out int distance))
            {
                Console.WriteLine("  A -> " + vertex + ": недостижим");
                continue;
            }

            Console.WriteLine("  A -> " + vertex + ": " + distance + " мс");
        }

        List<string> path = channels.BuildPath(result.Previous, "F");

        Console.WriteLine();
        Console.WriteLine("Маршрут A -> F: " + string.Join(" -> ", path));
        Console.WriteLine("Задержка: " + result.Distances["F"] + " мс");

        GraphDrawer.Show(channels, "Дейкстра: маршрут A -> F", path);
    }

    private static void CaseBellmanBonus(NetworkGraph channels)
    {
        NetworkGraph bonus = channels.Clone();
        bonus.SetWeight("D", "E", -2);

        Console.WriteLine("Вес D -> E заменён на -2 (бонус за переход).");
        Console.WriteLine();

        BellmanResult result = bonus.BellmanFord("A", "F");

        Console.WriteLine("Итерации релаксации:");

        foreach (string line in result.Table)
            Console.WriteLine("  " + line);

        Console.WriteLine();

        if (result.Path.Count == 0)
        {
            Console.WriteLine("Маршрута нет.");
            return;
        }

        Console.WriteLine("Самый дешёвый маршрут A -> F: " + string.Join(" -> ", result.Path));

        for (int i = 1; i < result.Path.Count; i++)
        {
            string from = result.Path[i - 1];
            string to = result.Path[i];
            Console.WriteLine("  " + from + " -> " + to + ": " + bonus.WeightOf(from, to) + " баллов");
        }

        Console.WriteLine();
        Console.WriteLine("Итого: " + result.Total + " баллов");

        GraphDrawer.Show(bonus, "Беллман-Форд: бонусный переход", result.Path);
    }

    private static void CaseBellmanNegativeCycle(NetworkGraph channels)
    {
        NetworkGraph broken = channels.Clone();
        broken.SetWeight("D", "E", -2);
        broken.AddEdge("E", "B", -4);

        Console.WriteLine("К бонусу D -> E = -2 добавлен канал E -> B = -4.");
        Console.WriteLine();

        BellmanResult result = broken.BellmanFord("A", "F");

        if (result.HasNegativeCycle)
        {
            Console.WriteLine("Обнаружен цикл отрицательного веса: " + string.Join(" -> ", result.Cycle));
            Console.WriteLine();
            Console.WriteLine("Считаем вес цикла: B -> D 5, D -> E -2, E -> B -4, итого -1.");
            Console.WriteLine("Каждый проход по циклу уменьшает стоимость, поэтому минимальной стоимости не существует.");
            Console.WriteLine("Ответ: конечного минимального маршрута из A в F нет.");
        }
        else
        {
            Console.WriteLine("Отрицательного цикла нет, минимальная стоимость: " + result.Total);
        }

        GraphDrawer.Show(broken, "Каналы с отрицательным циклом");
    }

    private static void CaseFloyd(NetworkGraph channels)
    {
        FloydResult result = channels.Floyd();

        Console.WriteLine("Матрица кратчайших расстояний (∞ — недостижимо):");
        Console.WriteLine();
        PrintMatrix(channels, result.Distances);

        PathResult dijkstra = channels.Dijkstra("A");
        int row = channels.IndexOf("A");
        bool same = true;

        for (int j = 0; j < channels.Vertices.Count; j++)
        {
            int floydValue = result.Distances[row, j];

            if (!dijkstra.Distances.TryGetValue(channels.Vertices[j], out int dijkstraValue))
                dijkstraValue = Infinity;

            if (floydValue != dijkstraValue)
                same = false;
        }

        Console.WriteLine();
        Console.WriteLine("Строка A совпадает с результатом Дейкстры: " + (same ? "да" : "нет"));
    }

    private static void CasePrim(NetworkGraph cables)
    {
        TreeResult result = cables.Prim("A");

        Console.WriteLine("Прим, старт A. Выбранные участки:");

        foreach (EdgeInfo edge in result.Edges)
            Console.WriteLine("  " + edge.From + " - " + edge.To + ": " + edge.Weight + " тыс. руб.");

        Console.WriteLine();
        Console.WriteLine("Участков: " + result.Edges.Count + ", общая стоимость: " + result.Total + " тыс. руб.");

        GraphDrawer.Show(cables, "Прим из A: выбранные участки", null, result);
    }

    private static void CaseKruskal(NetworkGraph cables)
    {
        TreeResult result = cables.Kruskal();

        Console.WriteLine("Краскал. Выбранные участки:");

        foreach (EdgeInfo edge in result.Edges)
            Console.WriteLine("  " + edge.From + " - " + edge.To + ": " + edge.Weight + " тыс. руб.");

        Console.WriteLine();
        Console.WriteLine("Участков: " + result.Edges.Count + ", общая стоимость: " + result.Total + " тыс. руб.");

        GraphDrawer.Show(cables, "Краскал: выбранные участки", null, result);
    }

    private static void CaseTreeCheck(NetworkGraph cables)
    {
        TreeResult prim = cables.Prim("A");
        TreeResult kruskal = cables.Kruskal();

        Console.WriteLine("Прим:    участков " + prim.Edges.Count + ", соединяет все корпуса: "
            + (cables.ConnectsAll(prim) ? "да" : "нет") + ", стоимость " + prim.Total);
        Console.WriteLine("Краскал: участков " + kruskal.Edges.Count + ", соединяет все корпуса: "
            + (cables.ConnectsAll(kruskal) ? "да" : "нет") + ", стоимость " + kruskal.Total);
        Console.WriteLine();

        bool five = prim.Edges.Count == 5 && kruskal.Edges.Count == 5;
        bool all = cables.ConnectsAll(prim) && cables.ConnectsAll(kruskal);
        bool sameCost = prim.Total == kruskal.Total;

        Console.WriteLine("Ровно пять участков в каждом дереве: " + (five ? "да" : "нет"));
        Console.WriteLine("Оба дерева соединяют все шесть корпусов: " + (all ? "да" : "нет"));
        Console.WriteLine("Стоимость одинаковая: " + (sameCost ? "да" : "нет"));

        if (five && all && sameCost)
        {
            Console.WriteLine();
            Console.WriteLine("Вывод: оба алгоритма построили минимальную кабельную сеть стоимостью " + prim.Total + " тыс. руб.");
        }
    }

    private static void CasePathQuestion(NetworkGraph cables)
    {
        TreeResult prim = cables.Prim("A");

        List<string> treePath = cables.PathInTree(prim, "A", "B");
        int treeLength = cables.PathLength(treePath);

        PathResult shortest = cables.Dijkstra("A");
        int graphLength = shortest.Distances["B"];

        Console.WriteLine("Путь A -> B в дереве Прима: " + string.Join(" -> ", treePath) + ", вес " + treeLength);
        Console.WriteLine("Кратчайший путь A -> B в полном графе: " + graphLength);
        Console.WriteLine();

        if (treeLength == graphLength)
            Console.WriteLine("Ответ: да, путь A -> B в дереве остаётся кратчайшим.");
        else
            Console.WriteLine("Ответ: нет, в дереве путь длиннее.");

        Console.WriteLine();
        Console.WriteLine("Но так бывает не для всех пар: например, B -> D.");

        List<string> treePathBD = cables.PathInTree(prim, "B", "D");
        int treeBD = cables.PathLength(treePathBD);
        int directBD = cables.WeightOf("B", "D");

        Console.WriteLine("  в дереве: " + string.Join(" -> ", treePathBD) + ", вес " + treeBD);
        Console.WriteLine("  прямой кабель B - D: " + directBD);
        Console.WriteLine("  значит остовное дерево соединяет все корпуса дешевле всего, но не гарантирует кратчайший путь между любой парой.");
    }

    private static void PrintMatrix(NetworkGraph graph, int[,] matrix)
    {
        Console.Write("       ");

        foreach (string vertex in graph.Vertices)
            Console.Write(vertex.PadLeft(7));

        Console.WriteLine();

        for (int i = 0; i < graph.Vertices.Count; i++)
        {
            Console.Write(graph.Vertices[i].PadRight(7));

            for (int j = 0; j < graph.Vertices.Count; j++)
            {
                string text = matrix[i, j] >= Infinity ? "∞" : matrix[i, j].ToString();
                Console.Write(text.PadLeft(7));
            }

            Console.WriteLine();
        }
    }
}
