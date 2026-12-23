using System.Data;
using SalaryMS.Data;

namespace SalaryMS.Forms;

/// <summary>操作日志：审计登录、档案维护、核算发放等关键操作。</summary>
public sealed class LogForm : Form
{
    private readonly DataGridView _grid;
    private readonly TextBox _txtFilter;

    public LogForm()
    {
        UiTheme.ApplyForm(this, "操作日志", sizable: true);
        Size = new Size(1000, 620);
        MinimumSize = new Size(900, 560);
        var header = UiTheme.Header(this, "操作日志", "记录登录、员工与部门维护、考勤、核算、发放等关键操作，便于审计与追溯");

        var toolbar = UiTheme.Toolbar(this, 56);
        _txtFilter = UiTheme.Input("按操作人或操作类型过滤", 240);
        _txtFilter.Location = new Point(18, 13);
        var btnQuery = UiTheme.Primary("查询", 76);
        btnQuery.Location = new Point(270, 12);
        btnQuery.Click += (_, _) => Reload();
        var btnRefresh = UiTheme.Ghost("刷新", 76);
        btnRefresh.Location = new Point(356, 12);
        btnRefresh.Click += (_, _) => Reload();
        toolbar.Controls.AddRange(new Control[] { _txtFilter, btnQuery, btnRefresh });

        _grid = UiTheme.Grid();
        _grid.Dock = DockStyle.Fill;

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 10), BackColor = UiTheme.Bg };
        body.Controls.Add(_grid);
        Controls.Add(body);
        Controls.Add(toolbar);
        Controls.Add(header);

        Reload();
    }

    private void Reload()
    {
        try
        {
            var table = LogRepository.List();
            var keyword = _txtFilter.Text.Trim();
            if (keyword.Length > 0)
            {
                var filtered = table.Clone();
                foreach (DataRow row in table.Rows)
                {
                    if (Convert.ToString(row["操作人"]).Contains(keyword) || Convert.ToString(row["操作类型"]).Contains(keyword))
                        filtered.ImportRow(row);
                }
                table = filtered;
            }
            _grid.DataSource = table;
            var weights = new Dictionary<string, float>
            {
                ["序号"] = 46f, ["操作人"] = 76f, ["操作类型"] = 100f, ["操作内容"] = 240f, ["操作时间"] = 116f
            };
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
}

