using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>员工档案编辑窗体：录入或修改基本信息、任职信息与薪资参数。</summary>
public sealed class EmployeeEditForm : Form
{
    private readonly string? _empId;
    private readonly TextBox _txtEmpId;
    private readonly TextBox _txtName;
    private readonly ComboBox _cmbGender;
    private readonly TextBox _txtIdCard;
    private readonly DateTimePicker _dtBirth;
    private readonly TextBox _txtPhone;
    private readonly ComboBox _cmbDept;
    private readonly TextBox _txtPost;
    private readonly ComboBox _cmbLevel;
    private readonly DateTimePicker _dtEntry;
    private readonly ComboBox _cmbStatus;
    private readonly TextBox _txtBank;
    private readonly TextBox _txtAccount;
    private readonly TextBox _txtSocialBase;
    private readonly TextBox _txtFundRate;
    private readonly TextBox _txtSpecial;

    public bool Saved { get; private set; }

    public EmployeeEditForm(string? empId)
    {
        _empId = empId;
        UiTheme.ApplyForm(this, string.IsNullOrEmpty(empId) ? "新增员工档案" : "编辑员工档案");
        Size = new Size(960, 730);
        var header = UiTheme.Header(this, string.IsNullOrEmpty(empId) ? "新增员工档案" : "编辑员工档案",
            "带 * 的项目为必填；薪资相关参数将作为月度工资核算的依据");

        var host = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };

        UiTheme.SectionTitle(host, "基本信息", 26, 18);
        _txtEmpId = UiTheme.Field(host, "工号 *", UiTheme.Input("如 E019", 160), 26, 46);
        _txtEmpId.ReadOnly = true;
        _txtEmpId.BackColor = Color.FromArgb(245, 247, 250);
        _txtName = UiTheme.Field(host, "姓名 *", UiTheme.Input("请输入姓名", 200), 330, 46);
        _cmbGender = UiTheme.Field(host, "性别", UiTheme.Select(120), 26, 82);
        _cmbGender.Items.AddRange(new object[] { "男", "女" });
        _cmbGender.SelectedIndex = 0;
        _txtIdCard = UiTheme.Field(host, "身份证号 *", UiTheme.Input("18 位身份证号", 220), 330, 82);
        _dtBirth = UiTheme.Field(host, "出生日期", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Width = 150 }, 26, 118);
        _txtPhone = UiTheme.Field(host, "手机号", UiTheme.Input("11 位手机号", 200), 330, 118);

        UiTheme.SectionTitle(host, "任职信息", 26, 166);
        _cmbDept = UiTheme.Field(host, "所属部门 *", UiTheme.Select(160), 26, 194);
        _txtPost = UiTheme.Field(host, "岗位", UiTheme.Input("如 软件工程师", 220), 330, 194);
        _cmbLevel = UiTheme.Field(host, "职级 *", UiTheme.Select(160), 26, 230);
        _dtEntry = UiTheme.Field(host, "入职日期 *", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd", Width = 150 }, 330, 230);
        _cmbStatus = UiTheme.Field(host, "员工状态", UiTheme.Select(120), 26, 266);
        _cmbStatus.Items.AddRange(new object[] { "在职", "试用", "离职", "退休" });
        _cmbStatus.SelectedIndex = 0;
        _txtBank = UiTheme.Field(host, "开户银行", UiTheme.Input("如 中国建设银行", 240), 330, 266);
        _txtAccount = UiTheme.Field(host, "工资卡号", UiTheme.Input("银行卡号", 260), 26, 302);

        UiTheme.SectionTitle(host, "薪资参数", 26, 350);
        _txtSocialBase = UiTheme.Field(host, "社保基数 *", UiTheme.Input("元/月", 160), 26, 378);
        _txtFundRate = UiTheme.Field(host, "公积金比例", UiTheme.Input("百分数，如 7", 170), 330, 378);
        _txtSpecial = UiTheme.Field(host, "专项附加扣除", UiTheme.Input("元/月", 120), 26, 414);

        var lblFormula = new Label
        {
            Location = new Point(28, 452),
            Size = new Size(880, 48),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Text = "核算公式：应发合计 = 基本工资 + 岗位工资 + 绩效工资 + 加班工资 + 补贴；\r\n" +
                   "实发合计 = 应发合计 − 社保个人 − 公积金个人 − 个人所得税 − 考勤扣款 − 其他扣款。"
        };
        host.Controls.Add(lblFormula);

        var btnSave = UiTheme.Primary("保存", 100, 34);
        btnSave.Location = new Point(498, 516);
        var btnCancel = UiTheme.Ghost("取消", 100, 34);
        btnCancel.Location = new Point(606, 516);
        btnSave.Click += (_, _) => Save();
        btnCancel.Click += (_, _) => Close();
        host.Controls.AddRange(new Control[] { btnSave, btnCancel });
        AcceptButton = btnSave;

        Controls.Add(host);
        Controls.Add(header);
        LoadLookups();
        if (!string.IsNullOrEmpty(empId)) LoadEmployee(empId);
        else
        {
            _txtEmpId.Text = EmployeeRepository.NextId();
            _txtSocialBase.Text = "5000";
            _txtFundRate.Text = "7";
            _txtSpecial.Text = "0";
        }
    }

    private void LoadLookups()
    {
        var depts = DeptRepository.ComboList();
        _cmbDept.DataSource = depts;
        _cmbDept.DisplayMember = "dept_name";
        _cmbDept.ValueMember = "dept_id";

        var levels = DbHelper.Query("SELECT level_code, level_name FROM salary_std ORDER BY level_code");
        _cmbLevel.DataSource = levels;
        _cmbLevel.DisplayMember = "level_name";
        _cmbLevel.ValueMember = "level_code";
    }

    private void LoadEmployee(string empId)
    {
        var row = EmployeeRepository.GetRow(empId);
        if (row == null)
        {
            UiTheme.Info("未找到该员工档案。", "提示");
            Close();
            return;
        }
        _txtEmpId.Text = Convert.ToString(row["emp_id"]);
        _txtName.Text = Convert.ToString(row["emp_name"]);
        _cmbGender.SelectedItem = Convert.ToString(row["gender"]) == "女" ? "女" : "男";
        _txtIdCard.Text = Convert.ToString(row["idcard"]);
        if (row["birth"] != DBNull.Value) _dtBirth.Value = (DateTime)row["birth"];
        _txtPhone.Text = Convert.ToString(row["phone"]);
        _cmbDept.SelectedValue = Convert.ToString(row["dept_id"]);
        _txtPost.Text = Convert.ToString(row["post"]);
        _cmbLevel.SelectedValue = Convert.ToString(row["job_level"]);
        if (row["entry_date"] != DBNull.Value) _dtEntry.Value = (DateTime)row["entry_date"];
        _cmbStatus.SelectedIndex = Convert.ToInt32(row["emp_status"]) - 1;
        if (_cmbStatus.SelectedIndex < 0) _cmbStatus.SelectedIndex = 0;
        _txtBank.Text = Convert.ToString(row["bank_name"]);
        _txtAccount.Text = Convert.ToString(row["bank_account"]);
        _txtSocialBase.Text = Convert.ToDecimal(row["social_base"]).ToString("0.00");
        _txtFundRate.Text = Convert.ToDecimal(row["fund_rate"]).ToString("0.00");
        _txtSpecial.Text = Convert.ToDecimal(row["special_deduct"]).ToString("0.00");
    }

    private void Save()
    {
        var name = _txtName.Text.Trim();
        var idcard = _txtIdCard.Text.Trim();
        var phone = _txtPhone.Text.Trim();
        if (name.Length == 0) { UiTheme.Info("请填写员工姓名。"); _txtName.Focus(); return; }
        if (idcard.Length != 18) { UiTheme.Info("身份证号必须为 18 位。"); _txtIdCard.Focus(); return; }
        if (phone.Length > 0 && phone.Length != 11) { UiTheme.Info("手机号必须为 11 位。"); _txtPhone.Focus(); return; }
        if (_cmbDept.SelectedValue == null || _cmbLevel.SelectedValue == null)
        {
            UiTheme.Info("请选择所属部门和职级。");
            return;
        }
        if (UiTheme.ToDecimal(_txtSocialBase.Text) <= 0)
        {
            UiTheme.Info("社保缴费基数必须大于 0。");
            _txtSocialBase.Focus();
            return;
        }

        var data = new Dictionary<string, object?>
        {
            ["emp_id"] = _txtEmpId.Text.Trim(),
            ["emp_name"] = name,
            ["gender"] = _cmbGender.SelectedItem?.ToString() ?? "男",
            ["birth"] = _dtBirth.Value.Date,
            ["idcard"] = idcard,
            ["phone"] = phone.Length == 0 ? null : phone,
            ["dept_id"] = _cmbDept.SelectedValue.ToString(),
            ["post"] = _txtPost.Text.Trim(),
            ["job_level"] = _cmbLevel.SelectedValue.ToString(),
            ["entry_date"] = _dtEntry.Value.Date,
            ["bank_name"] = _txtBank.Text.Trim(),
            ["bank_account"] = _txtAccount.Text.Trim(),
            ["social_base"] = UiTheme.ToDecimal(_txtSocialBase.Text),
            ["fund_rate"] = UiTheme.ToDecimal(_txtFundRate.Text),
            ["special_deduct"] = UiTheme.ToDecimal(_txtSpecial.Text),
            ["emp_status"] = _cmbStatus.SelectedIndex + 1
        };

        try
        {
            if (string.IsNullOrEmpty(_empId)) EmployeeRepository.Insert(data);
            else EmployeeRepository.Update(data);
            LogRepository.Add(Session.Require().UserName, string.IsNullOrEmpty(_empId) ? "新增员工" : "修改员工",
                $"工号 {_txtEmpId.Text.Trim()} {name}");
            Saved = true;
            UiTheme.Info("员工档案已保存。", "保存成功");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }
}



