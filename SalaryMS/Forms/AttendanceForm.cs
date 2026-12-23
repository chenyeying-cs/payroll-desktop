using SalaryMS.Data;
using SalaryMS.Models;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>考勤管理：按月录入/修改出勤、请假、旷工、加班、迟到与绩效系数。</summary>
public sealed class AttendanceForm : Form
{
    private readonly ComboBox _cmbMonth;
    private readonly DataGridView _grid;
    private readonly Label _lblSummary;

    public AttendanceForm()
    {
        UiTheme.ApplyForm(this, "考勤管理", sizable: true);
        Size = new Size(1140, 700);
        MinimumSize = new Size(1000, 620);
        var header = UiTheme.Header(this, "考勤管理", "考勤数据是缺勤扣款、加班工资与绩效工资的计算依据，须在核算前完成录入");

        var toolbar = UiTheme.Toolbar(this, 56);
        var lblMonth = new Label { Text = "考勤月份", AutoSize = true, ForeColor = UiTheme.TextMuted, Location = new Point(18, 17) };
        _cmbMonth = new ComboBox
        {
            Location = new Point(96, 12),
            Width = 120,
            Font = new Font("Microsoft YaHei UI", 9.5F),
            DropDownStyle = ComboBoxStyle.DropDown
        };
        var btnLoad = UiTheme.Primary("加载月份", 92);
        btnLoad.Location = new Point(228, 11);
        btnLoad.Click += (_, _) => Reload();
        var btnDefault = UiTheme.Ghost("生成全勤", 92);
        btnDefault.Location = new Point(330, 11);
        btnDefault.Click += (_, _) => GenerateDefault();
        var btnSave = UiTheme.Ghost("保存考勤", 92);
        btnSave.Location = new Point(432, 11);
        btnSave.Click += (_, _) => SaveAttendance();
        var btnExport = UiTheme.Ghost("导出 CSV", 96);
        btnExport.Location = new Point(534, 11);
        btnExport.Click += (_, _) => ExportCsv();
        var lblHint = new Label
        {
            Text = "直接双击单元格修改数值，出勤天数按 21.75 天为全勤标准",
            AutoSize = true,
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Location = new Point(652, 17)
        };
        toolbar.Controls.AddRange(new Control[] { lblMonth, _cmbMonth, btnLoad, btnDefault, btnSave, btnExport, lblHint });

        _grid = UiTheme.Grid(readOnly: false);
        _grid.Dock = DockStyle.Fill;
        _grid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        _grid.CellEndEdit += (_, e) => ValidateCell(e.RowIndex, e.ColumnIndex);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = UiTheme.Bg };
        _lblSummary = new Label { Location = new Point(20, 10), AutoSize = true, ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 8.5F) };
        bottom.Controls.Add(_lblSummary);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 4), BackColor = UiTheme.Bg };
        body.Controls.Add(_grid);
        Controls.Add(body);
        Controls.Add(bottom);
        Controls.Add(toolbar);
        Controls.Add(header);

        var months = AttendanceRepository.Months();
        _cmbMonth.Items.AddRange(months.Cast<object>().ToArray());
        var current = DateTime.Now.ToString("yyyy-MM");
        if (!months.Contains(current)) _cmbMonth.Items.Insert(0, current);
        _cmbMonth.Text = months.Count > 0 ? months[0] : current;

        Reload();
    }

    private void Reload()
    {
        var month = _cmbMonth.Text.Trim();
        if (!IsValidMonth(month))
        {
            UiTheme.Info("请输入正确的月份，格式为 yyyy-MM，例如 2026-11。");
            return;
        }
        try
        {
            var table = AttendanceRepository.ByMonth(month);
            _grid.DataSource = table;
            var weights = new Dictionary<string, float>
            {
                ["工号"] = 62f, ["姓名"] = 64f, ["部门"] = 122f, ["出勤天数"] = 84f, ["请假天数"] = 84f,
                ["旷工天数"] = 84f, ["加班小时"] = 84f, ["迟到次数"] = 80f, ["绩效系数"] = 80f, ["录入状态"] = 80f
            };
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.FillWeight = weights.TryGetValue(column.HeaderText, out var weight) ? weight : 84f;
            }
            foreach (var name in new[] { "工号", "姓名", "部门", "录入状态" })
            {
                if (_grid.Columns.Contains(name)) _grid.Columns[name].ReadOnly = true;
            }
            if (_grid.Columns.Contains("出勤天数")) _grid.Columns["出勤天数"].DefaultCellStyle.BackColor = Color.FromArgb(250, 250, 235);
            if (_grid.Columns.Contains("绩效系数")) _grid.Columns["绩效系数"].DefaultCellStyle.BackColor = Color.FromArgb(250, 250, 235);
            UpdateSummary();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "加载失败");
        }
    }

    private void UpdateSummary()
    {
        if (_grid.DataSource is not System.Data.DataTable table)
        {
            _lblSummary.Text = "";
            return;
        }
        var entered = table.Rows.Cast<System.Data.DataRow>().Count(r => Convert.ToString(r["录入状态"]) == "已录入");
        var overtime = table.Rows.Cast<System.Data.DataRow>().Sum(r => Convert.ToDecimal(r["加班小时"]));
        var absent = table.Rows.Cast<System.Data.DataRow>().Sum(r => Convert.ToDecimal(r["旷工天数"]));
        _lblSummary.Text = $"共 {table.Rows.Count} 名在职员工，已录入 {entered} 人；加班合计 {overtime:0.0} 小时，旷工合计 {absent:0.0} 天";
    }

    private void ValidateCell(int rowIndex, int columnIndex)
    {
        if (rowIndex < 0 || columnIndex < 0) return;
        var column = _grid.Columns[columnIndex].Name;
        var cell = _grid.Rows[rowIndex].Cells[columnIndex];
        var value = Convert.ToDecimal(cell.Value ?? 0);
        switch (column)
        {
            case "出勤天数":
            case "请假天数":
            case "旷工天数":
                if (value < 0 || value > 31) cell.Value = Math.Clamp(value, 0m, 31m);
                break;
            case "加班小时":
                if (value < 0 || value > 200) cell.Value = Math.Clamp(value, 0m, 200m);
                break;
            case "迟到次数":
                if (value < 0 || value > 31) cell.Value = Math.Clamp(value, 0m, 31m);
                break;
            case "绩效系数":
                if (value < 0 || value > 2) cell.Value = Math.Clamp(value, 0m, 2m);
                break;
        }
        UpdateSummary();
    }

    private void GenerateDefault()
    {
        var month = _cmbMonth.Text.Trim();
        if (!IsValidMonth(month)) { UiTheme.Info("月份格式不正确。"); return; }
        if (!UiTheme.Confirm($"将按全勤标准（{SalaryStdRepository.LoadParams().WorkDays} 天、绩效系数 1.00）重置 {month} 全部在职员工的考勤记录，已录入的数据会被覆盖。继续吗？")) return;
        try
        {
            var workDays = SalaryStdRepository.LoadParams().WorkDays;
            var count = AttendanceRepository.GenerateDefault(month, workDays);
            LogRepository.Add(Session.Require().UserName, "生成考勤", $"{month} 生成 {count} 人全勤考勤");
            UiTheme.Info($"已生成 {count} 名员工的全勤考勤记录。");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "生成失败");
        }
    }

    private void SaveAttendance()
    {
        var month = _cmbMonth.Text.Trim();
        if (_grid.DataSource is not System.Data.DataTable table)
        {
            UiTheme.Info("请先加载考勤数据。");
            return;
        }
        var rows = new List<AttendanceInfo>();
        foreach (System.Data.DataRow r in table.Rows)
        {
            rows.Add(new AttendanceInfo
            {
                EmpId = Convert.ToString(r["工号"]),
                Month = month,
                WorkDays = Convert.ToDecimal(r["出勤天数"]),
                LeaveDays = Convert.ToDecimal(r["请假天数"]),
                AbsentDays = Convert.ToDecimal(r["旷工天数"]),
                OvertimeHours = Convert.ToDecimal(r["加班小时"]),
                LateTimes = Convert.ToInt32(r["迟到次数"]),
                PerfCoef = Convert.ToDecimal(r["绩效系数"]),
                Exists = true
            });
        }
        try
        {
            var count = AttendanceRepository.SaveBatch(month, rows);
            LogRepository.Add(Session.Require().UserName, "保存考勤", $"{month} 保存 {count} 人考勤");
            UiTheme.Info($"已保存 {month} 共 {count} 人的考勤记录。", "保存成功");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }

    private void ExportCsv()
    {
        if (_grid.DataSource is not System.Data.DataTable table) return;
        using var dialog = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = $"考勤_{_cmbMonth.Text}.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        BackupService.ExportCsv(table, dialog.FileName);
        UiTheme.Info("已导出到：\n" + dialog.FileName, "导出完成");
    }

    private static bool IsValidMonth(string text)
    {
        if (text.Length != 7 || text[4] != '-') return false;
        var year = int.TryParse(text[..4], out var y);
        var month = int.TryParse(text[5..], out var m);
        return year && y >= 2000 && m is >= 1 and <= 12;
    }
}

