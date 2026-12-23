using System.Data;
using SalaryMS.Data;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>工资发放：查看核算批次、核对明细、标记发放并导出银行代发文件。</summary>
public sealed class PayrollBatchForm : Form
{
    private readonly DataGridView _grid;
    private readonly Label _lblSummary;

    public PayrollBatchForm()
    {
        UiTheme.ApplyForm(this, "工资发放", sizable: true);
        Size = new Size(1120, 660);
        MinimumSize = new Size(980, 600);
        var header = UiTheme.Header(this, "工资发放", "先核算后发放；发放后批次数据锁定，银行代发文件可直接交付财务付款");

        var toolbar = UiTheme.Toolbar(this, 56);
        var btnDetail = UiTheme.Primary("查看明细", 96);
        btnDetail.Location = new Point(18, 12);
        btnDetail.Click += (_, _) => ShowDetail();
        var btnPay = UiTheme.Ghost("标记发放", 96);
        btnPay.Location = new Point(124, 12);
        btnPay.Click += (_, _) => MarkPaid();
        var btnBank = UiTheme.Ghost("导出银行代发", 112);
        btnBank.Location = new Point(230, 12);
        btnBank.Click += (_, _) => ExportBank();
        var btnCsv = UiTheme.Ghost("导出台账", 96);
        btnCsv.Location = new Point(352, 12);
        btnCsv.Click += (_, _) => ExportLedger();
        var btnVoid = UiTheme.DangerButton("作废批次", 96);
        btnVoid.Location = new Point(458, 12);
        btnVoid.Click += (_, _) => VoidBatch();
        var btnRefresh = UiTheme.Ghost("刷新", 80);
        btnRefresh.Location = new Point(564, 12);
        btnRefresh.Click += (_, _) => Reload();
        var lblTip = new Label
        {
            Text = "标记发放会写入发放时间并锁定数据",
            AutoSize = true,
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Location = new Point(656, 17)
        };
        toolbar.Controls.AddRange(new Control[] { btnDetail, btnPay, btnBank, btnCsv, btnVoid, btnRefresh, lblTip });

        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowDetail(); };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = UiTheme.Bg };
        _lblSummary = new Label { Location = new Point(20, 10), AutoSize = true, ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 8.5F) };
        bottom.Controls.Add(_lblSummary);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 4), BackColor = UiTheme.Bg };
        body.Controls.Add(_grid);
        Controls.Add(body);
        Controls.Add(bottom);
        Controls.Add(toolbar);
        Controls.Add(header);

        Reload();
    }

    private void Reload()
    {
        try
        {
            var table = PayrollRepository.Batches();
            _grid.DataSource = table;
            if (_grid.Columns.Contains("扣款合计")) _grid.Columns["扣款合计"].Visible = false;
            var weights = new Dictionary<string, float>
            {
                ["批次号"] = 92f, ["工资月份"] = 84f, ["人数"] = 56f, ["应发合计"] = 92f,
                ["扣款合计"] = 92f, ["实发合计"] = 92f, ["状态"] = 66f, ["核算人"] = 74f,
                ["核算日期"] = 104f, ["发放日期"] = 104f
            };
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.FillWeight = weights.TryGetValue(column.HeaderText, out var weight) ? weight : 90f;
            }
            var paid = table.Rows.Cast<DataRow>().Count(r => Convert.ToString(r["状态"]) == "已发放");
            _lblSummary.Text = $"共 {table.Rows.Count} 个批次，其中已发放 {paid} 个；双击一行可查看工资明细";
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "加载失败");
        }
    }

    private string? SelectedMonth()
        => _grid.CurrentRow == null ? null : Convert.ToString(_grid.CurrentRow.Cells["工资月份"].Value);

    private void ShowDetail()
    {
        var month = SelectedMonth();
        if (string.IsNullOrEmpty(month)) { UiTheme.Info("请先选择一个工资批次。"); return; }
        using var form = new BatchDetailForm(month);
        form.ShowDialog();
    }

    private void MarkPaid()
    {
        var month = SelectedMonth();
        if (string.IsNullOrEmpty(month)) { UiTheme.Info("请先选择一个工资批次。"); return; }
        var batch = PayrollRepository.BatchOf(month);
        if (batch == null) return;
        if (batch.Status == PayrollRepository.StatusPaid)
        {
            UiTheme.Info("该批次已经发放，无需重复操作。");
            return;
        }
        if (!UiTheme.Confirm($"确认发放 {month} 工资？\n人数 {batch.EmpCount} 人，实发合计 {batch.TotalNet:N2} 元。\n发放后数据将被锁定。", "发放确认")) return;
        try
        {
            PayrollRepository.MarkPaid(batch.BatchId, Session.Require().UserName);
            UiTheme.Info($"批次 {batch.BatchId} 已标记为已发放。", "发放成功");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "发放失败");
        }
    }

    private void ExportBank()
    {
        var month = SelectedMonth();
        if (string.IsNullOrEmpty(month)) { UiTheme.Info("请先选择一个工资批次。"); return; }
        var batch = PayrollRepository.BatchOf(month);
        if (batch == null) return;
        if (batch.Status != PayrollRepository.StatusPaid && !UiTheme.Confirm("该批次尚未标记发放，仍可导出代发文件用于预审。继续吗？")) return;

        using var dialog = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = $"银行代发_{month}.txt" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var count = BackupService.ExportBankFile(month, dialog.FileName);
        LogRepository.Add(Session.Require().UserName, "导出代发文件", $"{month} 共 {count} 人");
        UiTheme.Info($"已生成 {count} 人的银行代发文件：\n{dialog.FileName}", "导出完成");
    }

    private void ExportLedger()
    {
        var month = SelectedMonth();
        if (string.IsNullOrEmpty(month)) { UiTheme.Info("请先选择一个工资批次。"); return; }
        using var dialog = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = $"工资台账_{month}.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var table = PayrollRepository.Detail(month);
        BackupService.ExportCsv(table, dialog.FileName);
        UiTheme.Info("工资台账已导出：\n" + dialog.FileName, "导出完成");
    }

    private void VoidBatch()
    {
        var month = SelectedMonth();
        if (string.IsNullOrEmpty(month)) { UiTheme.Info("请先选择一个工资批次。"); return; }
        var batch = PayrollRepository.BatchOf(month);
        if (batch == null) return;
        if (batch.Status == PayrollRepository.StatusPaid)
        {
            UiTheme.Info("已发放的批次不能作废，否则将造成账实不符。", "无法作废");
            return;
        }
        if (!UiTheme.Confirm($"确定作废 {month} 的核算批次吗？作废后需要重新核算。", "作废确认")) return;
        try
        {
            PayrollRepository.DeleteBatch(month, Session.Require().UserName);
            UiTheme.Info("批次已作废。", "操作完成");
            Reload();
        }
        catch (Exception ex)
        {
            UiTheme.Info(ex.Message, "作废失败");
        }
    }
}

/// <summary>批次明细查看窗口。</summary>
internal sealed class BatchDetailForm : Form
{
    public BatchDetailForm(string month)
    {
        UiTheme.ApplyForm(this, $"{month} 工资明细", sizable: true);
        Size = new Size(1120, 600);
        var header = UiTheme.Header(this, $"{month} 工资明细", "逐人核对应发、扣款与实发金额");

        var grid = UiTheme.Grid();
        grid.Dock = DockStyle.Fill;
        var batch = PayrollRepository.BatchOf(month);
        grid.DataSource = PayrollRepository.Detail(month);

        var footer = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 0, 0),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Text = batch == null
                ? ""
                : $"批次 {batch.BatchId}　人数 {batch.EmpCount}　应发 {batch.TotalGross:N2}　扣款 {batch.TotalDeduct:N2}　实发 {batch.TotalNet:N2}　状态 {batch.StatusText}"
        };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 6), BackColor = UiTheme.Bg };
        body.Controls.Add(grid);
        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);
    }
}

