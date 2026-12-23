using System.Data;
using SalaryMS.Data;
using SalaryMS.Models;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>工资核算：按月份自动计算应发、社保公积金、个税、考勤扣款与实发合计，可保存为发放批次。</summary>
public sealed class PayrollCalcForm : Form
{
    private readonly ComboBox _cmbMonth;
    private readonly DataGridView _grid;
    private readonly Label _lblPeople;
    private readonly Label _lblGross;
    private readonly Label _lblDeduct;
    private readonly Label _lblNet;
    private readonly Label _lblStatus;
    private List<PayrollResult> _results = new();
    private bool _dirty;

    public PayrollCalcForm()
    {
        UiTheme.ApplyForm(this, "工资核算", sizable: true);
        Size = new Size(1240, 790);
        MinimumSize = new Size(1100, 700);
        var header = UiTheme.Header(this, "工资核算", "计算顺序：应发合计 → 社保公积金 → 个人所得税 → 考勤扣款 → 实发合计");

        var toolbar = UiTheme.Toolbar(this, 84);
        var lblMonth = new Label { Text = "工资月份", AutoSize = true, ForeColor = UiTheme.TextMuted, Location = new Point(18, 18) };
        _cmbMonth = new ComboBox
        {
            Location = new Point(100, 13),
            Width = 118,
            Font = new Font("Microsoft YaHei UI", 9.5F),
            DropDownStyle = ComboBoxStyle.DropDown
        };
        _cmbMonth.SelectedIndexChanged += (_, _) => LoadExisting();
        var btnCalc = UiTheme.Primary("开始核算", 100);
        btnCalc.Location = new Point(212, 12);
        btnCalc.Click += (_, _) => Calculate();
        var btnSave = UiTheme.Ghost("保存批次", 100);
        btnSave.Location = new Point(320, 12);
        btnSave.Click += (_, _) => SaveBatch();
        var btnExport = UiTheme.Ghost("导出明细", 100);
        btnExport.Location = new Point(428, 12);
        btnExport.Click += (_, _) => ExportCsv();

        _lblStatus = new Label
        {
            Location = new Point(18, 54),
            Size = new Size(1080, 22),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Text = "选择月份后点击“开始核算”，系统将读取员工档案、职级标准、考勤与参数表逐人计算。"
        };
        toolbar.Controls.AddRange(new Control[] { lblMonth, _cmbMonth, btnCalc, btnSave, btnExport, _lblStatus });

        var stats = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = UiTheme.Bg, Padding = new Padding(18, 8, 18, 8) };
        _lblPeople = AddStat(stats, "核算人数", "0", 0);
        _lblGross = AddStat(stats, "应发合计", "0.00", 1);
        _lblDeduct = AddStat(stats, "扣款合计", "0.00", 2);
        _lblNet = AddStat(stats, "实发合计", "0.00", 3);

        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;
        _grid.Font = new Font("Microsoft YaHei UI", 8.5F);
        _grid.RowTemplate.Height = 24;
        _grid.ColumnHeadersHeight = 32;
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 4, 18, 10), BackColor = UiTheme.Bg };
        body.Controls.Add(_grid);

        Controls.Add(body);
        Controls.Add(stats);
        Controls.Add(toolbar);
        Controls.Add(header);

        var months = PayrollRepository.Batches().Rows.Cast<DataRow>().Select(r => Convert.ToString(r["工资月份"]))
            .Concat(AttendanceRepository.Months())
            .Where(m => !string.IsNullOrEmpty(m))
            .Distinct()
            .OrderByDescending(m => m)
            .ToList();
        if (months.Count == 0) months.Add(DateTime.Now.ToString("yyyy-MM"));
        _cmbMonth.Items.AddRange(months.Cast<object>().ToArray());
        _cmbMonth.SelectedIndex = 0;
        LoadExisting();
    }

    private Label AddStat(Panel host, string caption, string value, int index)
    {
        var card = new CardPanel { Location = new Point(6 + index * 288, 4), Size = new Size(272, 62), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        var cap = new Label { Text = caption, ForeColor = UiTheme.TextMuted, AutoSize = true, Location = new Point(16, 10), Font = new Font("Microsoft YaHei UI", 8.5F) };
        var val = new Label { Text = value, ForeColor = UiTheme.Text, AutoSize = true, Location = new Point(16, 30), Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold) };
        card.Controls.AddRange(new Control[] { cap, val });
        host.Controls.Add(card);
        return val;
    }

    private string Month => _cmbMonth.Text.Trim();

    /// <summary>按列含义分配列宽权重，隐藏次要列，让 14 个关键列在窗口内完整显示金额。</summary>
    private void ApplyColumnWidths()
    {
        if (_grid.Columns.Count == 0) return;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        var weights = new Dictionary<string, float>
        {
            ["工号"] = 52f, ["姓名"] = 58f, ["部门"] = 112f, ["基本工资"] = 82f, ["岗位工资"] = 84f,
            ["绩效工资"] = 82f, ["加班工资"] = 78f, ["补贴合计"] = 76f, ["应发合计"] = 88f,
            ["社保个人"] = 78f, ["公积金个人"] = 84f, ["个人所得税"] = 80f,
            ["考勤扣款"] = 78f, ["实发合计"] = 88f
        };
        var shortNames = new Dictionary<string, string>
        {
            ["补贴合计"] = "补贴", ["社保个人"] = "社保", ["公积金个人"] = "公积金", ["个人所得税"] = "个税"
        };
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            if (column.HeaderText is "岗位" or "其他扣款")
            {
                column.Visible = false;
                continue;
            }
            column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            column.FillWeight = weights.TryGetValue(column.HeaderText, out var weight) ? weight : 78f;
            column.MinimumWidth = 52;
            if (shortNames.TryGetValue(column.HeaderText, out var shortName)) column.HeaderText = shortName;
        }
        _grid.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 8.5F);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
    }

    private void LoadExisting()
    {
        try
        {
            var batch = PayrollRepository.BatchOf(Month);
            if (batch == null)
            {
                _grid.DataSource = null;
                UpdateTotals(0, 0, 0, 0);
                _lblStatus.Text = "该月份尚未核算，点击“开始核算”生成工资单草稿。";
                _results.Clear();
                _dirty = false;
                return;
            }

            _grid.DataSource = PayrollRepository.Detail(Month);
            ApplyColumnWidths();
            UpdateTotals(batch.EmpCount, batch.TotalGross, batch.TotalDeduct, batch.TotalNet);
            _results.Clear();
            _dirty = false;
            _lblStatus.Text = batch.Status == PayrollRepository.StatusPaid
                ? $"该批次已发放（{batch.PayTime:yyyy-MM-dd HH:mm}），数据已锁定，不能重新核算。"
                : $"已存在核算批次 {batch.BatchId}，核算人 {batch.CreateUser}；可重新核算覆盖，或直接发放。";
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "加载失败");
        }
    }

    private void Calculate()
    {
        if (!IsValidMonth(Month)) { UiTheme.Info("月份格式应为 yyyy-MM。"); return; }
        var batch = PayrollRepository.BatchOf(Month);
        if (batch is { Status: PayrollRepository.StatusPaid })
        {
            UiTheme.Info("该月份工资已经发放，不能重新核算。如需调整请在“工资发放”中作废前先联系管理员。", "无法核算");
            return;
        }
        try
        {
            var calc = PayrollService.Calculate(Month);
            _results = calc.Rows;
            _dirty = true;

            var table = new DataTable();
            foreach (var col in new[] { "工号", "姓名", "部门", "岗位", "基本工资", "岗位工资", "绩效工资", "加班工资", "补贴合计", "应发合计", "社保个人", "公积金个人", "个人所得税", "考勤扣款", "其他扣款", "实发合计" })
                table.Columns.Add(col);

            foreach (var r in _results)
            {
                table.Rows.Add(r.EmpId, r.EmpName, r.DeptName, r.Post, r.BaseWage, r.PostWage, r.PerfWage,
                    r.OvertimeWage, r.Allowance, r.GrossPay, r.SocialIns, r.HousingFund, r.IncomeTax,
                    r.AttDeduct, r.OtherDeduct, r.NetPay);
            }
            _grid.DataSource = table;
            ApplyColumnWidths();
            UpdateTotals(_results.Count, _results.Sum(r => r.GrossPay), _results.Sum(r => r.TotalDeduct), _results.Sum(r => r.NetPay));
            _lblStatus.Text = calc.Warnings.Count == 0
                ? $"核算完成：{_results.Count} 人，数据来自员工档案、职级标准、{Month} 考勤与参数表，尚未保存。"
                : $"核算完成，但有 {calc.Warnings.Count} 条考勤提示：" + string.Join("；", calc.Warnings.Take(3));
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "核算失败");
        }
    }

    private void SaveBatch()
    {
        if (_results.Count == 0)
        {
            UiTheme.Info("请先点击“开始核算”生成工资单，再保存为发放批次。");
            return;
        }
        if (!_dirty)
        {
            UiTheme.Info("当前显示的是已保存的批次数据，无需重复保存。");
            return;
        }
        if (!UiTheme.Confirm($"确定将 {Month} 的 {_results.Count} 人工资单保存为发放批次吗？保存后可继续发放。")) return;
        try
        {
            var batchId = PayrollRepository.SaveBatch(Month, _results, Session.Require().UserName);
            LogRepository.Add(Session.Require().UserName, "工资核算", $"生成 {Month} 工资批次 {batchId}，{_results.Count} 人");
            _dirty = false;
            UiTheme.Info($"工资批次 {batchId} 已保存，共 {_results.Count} 人。", "保存成功");
            LoadExisting();
        }
        catch (InvalidOperationException ex)
        {
            UiTheme.Info(ex.Message, "无法保存");
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }

    private void ExportCsv()
    {
        if (_grid.DataSource is not DataTable table || table.Rows.Count == 0)
        {
            UiTheme.Info("当前没有可导出的数据。");
            return;
        }
        using var dialog = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = $"工资明细_{Month}.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        BackupService.ExportCsv(table, dialog.FileName);
        UiTheme.Info("已导出到：\n" + dialog.FileName, "导出完成");
    }

    private void UpdateTotals(int people, decimal gross, decimal deduct, decimal net)
    {
        _lblPeople.Text = people.ToString();
        _lblGross.Text = gross.ToString("N2");
        _lblDeduct.Text = deduct.ToString("N2");
        _lblNet.Text = net.ToString("N2");
    }

    private static bool IsValidMonth(string text)
        => text.Length == 7 && text[4] == '-' && int.TryParse(text[..4], out _) && int.TryParse(text[5..], out var m) && m is >= 1 and <= 12;
}
