using System.Data;
using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>薪资标准与核算参数维护：职级工资标准、社保/公积金/个税参数、税率表。</summary>
public sealed class SalaryStdForm : Form
{
    private readonly DataGridView _gridLevel;
    private readonly TextBox _txtCode;
    private readonly TextBox _txtName;
    private readonly TextBox _txtBase;
    private readonly TextBox _txtPost;
    private readonly TextBox _txtPerf;
    private readonly TextBox _txtMeal;
    private readonly TextBox _txtTraffic;
    private readonly DataGridView _gridParam;
    private readonly DataGridView _gridTax;

    public SalaryStdForm()
    {
        UiTheme.ApplyForm(this, "薪资标准与参数", sizable: true);
        Size = new Size(1200, 720);
        MinimumSize = new Size(980, 640);
        var header = UiTheme.Header(this, "薪资标准与参数", "职级工资标准决定员工固定工资，参数表决定社保、公积金、个税与加班费的计算口径");

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 9.5F), Padding = new Point(16, 6) };

        // ---------------- 职级薪资标准 ----------------
        var tabLevel = new TabPage("职级薪资标准") { BackColor = UiTheme.Bg, Padding = new Padding(12) };
        var levelBody = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        _gridLevel = UiTheme.Grid();
        _gridLevel.Location = new Point(6, 6);
        _gridLevel.Size = new Size(796, 560);
        _gridLevel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
        _gridLevel.SelectionChanged += (_, _) => LoadSelected();

        var side = new CardPanel { Location = new Point(812, 6), Size = new Size(362, 560), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        var sideTitle = new Label
        {
            Text = "职级标准详情",
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            Location = new Point(18, 14),
            AutoSize = true
        };
        _txtCode = UiTheme.Field(side, "职级代码", UiTheme.Input("如 L7", 200), 18, 48, 92);
        _txtName = UiTheme.Field(side, "职级名称", UiTheme.Input("如 高级专家", 200), 18, 84, 92);
        _txtBase = UiTheme.Field(side, "基本工资", UiTheme.Input("元/月", 200), 18, 120, 92);
        _txtPost = UiTheme.Field(side, "岗位工资", UiTheme.Input("元/月", 200), 18, 156, 92);
        _txtPerf = UiTheme.Field(side, "绩效基数", UiTheme.Input("元/月", 200), 18, 192, 92);
        _txtMeal = UiTheme.Field(side, "餐费补贴", UiTheme.Input("元/月", 200), 18, 228, 92);
        _txtTraffic = UiTheme.Field(side, "交通补贴", UiTheme.Input("元/月", 200), 18, 264, 92);
        var btnNew = UiTheme.Ghost("新增职级", 96, 32);
        btnNew.Location = new Point(18, 322);
        btnNew.Click += (_, _) =>
        {
            _txtCode.ReadOnly = false;
            _txtCode.BackColor = Color.White;
            _txtCode.Text = "";
            _txtName.Text = "";
            _txtBase.Text = "0.00";
            _txtPost.Text = "0.00";
            _txtPerf.Text = "0.00";
            _txtMeal.Text = "300.00";
            _txtTraffic.Text = "200.00";
            _txtCode.Focus();
        };
        var btnSave = UiTheme.Primary("保存", 88, 32);
        btnSave.Location = new Point(120, 322);
        btnSave.Click += (_, _) => SaveLevel();
        var btnDelete = UiTheme.DangerButton("删除", 88, 32);
        btnDelete.Location = new Point(222, 322);
        btnDelete.Click += (_, _) => DeleteLevel();
        var lblNote = new Label
        {
            Text = "说明：职级代码与员工表的职级字段关联，一个职级可对应多名员工；删除前需确认该职级下没有员工。",
            Location = new Point(18, 368),
            Size = new Size(326, 96),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8.5F)
        };
        side.Controls.AddRange(new Control[] { sideTitle, btnNew, btnSave, btnDelete, lblNote });

        levelBody.Controls.Add(_gridLevel);
        levelBody.Controls.Add(side);
        tabLevel.Controls.Add(levelBody);

        // ---------------- 核算参数与税率 ----------------
        var tabParam = new TabPage("核算参数与税率") { BackColor = UiTheme.Bg, Padding = new Padding(12) };
        var paramBody = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var lblP = new Label { Text = "工资核算参数（可直接修改，保存后立即生效）", Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), Location = new Point(6, 4), AutoSize = true };
        _gridParam = UiTheme.Grid(readOnly: false);
        _gridParam.Location = new Point(6, 32);
        _gridParam.Size = new Size(1128, 210);
        _gridParam.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        var btnSaveParam = UiTheme.Primary("保存参数", 110, 30);
        btnSaveParam.Location = new Point(6, 252);
        btnSaveParam.Click += (_, _) => SaveParams();

        var lblTax = new Label { Text = "个人所得税税率表（七级超额累进，月度应纳税所得额）", Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), Location = new Point(6, 300), AutoSize = true };
        _gridTax = UiTheme.Grid();
        _gridTax.Location = new Point(6, 328);
        _gridTax.Size = new Size(1128, 270);
        _gridTax.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        paramBody.Controls.AddRange(new Control[] { lblP, _gridParam, btnSaveParam, lblTax, _gridTax });
        tabParam.Controls.Add(paramBody);

        tabs.TabPages.Add(tabLevel);
        tabs.TabPages.Add(tabParam);
        Controls.Add(tabs);
        Controls.Add(header);

        ReloadLevels();
        ReloadParams();
    }

    private void ReloadLevels()
    {
        var table = SalaryStdRepository.List();
        _gridLevel.DataSource = table;
    }

    private void ReloadParams()
    {
        var table = DbHelper.Query("SELECT param_key AS 参数代码, param_name AS 参数名称, param_value AS 参数值, remark AS 说明 FROM salary_param ORDER BY param_key");
        _gridParam.DataSource = table;
        if (_gridParam.Columns.Contains("参数代码")) _gridParam.Columns["参数代码"].ReadOnly = true;
        if (_gridParam.Columns.Contains("参数名称")) _gridParam.Columns["参数名称"].ReadOnly = true;
        if (_gridParam.Columns.Contains("说明")) _gridParam.Columns["说明"].ReadOnly = true;
        _gridTax.DataSource = SalaryStdRepository.TaxTable();
    }

    private void LoadSelected()
    {
        if (_gridLevel.CurrentRow == null) return;
        var code = Convert.ToString(_gridLevel.CurrentRow.Cells["职级代码"].Value);
        if (string.IsNullOrEmpty(code)) return;
        var row = SalaryStdRepository.Get(code);
        if (row == null) return;
        _txtCode.Text = code;
        _txtCode.ReadOnly = true;
        _txtCode.BackColor = Color.FromArgb(245, 247, 250);
        _txtName.Text = Convert.ToString(row["level_name"]);
        _txtBase.Text = Convert.ToDecimal(row["base_wage"]).ToString("0.00");
        _txtPost.Text = Convert.ToDecimal(row["post_wage"]).ToString("0.00");
        _txtPerf.Text = Convert.ToDecimal(row["perf_base"]).ToString("0.00");
        _txtMeal.Text = Convert.ToDecimal(row["meal_allow"]).ToString("0.00");
        _txtTraffic.Text = Convert.ToDecimal(row["traffic_allow"]).ToString("0.00");
    }

    private void SaveLevel()
    {
        var code = _txtCode.Text.Trim().ToUpperInvariant();
        var name = _txtName.Text.Trim();
        if (code.Length != 2 || name.Length == 0)
        {
            UiTheme.Info("职级代码为 2 位字符（如 L7），职级名称不能为空。");
            return;
        }
        if (UiTheme.ToDecimal(_txtBase.Text) <= 0)
        {
            UiTheme.Info("基本工资必须大于 0。");
            return;
        }
        try
        {
            SalaryStdRepository.Save(code, name, UiTheme.ToDecimal(_txtBase.Text), UiTheme.ToDecimal(_txtPost.Text),
                UiTheme.ToDecimal(_txtPerf.Text), UiTheme.ToDecimal(_txtMeal.Text), UiTheme.ToDecimal(_txtTraffic.Text));
            LogRepository.Add(Session.Require().UserName, "维护薪资标准", $"职级 {code} {name}");
            UiTheme.Info("职级薪资标准已保存。", "保存成功");
            ReloadLevels();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }

    private void DeleteLevel()
    {
        var code = _txtCode.Text.Trim();
        if (code.Length == 0) return;
        var reason = SalaryStdRepository.CheckDelete(code);
        if (reason.Length > 0) { UiTheme.Info(reason, "无法删除"); return; }
        if (!UiTheme.Confirm($"确定删除职级 {code} 吗？", "删除确认")) return;
        try
        {
            SalaryStdRepository.Delete(code);
            ReloadLevels();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "删除失败");
        }
    }

    private void SaveParams()
    {
        if (_gridParam.DataSource is not DataTable table) return;
        try
        {
            foreach (DataRow row in table.Rows)
            {
                var key = Convert.ToString(row["参数代码"]);
                var value = Convert.ToDecimal(row["参数值"]);
                SalaryStdRepository.SaveParam(key, value);
            }
            LogRepository.Add(Session.Require().UserName, "修改核算参数", "更新社保、公积金、个税等核算参数");
            UiTheme.Info("核算参数已保存，下次核算立即生效。", "保存成功");
            ReloadParams();
        }
        catch (DataAccessException ex)
        {
            UiTheme.Info(ex.Message, "保存失败");
        }
    }
}



