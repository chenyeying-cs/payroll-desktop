using System.Drawing.Drawing2D;

namespace SalaryMS.Controls;

public enum ChartMode { Bar, Line }

/// <summary>轻量统计图控件：柱状图/折线图，用于首页部门分布和报表趋势展示。</summary>
public sealed class ChartPanel : Panel
{
    public ChartMode Mode { get; set; } = ChartMode.Bar;
    public string Unit { get; set; } = "";
    public Color SeriesColor { get; set; } = UiTheme.Accent;
    public List<(string Label, decimal Value)> Data { get; } = new();

    public ChartPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
    }

    public void SetData(IEnumerable<(string Label, decimal Value)> data)
    {
        Data.Clear();
        Data.AddRange(data);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        if (Data.Count == 0)
        {
            using var f = new Font("Microsoft YaHei UI", 9F);
            using var brush = new SolidBrush(UiTheme.TextMuted);
            g.DrawString("暂无数据", f, brush, new PointF(Width / 2f - 24, Height / 2f - 8));
            return;
        }

        const int left = 54, right = 18, top = 26, bottom = 48;
        var plot = new Rectangle(left, top, Math.Max(10, Width - left - right), Math.Max(10, Height - top - bottom));
        var max = Data.Max(d => d.Value);
        if (max <= 0) max = 1;
        var niceMax = NiceCeil(max, 4);

        using var axisPen = new Pen(Color.FromArgb(214, 220, 228));
        using var gridPen = new Pen(Color.FromArgb(236, 240, 244));
        using var textBrush = new SolidBrush(UiTheme.TextMuted);
        using var font = new Font("Microsoft YaHei UI", 8F);
        using var valueFont = new Font("Microsoft YaHei UI", 7.5F);

        for (var i = 0; i <= 4; i++)
        {
            var y = plot.Bottom - plot.Height * i / 4;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            var v = niceMax * i / 4;
            var text = v >= 10000 ? (v / 10000m).ToString("0.#") + "万" : v.ToString("0.#");
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, textBrush, plot.Left - size.Width - 6, y - size.Height / 2);
        }
        g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
        g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

        var slot = plot.Width / (float)Data.Count;
        if (Mode == ChartMode.Bar)
        {
            for (var i = 0; i < Data.Count; i++)
            {
                var h = plot.Height * (float)(Data[i].Value / niceMax);
                var barWidth = Math.Min(46f, slot * 0.46f);
                var x = plot.Left + slot * i + (slot - barWidth) / 2;
                var rect = new RectangleF(x, plot.Bottom - h, barWidth, h);
                using var brush = new LinearGradientBrush(rect, SeriesColor, ControlPaint.Light(SeriesColor, 0.45f), 90f);
                if (h > 0.5f) g.FillRectangle(brush, rect);

                var valueText = Data[i].Value.ToString("0.#") + Unit;
                var vs = g.MeasureString(valueText, valueFont);
                g.DrawString(valueText, valueFont, textBrush, x + barWidth / 2 - vs.Width / 2, plot.Bottom - h - vs.Height - 2);

                DrawLabel(g, Data[i].Label, font, textBrush, x + barWidth / 2, plot.Bottom + 8, slot);
            }
        }
        else
        {
            var points = new List<PointF>();
            for (var i = 0; i < Data.Count; i++)
            {
                var x = plot.Left + slot * i + slot / 2;
                var y = plot.Bottom - plot.Height * (float)(Data[i].Value / niceMax);
                points.Add(new PointF(x, y));
            }
            using var pen = new Pen(SeriesColor, 2.2f);
            using var marker = new SolidBrush(SeriesColor);
            for (var i = 1; i < points.Count; i++) g.DrawLine(pen, points[i - 1], points[i]);
            foreach (var p in points)
            {
                g.FillEllipse(marker, p.X - 3.5f, p.Y - 3.5f, 7f, 7f);
            }
            for (var i = 0; i < Data.Count; i++)
            {
                DrawLabel(g, Data[i].Label, font, textBrush, points[i].X, plot.Bottom + 8, slot);
                if (Data.Count <= 8)
                {
                    var valueText = Data[i].Value.ToString("0.#") + Unit;
                    var vs = g.MeasureString(valueText, valueFont);
                    g.DrawString(valueText, valueFont, textBrush, points[i].X - vs.Width / 2, points[i].Y - vs.Height - 4);
                }
            }
        }
    }

    /// <summary>绘制横轴标签，空间不足时自动折成两行，避免相邻标签重叠。</summary>
    private static void DrawLabel(Graphics g, string text, Font font, Brush brush, float centerX, float top, float slot)
    {
        var size = g.MeasureString(text, font);
        if (size.Width <= slot - 2)
        {
            g.DrawString(text, font, brush, centerX - size.Width / 2, top);
            return;
        }
        var mid = (text.Length + 1) / 2;
        var line1 = text[..mid];
        var line2 = text[mid..];
        var s1 = g.MeasureString(line1, font);
        var s2 = g.MeasureString(line2, font);
        g.DrawString(line1, font, brush, centerX - s1.Width / 2, top);
        g.DrawString(line2, font, brush, centerX - s2.Width / 2, top + s1.Height - 1);
    }

    private static decimal NiceCeil(decimal max, int segments)
    {
        if (max <= 0) return 1;
        var rough = (double)max / segments;
        var exponent = Math.Floor(Math.Log10(rough));
        var factor = rough / Math.Pow(10, exponent);
        var nice = factor <= 1 ? 1 : factor <= 2 ? 2 : factor <= 2.5 ? 2.5 : factor <= 5 ? 5 : 10;
        return (decimal)(nice * Math.Pow(10, exponent)) * segments;
    }
}
