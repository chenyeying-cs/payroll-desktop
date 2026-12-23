using System.Data;
using SalaryMS.Controls;
using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>主工作台：左侧功能导航，右侧经营看板；按登录角色动态生成菜单。</summary>
public sealed class MainForm : Form
{
    public bool LogoutRequested { get; private set; }

    private readonly Panel _content;
    private readonly Label _lblEmpCount;
    private readonly Label _lblGross;
    private readonly Label _lblNet;
    private readonly Label _lblPending;
    private readonly DataGridView _gridBatches;
    private readonly ChartPanel _chartDept;

    public MainForm()
    {
        var user = Session.Require();
        UiTheme.ApplyForm(this, "工资管理信息系统", sizable: true);
        Size = new Size(1240, 780);
        MinimumSize = new Size(1120, 720);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = true;

        // ---------- 左侧导航 ----------
        var nav = new Panel { Dock = DockStyle.Left, Width = 214, BackColor = UiTheme.NavBg };
        var brand = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = UiTheme.NavBg };
        var title = new Label
        {
            Text = "工资管理系统",
            Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 28)
        };
        var sub = new Label
        {
            Text = "SALARY  MANAGEMENT",
            Font = new Font("Segoe UI", 7.5F),
            ForeColor = Color.FromArgb(139, 160, 180),
            AutoSize = true,
            Location = new Point(22, 54)
        };
        brand.Controls.AddRange(new Control[] { title, sub });

        var userBox = new Panel { Dock = DockStyle.Bottom, Height = 104, BackColor = Color.FromArgb(31, 43, 56) };
        var userName = new Label
        {
            Text = string.IsNullOrEmpty(user.RealName) ? user.UserName : user.RealName,
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 10)
        };
        var role = new Label
        {
            Text = user.RoleName + (string.IsNullOrEmpty(user.EmpId) ? "" : $"　{user.EmpId}"),
            Font = new Font("Microsoft YaHei UI", 8F),
            ForeColor = Color.FromArgb(148, 168, 186),
            AutoSize = true,
            Location = new Point(19, 36)
        };
        var btnLogout = new Button
        {
            Text = "退出登录",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(31, 43, 56),
            ForeColor = Color.FromArgb(200, 210, 220),
            Location = new Point(14, 60),
            Size = new Size(186, 30),
            Cursor = Cursors.Hand
        };
        btnLogout.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 110);
        btnLogout.Click += (_, _) => { LogoutRequested = true; Close(); };
        userBox.Controls.AddRange(new Control[] { userName, role, btnLogout });

        var navList = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.NavBg, AutoScroll = true };
        nav.Controls.Add(navList);
        nav.Controls.Add(brand);
        nav.Controls.Add(userBox);

        var navButtons = BuildMenus();
        var top = 6;
        foreach (var (text, action) in navButtons)
        {
            var btn = CreateNavButton(text, top);
            btn.Click += (_, _) =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "操作失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                RefreshDashboard();
            };
            navList.Controls.Add(btn);
            top += 44;
        }

        // ---------- 右侧内容 ----------
        _content = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, Padding = new Padding(20, 16, 20, 12) };
        Controls.Add(_content);
        Controls.Add(nav);

        var lblHello = new Label
        {
            Text = $"工作台　·　{DateTime.Now:yyyy年M月d日}　{Weekday(DateTime.Now)}",
            Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
            ForeColor = UiTheme.Text,
            AutoSize = true,
            Location = new Point(22, 20)
        };
        var lblTip = new Label
        {
            Text = "本月工资核算 → 复核 → 发放，全部数据来自 salary_ms 数据库",
            Font = new Font("Microsoft YaHei UI", 8.5F),
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            Location = new Point(24, 50)
        };

        var stats = new Panel { Location = new Point(22, 84), Size = new Size(968, 104), BackColor = UiTheme.Bg };
        _lblEmpCount = AddStatCard(stats, "在职员工", "0", 0);
        _lblGross = AddStatCard(stats, "本月应发合计", "0.00", 1);
        _lblNet = AddStatCard(stats, "本月实发合计", "0.00", 2);
        _lblPending = AddStatCard(stats, "待发放批次", "0", 3);

        var cardBatch = new CardPanel { Location = new Point(22, 206), Size = new Size(560, 430), Padding = new Padding(18, 14, 18, 14) };
        var batchTitle = new Label
        {
            Text = "最近工资批次",
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            Location = new Point(18, 14),
            AutoSize = true
        };
        _gridBatches = UiTheme.Grid();
        _gridBatches.Location = new Point(18, 48);
        _gridBatches.Size = new Size(524, 362);
        _gridBatches.DoubleClick += (_, _) => OpenBatch();
        cardBatch.Controls.AddRange(new Control[] { batchTitle, _gridBatches });

        var cardChart = new CardPanel { Location = new Point(600, 206), Size = new Size(368, 430), Padding = new Padding(18, 14, 18, 14) };
        var chartTitle = new Label
        {
            Text = "部门在职人数",
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            Location = new Point(18, 14),
            AutoSize = true
        };
        _chartDept = new ChartPanel { Location = new Point(12, 44), Size = new Size(344, 372), SeriesColor = UiTheme.Accent };
        cardChart.Controls.AddRange(new Control[] { chartTitle, _chartDept });

        var footer = new Label
        {
            Text = "提示：双击批次可查看工资明细；核算前请先在“考勤管理”中确认当月出勤数据。",
            Location = new Point(24, 648),
            Size = new Size(980, 24),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F)
        };

        _content.Controls.AddRange(new Control[] { lblHello, lblTip, stats, cardBatch, cardChart, footer });
        RefreshDashboard();
    }

    private static string Weekday(DateTime date) => date.DayOfWeek switch
    {
        DayOfWeek.Monday => "星期一",
        DayOfWeek.Tuesday => "星期二",
        DayOfWeek.Wednesday => "星期三",
        DayOfWeek.Thursday => "星期四",
        DayOfWeek.Friday => "星期五",
        DayOfWeek.Saturday => "星期六",
        _ => "星期日"
    };

    private Label AddStatCard(Panel host, string caption, string value, int index)
    {
        var card = new CardPanel { Location = new Point(index * 243, 0), Size = new Size(239, 104) };
        var cap = new Label { Text = caption, ForeColor = UiTheme.TextMuted, AutoSize = true, Location = new Point(18, 18), Font = new Font("Microsoft YaHei UI", 9F) };
        var val = new Label { Text = value, ForeColor = UiTheme.Text, AutoSize = true, Location = new Point(18, 46), Font = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold) };
        var bar = new Panel { BackColor = index % 2 == 0 ? UiTheme.Accent : UiTheme.Green, Location = new Point(18, 88), Size = new Size(38, 3) };
        card.Controls.AddRange(new Control[] { cap, val, bar });
        host.Controls.Add(card);
        return val;
    }

    private List<(string Text, Action Action)> BuildMenus()
    {
        var user = Session.Require();
        if (user.IsStaff)
        {
            return new List<(string, Action)>
            {
                ("我的工资条", () => Show(new PayslipForm(user.EmpId!)))
            };
        }

        var menus = new List<(string, Action)>
        {
            ("员工档案", () => Show(new EmployeeListForm())),
            ("部门管理", () => Show(new DeptForm())),
            ("考勤管理", () => Show(new AttendanceForm())),
            ("薪资标准", () => Show(new SalaryStdForm())),
            ("工资核算", () => Show(new PayrollCalcForm())),
            ("工资发放", () => Show(new PayrollBatchForm())),
            ("工资查询", () => Show(new PayslipForm(null)))
        };
        if (user.IsAdmin) menus.Add(("统计报表", () => Show(new ReportForm())));
        else menus.Add(("统计报表", () => Show(new ReportForm())));

        if (user.IsAdmin)
        {
            menus.Add(("账号管理", () => Show(new UserManageForm())));
            menus.Add(("操作日志", () => Show(new LogForm())));
        }
        menus.Add(("数据备份", () => Show(new BackupForm())));
        return menus;
    }

    private static void Show(Form form)
    {
        using (form)
        {
            form.ShowDialog();
        }
    }

    private Button CreateNavButton(string text, int top)
    {
        var btn = new Button
        {
            Text = "　" + text,
            Location = new Point(0, top),
            Size = new Size(214, 42),
            FlatStyle = FlatStyle.Flat,
            BackColor = UiTheme.NavBg,
            ForeColor = UiTheme.NavText,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Font = new Font("Microsoft YaHei UI", 9.5F),
            TabStop = false
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = UiTheme.NavHover;
        btn.MouseEnter += (_, _) => btn.BackColor = UiTheme.NavHover;
        btn.MouseLeave += (_, _) => btn.BackColor = UiTheme.NavBg;
        btn.MouseDown += (_, _) => btn.BackColor = UiTheme.NavActive;
        return btn;
    }

    private void OpenBatch()
    {
        if (_gridBatches.CurrentRow == null) return;
        var month = Convert.ToString(_gridBatches.CurrentRow.Cells["工资月份"].Value);
        if (string.IsNullOrEmpty(month)) return;
        using var form = new PayrollBatchForm();
        form.ShowDialog();
    }

    private void RefreshDashboard()
    {
        try
        {
            var active = EmployeeRepository.CountActive();
            _lblEmpCount.Text = active.ToString();

            var batches = PayrollRepository.Batches();
            var dash = batches.DefaultView.ToTable(false, "工资月份", "人数", "应发合计", "实发合计", "状态");
            _gridBatches.DataSource = dash;
            if (batches.Rows.Count > 0)
            {
                var first = batches.Rows[0];
                _lblGross.Text = Convert.ToDecimal(first["应发合计"]).ToString("N2");
                _lblNet.Text = Convert.ToDecimal(first["实发合计"]).ToString("N2");
            }
            else
            {
                _lblGross.Text = "0.00";
                _lblNet.Text = "0.00";
            }

            var pending = batches.Rows.Cast<DataRow>().Count(r => Convert.ToString(r["状态"]) == "已核算");
            _lblPending.Text = pending.ToString();

            var dist = EmployeeRepository.DeptDistribution();
            _chartDept.SetData(dist.Rows.Cast<DataRow>().Select(r => (Convert.ToString(r["部门"])!, Convert.ToDecimal(r["人数"]))));
        }
        catch (Exception ex)
        {
            MessageBox.Show("加载看板数据失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
