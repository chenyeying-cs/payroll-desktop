namespace SalaryMS.Forms;

/// <summary>通用文本输入对话框（用于重置密码等简单输入）。</summary>
internal sealed class TextPromptForm : Form
{
    private readonly TextBox _textBox;

    public string Value => _textBox.Text.Trim();

    public TextPromptForm(string title, string caption, string defaultValue = "")
    {
        UiTheme.ApplyForm(this, title);
        Size = new Size(400, 190);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        var lbl = new Label
        {
            Text = caption,
            AutoSize = true,
            Location = new Point(24, 26),
            ForeColor = UiTheme.TextMuted,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        _textBox = new TextBox
        {
            Location = new Point(24, 54),
            Width = 340,
            Font = new Font("Microsoft YaHei UI", 10F),
            Text = defaultValue
        };
        var ok = UiTheme.Primary("确定", 100, 32);
        ok.Location = new Point(158, 104);
        ok.DialogResult = DialogResult.OK;
        var cancel = UiTheme.Ghost("取消", 100, 32);
        cancel.Location = new Point(268, 104);
        cancel.DialogResult = DialogResult.Cancel;
        Controls.AddRange(new Control[] { lbl, _textBox, ok, cancel });
        AcceptButton = ok;
        CancelButton = cancel;
    }
}
