using System.Drawing.Drawing2D;

namespace SalaryMS;

/// <summary>统一界面风格：配色、字体、控件工厂方法。</summary>
internal static class UiTheme
{
    public static readonly Color Bg = Color.FromArgb(244, 246, 249);
    public static readonly Color Card = Color.White;
    public static readonly Color Accent = Color.FromArgb(31, 106, 174);
    public static readonly Color AccentHover = Color.FromArgb(24, 84, 139);
    public static readonly Color Danger = Color.FromArgb(192, 74, 63);
    public static readonly Color NavBg = Color.FromArgb(38, 52, 66);
    public static readonly Color NavHover = Color.FromArgb(53, 71, 89);
    public static readonly Color NavActive = Color.FromArgb(31, 106, 174);
    public static readonly Color NavText = Color.FromArgb(226, 231, 238);
    public static readonly Color Text = Color.FromArgb(33, 37, 41);
    public static readonly Color TextMuted = Color.FromArgb(108, 117, 128);
    public static readonly Color Border = Color.FromArgb(219, 224, 231);
    public static readonly Color HeaderBg = Color.FromArgb(28, 41, 55);
    public static readonly Color GridHeader = Color.FromArgb(240, 243, 247);
    public static readonly Color GridAlt = Color.FromArgb(250, 251, 253);
    public static readonly Color Green = Color.FromArgb(31, 138, 96);

    public static Font UiFont => new("Microsoft YaHei UI", 9F);
    public static Font TitleFont => new("Microsoft YaHei UI", 14F, FontStyle.Bold);
    public static Font FormFont => new("Microsoft YaHei UI", 9F);

    public static void ApplyForm(Form form, string title, bool sizable = false)
    {
        form.Text = title;
        form.Font = FormFont;
        form.BackColor = Bg;
        form.ForeColor = Text;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.FormBorderStyle = sizable ? FormBorderStyle.Sizable : FormBorderStyle.FixedSingle;
        form.MaximizeBox = false;
        form.AutoScaleMode = AutoScaleMode.Dpi;
    }

    public static Label Label(string text, int size = 9, FontStyle style = FontStyle.Regular, Color? color = null)
        => new()
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Microsoft YaHei UI", size, style),
            ForeColor = color ?? Text,
            BackColor = Color.Transparent
        };

    public static Label FieldLabel(string text)
        => new()
        {
            Text = text,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft YaHei UI", 9F),
            ForeColor = TextMuted,
            Size = new Size(84, 28)
        };

    public static TextBox Input(string placeholder = "", int width = 180)
    {
        var box = new TextBox
        {
            Width = width,
            Font = new Font("Microsoft YaHei UI", 9.5F),
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = placeholder,
            BackColor = Color.White
        };
        return box;
    }

    public static ComboBox Select(int width = 150)
    {
        var combo = new ComboBox
        {
            Width = width,
            Font = new Font("Microsoft YaHei UI", 9.5F),
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White
        };
        return combo;
    }

    public static Button Primary(string text, int width = 96, int height = 30)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            FlatStyle = FlatStyle.Flat,
            BackColor = Accent,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = AccentHover;
        return btn;
    }

    public static Button Ghost(string text, int width = 96, int height = 30)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = Text,
            Cursor = Cursors.Hand,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        btn.FlatAppearance.BorderColor = Border;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(246, 248, 251);
        return btn;
    }

    public static Button DangerButton(string text, int width = 96, int height = 30)
    {
        var btn = Ghost(text, width, height);
        btn.ForeColor = Danger;
        return btn;
    }

    public static DataGridView Grid(bool readOnly = true)
    {
        var dgv = new DataGridView
        {
            BackgroundColor = Card,
            BorderStyle = BorderStyle.FixedSingle,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Border,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = readOnly,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 28 }
        };
        dgv.ColumnHeadersDefaultCellStyle.BackColor = GridHeader;
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(55, 62, 72);
        dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(210, 230, 247);
        dgv.DefaultCellStyle.SelectionForeColor = Text;
        dgv.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F);
        dgv.AlternatingRowsDefaultCellStyle.BackColor = GridAlt;
        return dgv;
    }

    /// <summary>
    /// 创建白色页眉（标题 + 副标题 + 底部细线）。注意：返回的面板由调用方在最后加入窗体，
    /// 以保证页眉位于窗体最上方（WinForms 后加入的停靠控件优先占位）。
    /// </summary>
    public static Panel Header(Form form, string title, string subtitle)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Card };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
        };
        var lblTitle = Label(title, 11, FontStyle.Bold);
        lblTitle.Location = new Point(22, 12);
        var lblSub = Label(subtitle, 8, FontStyle.Regular, TextMuted);
        lblSub.Location = new Point(24, 36);
        panel.Controls.Add(lblTitle);
        panel.Controls.Add(lblSub);
        return panel;
    }

    public static Panel Toolbar(Form form, int height = 52)
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = height, BackColor = Card, Padding = new Padding(18, 10, 18, 10) };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(Border);
            e.Graphics.DrawLine(pen, 0, panel.Height - 1, panel.Width, panel.Height - 1);
        };
        return panel;
    }

    public static Label Stat(string caption, string value, Color? valueColor = null)
    {
        var label = new Label
        {
            Text = $"{caption}\r\n{value}",
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft YaHei UI", 10F),
            ForeColor = TextMuted
        };
        return label;
    }

    public static void Info(string message, string title = "提示")
        => MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(string message, string title = "确认")
        => MessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>在容器中放置“标签 + 输入控件”，返回输入控件。</summary>
    public static T Field<T>(Control parent, string caption, T input, int x, int y, int labelWidth = 88) where T : Control
    {
        var lbl = FieldLabel(caption);
        lbl.Location = new Point(x, y + 3);
        lbl.Size = new Size(labelWidth, 26);
        input.Location = new Point(x + labelWidth, y);
        parent.Controls.Add(lbl);
        parent.Controls.Add(input);
        return input;
    }

    public static Label SectionTitle(Control parent, string text, int x, int y)
    {
        var lbl = Label(text, 10, FontStyle.Bold);
        lbl.Location = new Point(x, y);
        parent.Controls.Add(lbl);
        return lbl;
    }

    public static decimal ToDecimal(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0m;
        return decimal.TryParse(text.Trim(), out var value) ? value : 0m;
    }

    public static string Money(decimal value) => value.ToString("N2");
}

/// <summary>圆角卡片容器，用于首页统计与分组区域。</summary>
internal sealed class CardPanel : Panel
{
    public int Radius { get; set; } = 10;
    public Color BorderColor { get; set; } = UiTheme.Border;

    public CardPanel()
    {
        BackColor = UiTheme.Card;
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedPath(rect, Radius);
        using var pen = new Pen(BorderColor);
        e.Graphics.DrawPath(pen, path);
    }

    private static GraphicsPath RoundedPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
