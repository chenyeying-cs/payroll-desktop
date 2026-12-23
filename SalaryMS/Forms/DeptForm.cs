using System.Data;
using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>部门管理：维护部门编号、名称、负责人与上下级关系，删除前校验关联数据。</summary>
public sealed class DeptForm : Form
{
    private readonly DataGridView _grid;
    private readonly TextBox _txtId;
    private readonly TextBox _txtName;
    private readonly ComboBox _cmbHead;
    private readonly ComboBox _cmbParent;
    private readonly Label _lblMode;
    private bool _creating;

    public DeptForm()
    {
        UiTheme.ApplyForm(this, "部门管理", sizable: true);
        Size = new Size(1080, 660);
        MinimumSize = new Size(940, 600);
        var header = UiTheme.Header(this, "部门管理", "一个部门包含多名员工，部门之间存在上下级关系；删除前自动校验关联数据");

        var toolbar = UiTheme.Toolbar(this, 54);
        var btnNew = UiTheme.Ghost("新增部门", 96);
        btnNew.Location = new Point(18, 11);
        btnNew.Click += (_, _) => NewDept();
        var btnSave = UiTheme.Primary("保存", 80);
        btnSave.Location = new Point(122, 11);
        btnSave.Click += (_, _) => SaveDept();
        var btnDelete = UiTheme.DangerButton("删除", 80);
        btnDelete.Location = new Point(210, 11);
        btnDelete.Click += (_, _) => DeleteDept();
        var btnRefresh = UiTheme.Ghost("刷新", 80);
        btnRefresh.Location = new Point(298, 11);
        btnRefresh.Click += (_, _) => Reload();
        toolbar.Controls.AddRange(new Control[] { btnNew, btnSave, btnDelete, btnRefresh });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 10, 18, 12), BackColor = UiTheme.Bg };
        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;
        _grid.SelectionChanged += (_, _) =>
        {
            if (!_creating) LoadSelected();
        };

        var side = new CardPanel { Dock = DockStyle.Right, Width = 366, Padding = new Padding(18, 14, 18, 14) };
        _lblMode = new Label
        {
            Text = "部门详情",
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 14)
        };
        _txtId = UiTheme.Field(side, "部门编号", UiTheme.Input("如 D006", 180), 18, 50, 88);
        _txtName = UiTheme.Field(side, "部门名称", UiTheme.Input("如 生产制造部", 236), 18, 86, 88);
        _cmbHead = UiTheme.Field(side, "负责人", UiTheme.Select(236), 18, 122, 88);
        _cmbParent = UiTheme.Field(side, "上级部门", UiTheme.Select(236), 18, 158, 88);

        var lblNote = new Label
        {
            Text = "说明：\r\n· 部门编号为 4 位，如 D006；\r\n· 负责人只能选择系统内已有员工；\r\n· 顶层部门的上级部门可留空；\r\n· 部门下仍有员工或下级部门时不能删除。",
            Location = new Point(18, 200),
            Size = new Size(326, 150),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8F)
        };
        side.Controls.Add(lblNote);

        body.Controls.Add(_grid);
        body.Controls.Add(side);
        Controls.Add(body);
        Controls.Add(toolbar);
        Controls.Add(header);

        LoadLookups();
        Reload();
    }

    private void LoadLookups()
    {
        var heads = DbHelper.Query("SELECT emp_id, CONCAT(emp_id, '  ', emp_name) AS disp FROM employee ORDER BY emp_id");
        var blank = heads.NewRow();
        blank["emp_id"] = "";
        blank["disp"] = "（暂不指定）";
        heads.Rows.InsertAt(blank, 0);
        _cmbHead.DataSource = heads;
        _cmbHead.DisplayMember = "disp";
        _cmbHead.ValueMember = "emp_id";

        var parents = DeptRepository.ComboList();
        var parentBlank = parents.NewRow();
        parentBlank["dept_id"] = "";
        parentBlank["dept_name"] = "（无上级部门）";
        parents.Rows.InsertAt(parentBlank, 0);
        _cmbParent.DataSource = parents;
        _cmbParent.DisplayMember = "dept_name";
        _cmbParent.ValueMember = "dept_id";
    }

    private void Reload()
    {
        try
        {
            var table = DeptRepository.List();
            _grid.DataSource = table;
            foreach (var name in new[] { "上级部门", "上级部门名称" })
                if (_grid.Columns.Contains(name)) _grid.Columns[name].Visible = false;
            var weights = new Dictionary<string, float> { ["部门编号"] = 94f, ["部门名称"] = 148f, ["负责人"] = 78f, ["负责人姓名"] = 92f, ["员工人数"] = 76f };
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.FillWeight = weights.TryGetValue(column.HeaderText, out var weight) ? weight : 90f;
            }
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "加载失败");
        }
    }

    private void LoadSelected()
    {
        if (_grid.CurrentRow == null) return;
        var id = Convert.ToString(_grid.CurrentRow.Cells["部门编号"].Value);
        if (string.IsNullOrEmpty(id)) return;
        var row = DeptRepository.Get(id);
        if (row == null) return;
        _lblMode.Text = $"部门详情　·　{id}";
        _txtId.Text = id;
        _txtId.ReadOnly = true;
        _txtId.BackColor = Color.FromArgb(245, 247, 250);
        _txtName.Text = Convert.ToString(row["dept_name"]);
        _cmbHead.SelectedValue = Convert.ToString(row["dept_head"]);
        _cmbParent.SelectedValue = Convert.ToString(row["parent_dept_id"]);
    }

    private void NewDept()
    {
        _creating = true;
        _lblMode.Text = "新增部门";
        _txtId.Text = DeptRepository.NextId();
        _txtId.ReadOnly = false;
        _txtId.BackColor = Color.White;
        _txtName.Text = "";
        _cmbHead.SelectedIndex = 0;
        _cmbParent.SelectedIndex = 0;
        _txtName.Focus();
        _creating = false;
    }

    private void SaveDept()
    {
        var id = _txtId.Text.Trim();
        var name = _txtName.Text.Trim();
        if (id.Length == 0 || name.Length == 0)
        {
            UiTheme.Info("请填写部门编号和部门名称。");
            return;
        }
        var head = Convert.ToString(_cmbHead.SelectedValue);
        var parent = Convert.ToString(_cmbParent.SelectedValue);
        if (parent == id)
        {
            UiTheme.Info("上级部门不能选择本部门。");
            return;
        }
        try
        {
            var existing = DeptRepository.Get(id);
            if (existing == null) DeptRepository.Insert(id, name, head, parent);
            else DeptRepository.Update(id, name, head, parent);
            LogRepository.Add(Session.Require().UserName, "维护部门", $"{(existing == null ? "新增" : "修改")}部门 {id} {name}");
            UiTheme.Info("部门信息已保存。", "保存成功");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }

    private void DeleteDept()
    {
        if (_grid.CurrentRow == null) return;
        var id = Convert.ToString(_grid.CurrentRow.Cells["部门编号"].Value);
        if (string.IsNullOrEmpty(id)) return;
        var reason = DeptRepository.CheckDelete(id);
        if (reason.Length > 0)
        {
            UiTheme.Info(reason, "无法删除");
            return;
        }
        if (!UiTheme.Confirm($"确定删除部门 {id} 吗？", "删除确认")) return;
        try
        {
            DeptRepository.Delete(id);
            LogRepository.Add(Session.Require().UserName, "删除部门", $"删除部门 {id}");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "删除失败");
        }
    }
}


