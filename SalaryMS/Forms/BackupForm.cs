using SalaryMS.Data;
using SalaryMS.Services;

namespace SalaryMS.Forms;

/// <summary>数据备份：导出整库 SQL 脚本，保障工资数据安全。</summary>
public sealed class BackupForm : Form
{
    private readonly TextBox _txtPath;
    private readonly Label _lblResult;

    public BackupForm()
    {
        UiTheme.ApplyForm(this, "数据备份");
        Size = new Size(620, 400);

        var title = new Label
        {
            Text = "工资数据备份",
            Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
            Location = new Point(28, 24),
            AutoSize = true
        };
        var note = new Label
        {
            Text = "备份内容包括：部门、员工、考勤、薪资标准、核算参数、税率、\r\n工资批次与工资单明细、系统账号和操作日志，生成标准 SQL 脚本，\r\n可在 MySQL 中直接执行以恢复数据。",
            Location = new Point(30, 62),
            Size = new Size(540, 70),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 9F)
        };

        var lblPath = new Label { Text = "保存位置", AutoSize = true, Location = new Point(30, 146), ForeColor = UiTheme.TextMuted };
        _txtPath = UiTheme.Input("", 400);
        _txtPath.Location = new Point(30, 170);
        var defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            $"salary_ms_backup_{DateTime.Now:yyyyMMdd_HHmm}.sql");
        _txtPath.Text = defaultPath;

        var btnBrowse = UiTheme.Ghost("浏览", 72);
        btnBrowse.Location = new Point(442, 169);
        btnBrowse.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog { Filter = "SQL 文件|*.sql", FileName = Path.GetFileName(_txtPath.Text) };
            if (dialog.ShowDialog() == DialogResult.OK) _txtPath.Text = dialog.FileName;
        };

        var btnBackup = UiTheme.Primary("开始备份", 120, 34);
        btnBackup.Location = new Point(30, 216);
        btnBackup.Click += (_, _) => DoBackup();

        _lblResult = new Label
        {
            Location = new Point(30, 264),
            Size = new Size(560, 60),
            ForeColor = UiTheme.Green,
            Font = new Font("Microsoft YaHei UI", 9F),
            Text = ""
        };

        Controls.AddRange(new Control[] { title, note, lblPath, _txtPath, btnBrowse, btnBackup, _lblResult });
    }

    private void DoBackup()
    {
        var path = _txtPath.Text.Trim();
        if (path.Length == 0)
        {
            UiTheme.Info("请填写备份文件的保存位置。");
            return;
        }
        try
        {
            var count = BackupService.ExportDatabase(path);
            LogRepository.Add(Session.Require().UserName, "数据备份", $"导出整库备份 {Path.GetFileName(path)}");
            _lblResult.Text = $"备份完成：共导出 {count} 行业务数据。\n文件：{path}";
            UiTheme.Info($"备份完成，共 {count} 行数据。\n{path}", "备份成功");
        }
        catch (Exception ex)
        {
            _lblResult.ForeColor = UiTheme.Danger;
            _lblResult.Text = "备份失败：" + ex.Message;
        }
    }
}
