using System.Data;
using System.Drawing.Printing;
using SalaryMS.Data;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>工资条查询：普通员工查看本人历史工资，薪酬专员/管理员可按工号与月份查询并打印。</summary>
public sealed class PayslipForm : Form
{
    private readonly string? _fixedEmpId;
    private readonly ComboBox _cmbEmp;
    private readonly ComboBox _cmbMonth;
    private readonly Label _lblName;
    private readonly Label _lblDept;
    private readonly Label _lblPost;
    private readonly Label _lblMonth;
    private readonly Label _lblNet;
    private readonly Label _lblEmpty;
    private readonly DataGridView _grid;
    private DataTable _current = new();
    private string _printText = "";

    public PayslipForm(string? empId)
    {
        _fixedEmpId = empId;
        var isStaff = !string.IsNullOrEmpty(empId);
        UiTheme.ApplyForm(this, "工资条查询", sizable: true);
        Size = new Size(1000, 720);
        MinimumSize = new Size(880, 600);
        var header = UiTheme.Header(this, isStaff ? "我的工资条" : "工资条查询",
            isStaff ? "查询本人各月工资明细，数据来源于已核算的工资单" : "按工号与工资月份查询工资明细，可打印或导出工资条");

        var toolbar = UiTheme.Toolbar(this, 56);
        var lblEmp = new Label { Text = "员工", AutoSize = true, ForeColor = UiTheme.TextMuted, Location = new Point(18, 17) };
        _cmbEmp = UiTheme.Select(190);
        _cmbEmp.Location = new Point(58, 12);
        _cmbEmp.Enabled = !isStaff;
        _cmbEmp.SelectedIndexChanged += (_, _) => LoadMonths();

        var lblMonth = new Label { Text = "工资月份", AutoSize = true, ForeColor = UiTheme.TextMuted, Location = new Point(286, 17) };
        _cmbMonth = UiTheme.Select(110);
        _cmbMonth.Location = new Point(368, 12);
        _cmbMonth.SelectedIndexChanged += (_, _) => Query();

        var btnQuery = UiTheme.Primary("查询", 76);
        btnQuery.Location = new Point(506, 12);
        btnQuery.Click += (_, _) => Query();
        var btnPrint = UiTheme.Ghost("打印工资条", 104);
        btnPrint.Location = new Point(594, 12);
        btnPrint.Click += (_, _) => Print();
        var btnExport = UiTheme.Ghost("导出", 76);
        btnExport.Location = new Point(712, 12);
        btnExport.Click += (_, _) => ExportCsv();
        toolbar.Controls.AddRange(new Control[] { lblEmp, _cmbEmp, lblMonth, _cmbMonth, btnQuery, btnPrint, btnExport });

        var card = new CardPanel { Dock = DockStyle.Top, Height = 116, BackColor = UiTheme.Card };
        var title = new Label
        {
            Text = "薪 资 单",
            Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
            ForeColor = UiTheme.Text,
            AutoSize = true,
            Location = new Point(28, 16)
        };
        _lblName = new Label { AutoSize = true, Location = new Point(30, 60), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        _lblDept = new Label { AutoSize = true, Location = new Point(230, 62), ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 9F) };
        _lblPost = new Label { AutoSize = true, Location = new Point(430, 62), ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 9F) };
        _lblMonth = new Label { AutoSize = true, Location = new Point(620, 62), ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 9F) };
        _lblNet = new Label
        {
            AutoSize = true,
            Location = new Point(30, 84),
            Font = new Font("Microsoft YaHei UI", 9F),
            ForeColor = UiTheme.TextMuted
        };
        card.Controls.AddRange(new Control[] { title, _lblName, _lblDept, _lblPost, _lblMonth, _lblNet });

        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 10, 18, 8), BackColor = UiTheme.Bg };
        body.Controls.Add(_grid);
        _lblEmpty = new Label
        {
            Text = "暂无工资数据",
            Dock = DockStyle.Bottom,
            Height = 0,
            ForeColor = UiTheme.TextMuted
        };

        Controls.Add(body);
        Controls.Add(card);
        Controls.Add(toolbar);
        Controls.Add(header);

        LoadEmployees();
    }

    private void LoadEmployees()
    {
        var table = DbHelper.Query("SELECT emp_id, CONCAT(emp_id, '  ', emp_name) AS disp FROM employee ORDER BY emp_id");
        _cmbEmp.DataSource = table;
        _cmbEmp.DisplayMember = "disp";
        _cmbEmp.ValueMember = "emp_id";
        if (_fixedEmpId != null)
        {
            _cmbEmp.SelectedValue = _fixedEmpId;
            if (_cmbEmp.SelectedIndex < 0 && table.Rows.Count > 0) _cmbEmp.SelectedIndex = 0;
        }
        LoadMonths();
    }

    private string EmpId => Convert.ToString(_cmbEmp.SelectedValue) ?? "";

    private void LoadMonths()
    {
        var months = string.IsNullOrEmpty(EmpId) ? new List<string>() : PayrollRepository.MonthsOfEmployee(EmpId);
        _cmbMonth.Items.Clear();
        if (months.Count == 0)
        {
            _cmbMonth.Text = "";
            Query();
            return;
        }
        _cmbMonth.Items.AddRange(months.Cast<object>().ToArray());
        _cmbMonth.SelectedIndex = 0;
    }

    private void Query()
    {
        if (string.IsNullOrEmpty(EmpId) || string.IsNullOrEmpty(_cmbMonth.Text))
        {
            ShowEmpty("暂无工资数据，请确认已生成工资批次。");
            return;
        }
        _current = PayrollRepository.Payslip(EmpId, _cmbMonth.Text);
        if (_current.Rows.Count == 0)
        {
            ShowEmpty("该月份没有查找到工资单记录。");
            return;
        }
        var row = _current.Rows[0];
        _lblName.Text = Convert.ToString(row["姓名"]);
        _lblDept.Text = "部门：" + Convert.ToString(row["部门"]);
        _lblPost.Text = "岗位：" + Convert.ToString(row["岗位"]);
        _lblMonth.Text = "工资月份：" + Convert.ToString(row["工资月份"]);
        var net = Convert.ToDecimal(row["实发合计"]);
        _lblNet.Text = $"应发合计 {Convert.ToDecimal(row["应发合计"]):N2} 元　　实发合计 {net:N2} 元";

        var table = new DataTable();
        table.Columns.Add("项目");
        table.Columns.Add("金额(元)");
        void Add(string name, decimal value) => table.Rows.Add(name, value.ToString("N2"));
        Add("基本工资", Convert.ToDecimal(row["基本工资"]));
        Add("岗位工资", Convert.ToDecimal(row["岗位工资"]));
        Add("绩效工资", Convert.ToDecimal(row["绩效工资"]));
        Add("加班工资", Convert.ToDecimal(row["加班工资"]));
        Add("餐补与交通补贴", Convert.ToDecimal(row["补贴合计"]));
        Add("应发合计", Convert.ToDecimal(row["应发合计"]));
        Add("社保个人部分", -Convert.ToDecimal(row["社保个人"]));
        Add("公积金个人部分", -Convert.ToDecimal(row["公积金个人"]));
        Add("个人所得税", -Convert.ToDecimal(row["个人所得税"]));
        Add("考勤扣款", -Convert.ToDecimal(row["考勤扣款"]));
        Add("其他扣款", -Convert.ToDecimal(row["其他扣款"]));
        Add("实发合计", net);
        _grid.DataSource = table;
        _printText = BuildPrintText(row);
    }

    private void ShowEmpty(string message)
    {
        _grid.DataSource = null;
        _lblName.Text = "";
        _lblDept.Text = "";
        _lblPost.Text = "";
        _lblMonth.Text = "";
        _lblNet.Text = message;
        _printText = "";
    }

    private static string BuildPrintText(DataRow row)
    {
        return $"薪  资  单\n" +
               $"工号：{row["工号"]}　姓名：{row["姓名"]}　部门：{row["部门"]}　岗位：{row["岗位"]}\n" +
               $"工资月份：{row["工资月份"]}\n" +
               $"基本工资：{Convert.ToDecimal(row["基本工资"]):N2}　　岗位工资：{Convert.ToDecimal(row["岗位工资"]):N2}\n" +
               $"绩效工资：{Convert.ToDecimal(row["绩效工资"]):N2}　　加班工资：{Convert.ToDecimal(row["加班工资"]):N2}\n" +
               $"补贴合计：{Convert.ToDecimal(row["补贴合计"]):N2}　　应发合计：{Convert.ToDecimal(row["应发合计"]):N2}\n" +
               $"社保个人：{Convert.ToDecimal(row["社保个人"]):N2}　　公积金个人：{Convert.ToDecimal(row["公积金个人"]):N2}\n" +
               $"个人所得税：{Convert.ToDecimal(row["个人所得税"]):N2}　　考勤扣款：{Convert.ToDecimal(row["考勤扣款"]):N2}\n" +
               $"实发合计：{Convert.ToDecimal(row["实发合计"]):N2}\n" +
               $"打印时间：{DateTime.Now:yyyy-MM-dd HH:mm}";
    }

    private void Print()
    {
        if (string.IsNullOrEmpty(_printText))
        {
            UiTheme.Info("当前没有可打印的工资条。");
            return;
        }
        var document = new PrintDocument();
        document.DefaultPageSettings.Margins = new Margins(80, 60, 60, 60);
        document.PrintPage += (_, e) =>
        {
            using var font = new Font("Microsoft YaHei UI", 10F);
            using var titleFont = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            var y = 40f;
            var lines = _printText.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var font2 = i == 0 ? titleFont : font;
                e.Graphics!.DrawString(lines[i], font2, Brushes.Black, new PointF(i == 0 ? 120 : 40, y));
                y += i == 0 ? 42 : 28;
            }
        };
        using var preview = new PrintPreviewDialog { Document = document, Width = 800, Height = 600 };
        preview.ShowDialog();
    }

    private void ExportCsv()
    {
        if (_current.Rows.Count == 0)
        {
            UiTheme.Info("当前没有可导出的工资条。");
            return;
        }
        using var dialog = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = $"工资条_{EmpId}_{_cmbMonth.Text}.csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        BackupService.ExportCsv(_current, dialog.FileName);
        UiTheme.Info("已导出到：\n" + dialog.FileName, "导出完成");
    }
}

