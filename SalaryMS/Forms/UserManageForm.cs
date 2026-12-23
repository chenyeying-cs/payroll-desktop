using System.Data;
using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>账号管理：管理员创建账号、调整角色、重置密码、启用停用。</summary>
public sealed class UserManageForm : Form
{
    private readonly DataGridView _grid;
    private readonly Label _lblInfo;

    public UserManageForm()
    {
        UiTheme.ApplyForm(this, "账号管理", sizable: true);
        Size = new Size(1000, 620);
        MinimumSize = new Size(900, 560);
        var header = UiTheme.Header(this, "账号管理", "管理员账号拥有全部权限；薪酬专员可维护工资业务；普通员工仅可查询本人工资条");

        var toolbar = UiTheme.Toolbar(this, 56);
        var btnAdd = UiTheme.Primary("新增账号", 96);
        btnAdd.Location = new Point(18, 12);
        btnAdd.Click += (_, _) => AddAccount();
        var btnEdit = UiTheme.Ghost("修改角色", 96);
        btnEdit.Location = new Point(124, 12);
        btnEdit.Click += (_, _) => EditAccount();
        var btnReset = UiTheme.Ghost("重置密码", 96);
        btnReset.Location = new Point(230, 12);
        btnReset.Click += (_, _) => ResetPassword();
        var btnToggle = UiTheme.Ghost("启用/停用", 104);
        btnToggle.Location = new Point(336, 12);
        btnToggle.Click += (_, _) => ToggleStatus();
        var btnDelete = UiTheme.DangerButton("删除账号", 96);
        btnDelete.Location = new Point(450, 12);
        btnDelete.Click += (_, _) => DeleteAccount();
        var btnRefresh = UiTheme.Ghost("刷新", 80);
        btnRefresh.Location = new Point(556, 12);
        btnRefresh.Click += (_, _) => Reload();
        toolbar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnReset, btnToggle, btnDelete, btnRefresh });

        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = UiTheme.Bg };
        _lblInfo = new Label { Location = new Point(20, 9), AutoSize = true, ForeColor = UiTheme.TextMuted, Font = new Font("Microsoft YaHei UI", 8.5F) };
        bottom.Controls.Add(_lblInfo);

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
            _grid.DataSource = UserRepository.List();
            if (_grid.Columns.Contains("类型码")) _grid.Columns["类型码"].Visible = false;
            _lblInfo.Text = "所有密码以 SHA-256 摘要存储，数据库中不保存明文；初始密码建议 123456 并提醒用户修改。";
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "加载失败");
        }
    }

    private string? SelectedUser()
        => _grid.CurrentRow == null ? null : Convert.ToString(_grid.CurrentRow.Cells["登录账号"].Value);

    private void AddAccount()
    {
        using var form = new AccountEditForm(null);
        if (form.ShowDialog() == DialogResult.OK) Reload();
    }

    private void EditAccount()
    {
        var userName = SelectedUser();
        if (string.IsNullOrEmpty(userName)) { UiTheme.Info("请先选择一个账号。"); return; }
        using var form = new AccountEditForm(userName);
        if (form.ShowDialog() == DialogResult.OK) Reload();
    }

    private void ResetPassword()
    {
        var userName = SelectedUser();
        if (string.IsNullOrEmpty(userName)) { UiTheme.Info("请先选择一个账号。"); return; }
        using var form = new TextPromptForm("重置密码", $"为账号 {userName} 设置新密码：", "123456");
        if (form.ShowDialog() != DialogResult.OK) return;
        if (form.Value.Length < 6) { UiTheme.Info("密码长度不能少于 6 位。"); return; }
        UserRepository.ResetPassword(userName, form.Value);
        LogRepository.Add(Session.Require().UserName, "重置密码", $"重置账号 {userName} 的密码");
        UiTheme.Info("密码已重置。", "操作完成");
    }

    private void ToggleStatus()
    {
        var userName = SelectedUser();
        if (string.IsNullOrEmpty(userName)) { UiTheme.Info("请先选择一个账号。"); return; }
        if (userName == Session.Require().UserName)
        {
            UiTheme.Info("不能停用当前登录账号。");
            return;
        }
        var status = Convert.ToString(_grid.CurrentRow!.Cells["状态"].Value) == "启用" ? 0 : 1;
        UserRepository.SetStatus(userName, status);
        LogRepository.Add(Session.Require().UserName, "账号状态", $"账号 {userName} 改为 {(status == 1 ? "启用" : "停用")}");
        Reload();
    }

    private void DeleteAccount()
    {
        var userName = SelectedUser();
        if (string.IsNullOrEmpty(userName)) { UiTheme.Info("请先选择一个账号。"); return; }
        if (userName == "admin" || userName == Session.Require().UserName)
        {
            UiTheme.Info("系统管理员账号不能删除。");
            return;
        }
        if (!UiTheme.Confirm($"确定删除账号 {userName} 吗？", "删除确认")) return;
        try
        {
            UserRepository.Delete(userName);
            LogRepository.Add(Session.Require().UserName, "删除账号", $"删除账号 {userName}");
            Reload();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "删除失败");
        }
    }
}

/// <summary>账号新增/编辑对话框。</summary>
internal sealed class AccountEditForm : Form
{
    private readonly string? _userName;
    private readonly TextBox _txtUser;
    private readonly TextBox _txtPwd;
    private readonly ComboBox _cmbType;
    private readonly ComboBox _cmbEmp;
    private readonly Label _lblPwd;

    public AccountEditForm(string? userName)
    {
        _userName = userName;
        UiTheme.ApplyForm(this, string.IsNullOrEmpty(userName) ? "新增账号" : "修改账号角色");
        Size = new Size(460, 360);
        FormBorderStyle = FormBorderStyle.FixedDialog;

        var title = new Label
        {
            Text = string.IsNullOrEmpty(userName) ? "新增登录账号" : $"账号 {userName}",
            Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
            Location = new Point(24, 20),
            AutoSize = true
        };

        _txtUser = UiTheme.Field(this, "登录账号", UiTheme.Input("字母或数字", 220), 24, 62);
        _lblPwd = UiTheme.FieldLabel("初始密码");
        _lblPwd.Location = new Point(24, 100);
        _txtPwd = UiTheme.Input("不少于 6 位", 220);
        _txtPwd.Location = new Point(112, 97);
        _cmbType = UiTheme.Field(this, "账号类型", UiTheme.Select(160), 24, 134);
        _cmbType.Items.AddRange(new object[] { "系统管理员", "薪酬专员", "普通员工" });
        _cmbType.SelectedIndex = 2;
        _cmbEmp = UiTheme.Field(this, "绑定工号", UiTheme.Select(220), 24, 170);

        var lblNote = new Label
        {
            Text = "普通员工账号需绑定工号，用于查询本人工资条；\r\n管理员、薪酬专员可不绑定工号。",
            Location = new Point(24, 206),
            Size = new Size(400, 40),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F)
        };

        var ok = UiTheme.Primary("保存", 100, 32);
        ok.Location = new Point(214, 262);
        ok.Click += (_, _) => Save();
        var cancel = UiTheme.Ghost("取消", 100, 32);
        cancel.Location = new Point(324, 262);
        cancel.Click += (_, _) => Close();
        Controls.AddRange(new Control[] { title, _txtUser, _lblPwd, _txtPwd, _cmbType, _cmbEmp, lblNote, ok, cancel });
        AcceptButton = ok;

        var emps = DbHelper.Query("SELECT emp_id, CONCAT(emp_id, '  ', emp_name) AS disp FROM employee ORDER BY emp_id");
        var blank = emps.NewRow();
        blank["emp_id"] = "";
        blank["disp"] = "（不绑定工号）";
        emps.Rows.InsertAt(blank, 0);
        _cmbEmp.DataSource = emps;
        _cmbEmp.DisplayMember = "disp";
        _cmbEmp.ValueMember = "emp_id";

        if (!string.IsNullOrEmpty(userName))
        {
            _txtUser.Text = userName;
            _txtUser.ReadOnly = true;
            _txtUser.BackColor = Color.FromArgb(245, 247, 250);
            _txtPwd.Visible = false;
            _lblPwd.Visible = false;
            var row = DbHelper.Query("SELECT user_type, emp_id FROM sys_user WHERE user_name = @u", DbHelper.P("@u", userName));
            if (row.Rows.Count > 0)
            {
                _cmbType.SelectedIndex = Convert.ToInt32(row.Rows[0]["user_type"]) - 1;
                _cmbEmp.SelectedValue = Convert.ToString(row.Rows[0]["emp_id"]);
            }
        }
    }

    private void Save()
    {
        var userName = _txtUser.Text.Trim();
        var pwd = _txtPwd.Text.Trim();
        var type = _cmbType.SelectedIndex + 1;
        var empId = Convert.ToString(_cmbEmp.SelectedValue);
        if (userName.Length < 2) { UiTheme.Info("登录账号至少 2 位。"); return; }
        if (string.IsNullOrEmpty(_userName) && pwd.Length < 6) { UiTheme.Info("初始密码不少于 6 位。"); return; }
        if (type == 3 && string.IsNullOrEmpty(empId)) { UiTheme.Info("普通员工账号必须绑定工号。"); return; }

        try
        {
            if (string.IsNullOrEmpty(_userName))
            {
                if (UserRepository.Exists(userName)) { UiTheme.Info("该登录账号已存在。"); return; }
                UserRepository.Create(userName, pwd, type, empId);
                LogRepository.Add(Session.Require().UserName, "新增账号", $"创建 {userName}");
            }
            else
            {
                UserRepository.UpdateType(userName, type, empId);
                LogRepository.Add(Session.Require().UserName, "修改账号", $"账号 {userName} 类型改为 {_cmbType.Text}");
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }
}
