using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KT11_Graphs_Stepan;

public static class GraphDrawer
{
    private const int CanvasWidth = 1500;
    private const int CanvasHeight = 780;
    private const float Radius = 30f;

    private static readonly Color NodeColor = Color.FromArgb(41, 98, 170);
    private static readonly Color TreeColor = Color.FromArgb(39, 174, 96);
    private static readonly Color EdgeColor = Color.FromArgb(175, 175, 175);
    private static readonly Color NegativeColor = Color.FromArgb(200, 60, 60);

    public static void Show(NetworkGraph graph, string title, List<string>? path = null, TreeResult? tree = null)
    {
        Bitmap bitmap = new Bitmap(CanvasWidth, CanvasHeight);
        Draw(bitmap, graph, title, path, tree);

        Form form = new Form
        {
            Text = title,
            ClientSize = new Size(CanvasWidth, CanvasHeight),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Color.White
        };

        PictureBox picture = new PictureBox
        {
            Dock = DockStyle.Fill,
            Image = bitmap
        };

        form.Controls.Add(picture);
        form.ShowDialog();

        form.Dispose();
        bitmap.Dispose();
    }

    private static void Draw(Bitmap bitmap, NetworkGraph graph, string title, List<string>? path, TreeResult? tree)
    {
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.White);

        Font titleFont = new Font("Segoe UI", 14, FontStyle.Bold);
        Font nodeFont = new Font("Segoe UI", 11, FontStyle.Bold);
        Font smallFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        graphics.DrawString(title, titleFont, Brushes.Black, 20, 15);

        Dictionary<string, PointF> positions = MakePositions(graph);
        HashSet<string> treeKeys = new();
        HashSet<string> pathKeys = new();
        HashSet<string> pathNodes = path == null ? new HashSet<string>() : new HashSet<string>(path);

        if (tree != null)
        {
            foreach (EdgeInfo edge in tree.Edges)
                treeKeys.Add(Key(edge.From, edge.To));
        }

        if (path != null)
        {
            for (int i = 0; i < path.Count - 1; i++)
                pathKeys.Add(Key(path[i], path[i + 1]));
        }

        using Pen edgePen = new Pen(EdgeColor, 1.8f);
        using Pen greenPen = new Pen(TreeColor, 4.5f);
        using Pen negativePen = new Pen(NegativeColor, 3f);
        negativePen.DashStyle = DashStyle.Dash;

        List<(string Text, PointF Point, Color Color)> labels = new();

        foreach (EdgeInfo edge in graph.Edges)
        {
            if (!positions.ContainsKey(edge.From) || !positions.ContainsKey(edge.To))
                continue;

            string key = Key(edge.From, edge.To);
            bool highlighted = treeKeys.Contains(key) || pathKeys.Contains(key);

            Pen pen = edge.Weight < 0 ? negativePen : highlighted ? greenPen : edgePen;
            Color labelColor = edge.Weight < 0 ? NegativeColor : highlighted ? TreeColor : Color.FromArgb(65, 65, 65);

            DrawEdge(graphics, positions[edge.From], positions[edge.To], pen, graph.IsDirected);
            labels.Add((edge.Weight.ToString(), LabelPoint(positions[edge.From], positions[edge.To]), labelColor));
        }

        foreach (string id in graph.Vertices)
        {
            PointF point = positions[id];
            bool inTree = pathNodes.Contains(id);

            if (tree != null)
            {
                foreach (EdgeInfo edge in tree.Edges)
                {
                    if (edge.From == id || edge.To == id)
                        inTree = true;
                }
            }

            using SolidBrush brush = new SolidBrush(inTree ? TreeColor : NodeColor);
            RectangleF circle = new RectangleF(point.X - Radius, point.Y - Radius, Radius * 2, Radius * 2);
            graphics.FillEllipse(brush, circle);
            graphics.DrawEllipse(Pens.White, circle);

            SizeF text = graphics.MeasureString(id, nodeFont);
            graphics.DrawString(id, nodeFont, Brushes.White, point.X - text.Width / 2, point.Y - text.Height / 2);
        }

        foreach (var label in labels)
            DrawLabel(graphics, smallFont, label.Text, label.Point, label.Color);

        DrawLegend(graphics, smallFont, graph.IsDirected, tree != null);

        titleFont.Dispose();
        nodeFont.Dispose();
        smallFont.Dispose();
    }

    private static Dictionary<string, PointF> MakePositions(NetworkGraph graph)
    {
        Dictionary<string, PointF> positions = new();
        List<string> order = graph.Vertices.ToList();

        float centerX = CanvasWidth / 2f;
        float centerY = CanvasHeight / 2f + 35f;
        float radiusX = CanvasWidth / 2f - 230f;
        float radiusY = CanvasHeight / 2f - 140f;

        for (int i = 0; i < order.Count; i++)
        {
            double angle = 2 * Math.PI * i / order.Count - Math.PI / 2;

            positions[order[i]] = new PointF(
                centerX + (float)(radiusX * Math.Cos(angle)),
                centerY + (float)(radiusY * Math.Sin(angle)));
        }

        return positions;
    }

    private static void DrawEdge(Graphics graphics, PointF from, PointF to, Pen pen, bool arrow)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = (float)Math.Sqrt(dx * dx + dy * dy);

        if (length < 1f)
            return;

        float ux = dx / length;
        float uy = dy / length;

        PointF start = new PointF(from.X + ux * (Radius + 2), from.Y + uy * (Radius + 2));
        PointF end = new PointF(to.X - ux * (Radius + 6), to.Y - uy * (Radius + 6));

        graphics.DrawLine(pen, start, end);

        if (!arrow)
            return;

        float head = 13f;
        float half = 6f;

        PointF basePoint = new PointF(end.X - ux * head, end.Y - uy * head);
        PointF left = new PointF(basePoint.X - uy * half, basePoint.Y + ux * half);
        PointF right = new PointF(basePoint.X + uy * half, basePoint.Y - ux * half);

        using SolidBrush brush = new SolidBrush(pen.Color);
        graphics.FillPolygon(brush, new[] { end, left, right });
    }

    private static PointF LabelPoint(PointF from, PointF to)
    {
        float along = 0.42f;
        float pointX = from.X + (to.X - from.X) * along;
        float pointY = from.Y + (to.Y - from.Y) * along;
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = (float)Math.Sqrt(dx * dx + dy * dy);

        if (length < 1f)
            return new PointF(pointX, pointY);

        float ux = dx / length;
        float uy = dy / length;

        return new PointF(pointX - uy * 17f, pointY + ux * 17f);
    }

    private static void DrawLabel(Graphics graphics, Font font, string text, PointF point, Color color)
    {
        SizeF size = graphics.MeasureString(text, font);
        RectangleF box = new RectangleF(point.X - size.Width / 2 - 3, point.Y - size.Height / 2 - 1,
            size.Width + 6, size.Height + 2);

        using SolidBrush background = new SolidBrush(Color.White);
        graphics.FillRectangle(background, box);

        using SolidBrush brush = new SolidBrush(color);
        graphics.DrawString(text, font, brush, box.X + 3, box.Y + 1);
    }

    private static void DrawLegend(Graphics graphics, Font font, bool directed, bool withTree)
    {
        float x = CanvasWidth - 430f;
        float y = 24f;

        using Pen greenPen = new Pen(TreeColor, 4f);
        graphics.DrawLine(greenPen, x, y + 7, x + 26, y + 7);
        graphics.DrawString(withTree ? "выбранные участки" : "маршрут", font, Brushes.Black, x + 32, y);

        if (!directed)
            return;

        using Pen negativePen = new Pen(NegativeColor, 3f);
        negativePen.DashStyle = DashStyle.Dash;
        graphics.DrawLine(negativePen, x + 200, y + 7, x + 226, y + 7);
        graphics.DrawString("отрицательный вес", font, Brushes.Black, x + 232, y);
    }

    private static string Key(string first, string second)
    {
        return string.CompareOrdinal(first, second) < 0 ? first + "|" + second : second + "|" + first;
    }
}
