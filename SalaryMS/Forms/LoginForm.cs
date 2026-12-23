using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>登录窗体：校验账号密码，按用户类型进入不同工作台。</summary>
public sealed class LoginForm : Form
{
    private readonly TextBox txtUser;
    private readonly TextBox txtPwd;
    private readonly Label lblError;

    public LoginForm()
    {
        UiTheme.ApplyForm(this, "工资管理信息系统 - 登录");
        Size = new Size(480, 580);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.White;

        var banner = new Panel { Dock = DockStyle.Top, Height = 168, BackColor = UiTheme.HeaderBg };
        var logo = new Label
        {
            Text = "工资管理信息系统",
            Font = new Font("Microsoft YaHei UI", 21F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(40, 52)
        };
        var en = new Label
        {
            Text = "SALARY  MANAGEMENT  INFORMATION  SYSTEM",
            Font = new Font("Segoe UI", 8F),
            ForeColor = Color.FromArgb(154, 176, 198),
            AutoSize = true,
            Location = new Point(43, 96)
        };
        var line = new Panel { BackColor = Color.FromArgb(63, 82, 100), Location = new Point(40, 128), Size = new Size(56, 3) };
        banner.Controls.AddRange(new Control[] { logo, en, line });

        var caption = new Label
        {
            Text = "账号登录",
            Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
            ForeColor = UiTheme.Text,
            AutoSize = true,
            Location = new Point(40, 196)
        };

        var lblUser = new Label { Text = "用户名", Location = new Point(40, 242), AutoSize = true, ForeColor = UiTheme.TextMuted };
        txtUser = new TextBox
        {
            Location = new Point(40, 266),
            Width = 384,
            Font = new Font("Microsoft YaHei UI", 11F),
            BorderStyle = BorderStyle.FixedSingle,
            PlaceholderText = "请输入登录账号"
        };
        var lblPwd = new Label { Text = "密码", Location = new Point(40, 310), AutoSize = true, ForeColor = UiTheme.TextMuted };
        txtPwd = new TextBox
        {
            Location = new Point(40, 334),
            Width = 384,
            Font = new Font("Microsoft YaHei UI", 11F),
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = true,
            PlaceholderText = "请输入登录密码"
        };

        var btnLogin = UiTheme.Primary("登  录", 384, 40);
        btnLogin.Location = new Point(40, 390);
        btnLogin.Font = new Font("Microsoft YaHei UI", 10.5F);

        lblError = new Label
        {
            Location = new Point(40, 436),
            Size = new Size(384, 20),
            ForeColor = UiTheme.Danger,
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Text = ""
        };

        var hint = new Label
        {
            Text = "演示账号（密码均为 123456）\r\n" +
                   "admin　系统管理员　　hr01　薪酬专员\r\n" +
                   "E009　普通员工（自助查询）",
            Location = new Point(40, 462),
            Size = new Size(384, 66),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 8F)
        };

        Controls.AddRange(new Control[] { banner, caption, lblUser, txtUser, lblPwd, txtPwd, btnLogin, lblError, hint });
        AcceptButton = btnLogin;
        btnLogin.Click += (_, _) => DoLogin();
        txtUser.Text = "admin";
        txtPwd.Text = "123456";
    }

    private void DoLogin()
    {
        lblError.Text = "";
        var user = txtUser.Text.Trim();
        var pwd = txtPwd.Text;
        if (user.Length == 0 || pwd.Length == 0)
        {
            lblError.Text = "用户名和密码不能为空。";
            return;
        }

        try
        {
            var session = UserRepository.Login(user, pwd);
            if (session == null)
            {
                lblError.Text = "用户名或密码不正确，或账号已被停用。";
                txtPwd.SelectAll();
                txtPwd.Focus();
                return;
            }
            Session.CurrentUser = session;
            LogRepository.Add(user, "登录", $"{session.RoleName} 登录系统");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (DataAccessException ex)
        {
            MessageBox.Show(ex.Message, "数据库连接失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
