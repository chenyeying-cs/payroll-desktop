using System.Data;
using SalaryMS.Controls;
using SalaryMS.Data;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>统计报表：部门工资汇总 + 部门实发对比 + 月度人工成本趋势。</summary>
public sealed class ReportForm : Form
{
    private readonly ComboBox _cmbMonth;
    private readonly DataGridView _grid;
    private readonly ChartPanel _chartDept;
    private readonly ChartPanel _chartTrend;
    private readonly Label _lblTotal;

    public ReportForm()
    {
        UiTheme.ApplyForm(this, "工资统计报表", sizable: true);
        Size = new Size(1210, 760);
        MinimumSize = new Size(1080, 680);
        var header = UiTheme.Header(this, "工资统计报表", "按部门汇总人工成本，观察月度工资总额变化趋势");

        var toolbar = UiTheme.Toolbar(this, 56);
        var lblMonth = new Label { Text = "工资月份", AutoSize = true, ForeColor = UiTheme.TextMuted, Location = new Point(18, 17) };
        _cmbMonth = UiTheme.Select(120);
        _cmbMonth.Location = new Point(96, 12);
        _cmbMonth.SelectedIndexChanged += (_, _) => Reload();
        var btnExport = UiTheme.Ghost("导出部门汇总", 116);
        btnExport.Location = new Point(216, 12);
        btnExport.Click += (_, _) => Export();
        var btnRefresh = UiTheme.Ghost("刷新", 80);
        btnRefresh.Location = new Point(340, 12);
        btnRefresh.Click += (_, _) => Reload();
        _lblTotal = new Label
        {
            Location = new Point(440, 17),
            AutoSize = true,
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F)
        };
        toolbar.Controls.AddRange(new Control[] { lblMonth, _cmbMonth, btnExport, btnRefresh, _lblTotal });

        _grid = UiTheme.Grid();
        _grid.Height = 200;
        _grid.Dock = DockStyle.Top;

        var charts = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var cardDept = new CardPanel { Location = new Point(18, 10), Size = new Size(540, 300), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        var t1 = new Label { Text = "各部门实发工资对比（万元）", Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true };
        _chartDept = new ChartPanel { Location = new Point(14, 40), Size = new Size(510, 244) };
        cardDept.Controls.AddRange(new Control[] { t1, _chartDept });

        var cardTrend = new CardPanel { Location = new Point(570, 10), Size = new Size(552, 300), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        var t2 = new Label { Text = "月度工资总额趋势（万元）", Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true };
        _chartTrend = new ChartPanel { Location = new Point(14, 40), Size = new Size(520, 244), Mode = ChartMode.Line, SeriesColor = UiTheme.Green };
        cardTrend.Controls.AddRange(new Control[] { t2, _chartTrend });

        charts.Controls.AddRange(new Control[] { cardDept, cardTrend });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 10), BackColor = UiTheme.Bg };
        body.Controls.Add(charts);
        body.Controls.Add(_grid);

        Controls.Add(body);
        Controls.Add(toolbar);
        Controls.Add(header);

        var months = PayrollRepository.Batches().Rows.Cast<DataRow>().Select(r => Convert.ToString(r["工资月份"]))
            .Where(m => !string.IsNullOrEmpty(m)).Distinct().OrderByDescending(m => m).ToList();
        _cmbMonth.Items.AddRange(months.Cast<object>().ToArray());
        if (months.Count > 0) _cmbMonth.SelectedIndex = 0;
        Reload();
    }

    private void Reload()
    {
        if (_cmbMonth.Text.Length == 0)
        {
            _grid.DataSource = null;
            _lblTotal.Text = "暂无已核算的工资批次";
            return;
        }
        try
        {
            var table = PayrollRepository.DeptSummary(_cmbMonth.Text);
            _grid.DataSource = table;
            var people = table.Rows.Cast<DataRow>().Sum(r => Convert.ToInt32(r["人数"]));
            var gross = table.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["应发合计"]));
            var net = table.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["实发合计"]));
            var tax = table.Rows.Cast<DataRow>().Sum(r => Convert.ToDecimal(r["个人所得税"]));
            _lblTotal.Text = $"{_cmbMonth.Text}：{people} 人，应发合计 {gross:N2} 元，实发合计 {net:N2} 元，代扣个税 {tax:N2} 元";

            _chartDept.SetData(table.Rows.Cast<DataRow>().Select(r => (Convert.ToString(r["部门"]), Convert.ToDecimal(r["实发合计"]) / 10000m)));
            var trend = PayrollRepository.Trend(8).Rows.Cast<DataRow>().Reverse()
                .Select(r => (Convert.ToString(r["pay_month"]), Convert.ToDecimal(r["total_net"]) / 10000m));
            _chartTrend.SetData(trend);
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "加载失败");
        }
    }

    private void Export()
    {
        if (_grid.DataSource is not DataTable table || table.Rows.Count == 0)
        {
            UiTheme.Info("当前没有可导出的汇总数据。");
            return;
        }
        using var dialog = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = $"部门工资汇总_{_cmbMonth.Text}.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        BackupService.ExportCsv(table, dialog.FileName);
        UiTheme.Info("已导出到：\n" + dialog.FileName, "导出完成");
    }
}
