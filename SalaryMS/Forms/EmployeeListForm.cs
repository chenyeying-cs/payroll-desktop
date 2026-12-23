using SalaryMS.Data;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>员工档案列表：支持按工号/姓名、部门、状态组合查询，并提供增删改入口。</summary>
public sealed class EmployeeListForm : Form
{
    private readonly TextBox _txtSearch;
    private readonly ComboBox _cmbDept;
    private readonly ComboBox _cmbStatus;
    private readonly DataGridView _grid;
    private readonly Label _lblCount;

    public EmployeeListForm()
    {
        UiTheme.ApplyForm(this, "员工档案管理", sizable: true);
        Size = new Size(1120, 776);
        MinimumSize = new Size(960, 600);
        var header = UiTheme.Header(this, "员工档案管理", "维护员工基本信息、任职信息与薪资核算参数");

        var toolbar = UiTheme.Toolbar(this, 56);
        _txtSearch = UiTheme.Input("工号 / 姓名 / 身份证号", 220);
        _txtSearch.Location = new Point(18, 13);
        _txtSearch.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) Reload(); };

        _cmbDept = UiTheme.Select(150);
        _cmbDept.Location = new Point(246, 13);
        _cmbDept.SelectedIndexChanged += (_, _) => Reload();

        _cmbStatus = UiTheme.Select(110);
        _cmbStatus.Location = new Point(404, 13);
        _cmbStatus.Items.AddRange(new object[] { "全部状态", "在职", "试用", "离职", "退休" });
        _cmbStatus.SelectedIndex = 0;
        _cmbStatus.SelectedIndexChanged += (_, _) => Reload();

        var btnQuery = UiTheme.Primary("查询", 76);
        btnQuery.Location = new Point(560, 12);
        btnQuery.Click += (_, _) => Reload();

        var btnAdd = UiTheme.Ghost("新增", 76);
        btnAdd.Location = new Point(646, 12);
        btnAdd.Click += (_, _) => Edit(null);

        var btnEdit = UiTheme.Ghost("修改", 76);
        btnEdit.Location = new Point(732, 12);
        btnEdit.Click += (_, _) => Edit(SelectedEmpId());

        var btnDelete = UiTheme.DangerButton("删除", 76);
        btnDelete.Location = new Point(818, 12);
        btnDelete.Click += (_, _) => DeleteSelected();

        var btnExport = UiTheme.Ghost("导出 CSV", 104);
        btnExport.Location = new Point(904, 12);
        btnExport.Click += (_, _) => ExportCsv();

        var btnRefresh = UiTheme.Ghost("刷新", 76);
        btnRefresh.Location = new Point(1018, 12);
        btnRefresh.Click += (_, _) => Reload();

        toolbar.Controls.AddRange(new Control[] { _txtSearch, _cmbDept, _cmbStatus, btnQuery, btnAdd, btnEdit, btnDelete, btnExport, btnRefresh });

        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Edit(SelectedEmpId()); };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = UiTheme.Bg };
        _lblCount = new Label { Location = new Point(20, 8), AutoSize = true, ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 8.5F) };
        var tip = new Label
        {
            Text = "双击一行可直接修改；删除前系统会校验工资单与账号绑定情况",
            AutoSize = true,
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Location = new Point(420, 8)
        };
        bottom.Controls.AddRange(new Control[] { _lblCount, tip });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 4), BackColor = UiTheme.Bg };
        body.Controls.Add(_grid);
        Controls.Add(body);
        Controls.Add(bottom);
        Controls.Add(toolbar);
        Controls.Add(header);

        LoadDepts();
        Reload();
    }

    private void LoadDepts()
    {
        var table = DeptRepository.ComboList();
        var row = table.NewRow();
        row["dept_id"] = "";
        row["dept_name"] = "全部部门";
        table.Rows.InsertAt(row, 0);
        _cmbDept.DataSource = table;
        _cmbDept.DisplayMember = "dept_name";
        _cmbDept.ValueMember = "dept_id";
        _cmbDept.SelectedIndex = 0;
    }

    private void Reload()
    {
        try
        {
            var deptId = _cmbDept.SelectedIndex <= 0 ? null : Convert.ToString(_cmbDept.SelectedValue);
            var status = _cmbStatus.SelectedIndex;
            var table = EmployeeRepository.Search(_txtSearch.Text, deptId, status);
            _grid.DataSource = table;
            _lblCount.Text = $"共 {table.Rows.Count} 条员工档案";

            if (_grid.Columns.Contains("状态码")) _grid.Columns["状态码"].Visible = false;
            if (_grid.Columns.Contains("部门编号")) _grid.Columns["部门编号"].Visible = false;
            if (_grid.Columns.Contains("职级")) _grid.Columns["职级"].Visible = false;
            if (_grid.Columns.Contains("社保基数")) _grid.Columns["社保基数"].Visible = false;
            if (_grid.Columns.Contains("专项附加扣除")) _grid.Columns["专项附加扣除"].Visible = false;
            foreach (var name in new[] { "工号", "姓名", "性别", "状态" })
            {
                if (_grid.Columns.Contains(name)) _grid.Columns[name].FillWeight = 60;
            }
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "查询失败");
        }
    }

    private string? SelectedEmpId()
    {
        if (_grid.CurrentRow == null) return null;
        return Convert.ToString(_grid.CurrentRow.Cells["工号"].Value);
    }

    private void Edit(string? empId)
    {
        if (empId != null && !Session.Require().CanManage)
        {
            UiTheme.Info("当前账号没有修改员工档案的权限。");
            return;
        }
        using var form = new EmployeeEditForm(empId);
        if (form.ShowDialog() == DialogResult.OK) Reload();
    }

    private void DeleteSelected()
    {
        var empId = SelectedEmpId();
        if (empId == null)
        {
            UiTheme.Info("请先选中一行员工记录。");
            return;
        }
        var name = Convert.ToString(_grid.CurrentRow!.Cells["姓名"].Value);
        var reason = EmployeeRepository.CheckDelete(empId);
        if (reason.Length > 0)
        {
            UiTheme.Info(reason, "无法删除");
            return;
        }
        if (!UiTheme.Confirm($"确定删除员工 {empId} {name} 的档案及考勤记录吗？此操作不可恢复。", "删除确认")) return;
        try
        {
            EmployeeRepository.Delete(empId);
            LogRepository.Add(Session.Require().UserName, "删除员工", $"删除工号 {empId} {name}");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "删除失败");
        }
    }

    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "CSV 文件|*.csv",
            FileName = $"员工档案_{DateTime.Now:yyyyMMdd}.csv"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        if (_grid.DataSource is not System.Data.DataTable table) return;
        BackupService.ExportCsv(table, dialog.FileName);
        UiTheme.Info("已导出到：\n" + dialog.FileName, "导出完成");
    }
}


