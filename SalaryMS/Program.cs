using System.Drawing.Imaging;
using SalaryMS.Data;
using SalaryMS.Forms;
using SalaryMS.Services;

namespace SalaryMS;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--seed")
        {
            RunSeed();
            return;
        }
        if (args.Length > 0 && args[0] == "--snap")
        {
            RunSnapshot(args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "shots"));
            return;
        }

        ApplicationConfiguration.Initialize();
        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) break;
            using var main = new MainForm();
            Application.Run(main);
            if (!main.LogoutRequested) break;
        }
    }

    /// <summary>初始化演示数据：核算 2026-10、2026-11 两个月工资，其中 10 月标记为已发放。</summary>
    private static void RunSeed()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            DbHelper.TestConnection();
            foreach (var month in new[] { "2026-10", "2026-11" })
            {
                var calc = PayrollService.Calculate(month);
                var batchId = PayrollRepository.SaveBatch(month, calc.Rows, "system");
                Console.WriteLine($"已生成批次 {batchId}：{calc.Rows.Count} 人，实发合计 {calc.Rows.Sum(r => r.NetPay):N2}");
            }
            var oct = PayrollRepository.BatchOf("2026-10");
            if (oct != null && oct.Status != PayrollRepository.StatusPaid)
            {
                PayrollRepository.MarkPaid(oct.BatchId, "system");
                Console.WriteLine($"批次 {oct.BatchId} 已标记发放");
            }
            Console.WriteLine("演示数据生成完成。");
        }
        catch (Exception ex)
        {
            Console.WriteLine("生成失败：" + ex.Message);
        }
    }

    /// <summary>逐个渲染功能界面并导出 PNG，用于文档配图与演示素材。</summary>
    private static void RunSnapshot(string directory)
    {
        ApplicationConfiguration.Initialize();
        Directory.CreateDirectory(directory);
        Session.CurrentUser = UserRepository.Login("admin", "123456");
        if (Session.CurrentUser == null)
        {
            Console.WriteLine("登录失败，无法生成截图。");
            return;
        }
        var results = new List<string>();

        Capture(new LoginForm(), Path.Combine(directory, "01-登录界面.png"), results);
        Capture(new MainForm(), Path.Combine(directory, "02-系统主界面.png"), results);
        Capture(new EmployeeListForm(), Path.Combine(directory, "03-员工档案管理.png"), results);
        Capture(new EmployeeEditForm("E009"), Path.Combine(directory, "04-员工档案编辑.png"), results);
        Capture(new DeptForm(), Path.Combine(directory, "05-部门管理.png"), results);
        Capture(new AttendanceForm(), Path.Combine(directory, "06-考勤管理.png"), results);
        Capture(new SalaryStdForm(), Path.Combine(directory, "07-薪资标准.png"), results);
        Capture(new PayrollCalcForm(), Path.Combine(directory, "08-工资核算.png"), results);
        Capture(new PayrollBatchForm(), Path.Combine(directory, "09-工资发放.png"), results);
        Capture(new PayslipForm(null), Path.Combine(directory, "10-工资条查询.png"), results);
        Capture(new ReportForm(), Path.Combine(directory, "11-统计报表.png"), results);
        Capture(new UserManageForm(), Path.Combine(directory, "12-账号管理.png"), results);
        Capture(new LogForm(), Path.Combine(directory, "13-操作日志.png"), results);

        foreach (var line in results) Console.WriteLine(line);
        Console.WriteLine($"截图输出目录：{directory}");
    }

    private static void ClickButton(Control parent, string text)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is Button button && button.Text.Replace(" ", "") == text)
            {
                button.PerformClick();
                return;
            }
            ClickButton(control, text);
        }
    }

    private static void Capture(Form form, string path, List<string> log)
    {
        try
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(60, 40);
            form.Show();
            Application.DoEvents();
            Thread.Sleep(420);
            Application.DoEvents();

            // 工资核算界面先执行一次核算，截图上才能看到完整的工资明细
            if (form is PayrollCalcForm)
            {
                ClickButton(form, "开始核算");
                Application.DoEvents();
                Thread.Sleep(420);
                Application.DoEvents();
            }

            var size = form.Size;
            using var bitmap = new Bitmap(Math.Max(size.Width, 100), Math.Max(size.Height, 100));
            form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            bitmap.Save(path, ImageFormat.Png);
            form.Close();
            Application.DoEvents();
            log.Add("已生成：" + Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            log.Add($"截图失败 {Path.GetFileName(path)}：{ex.Message}");
            form.Dispose();
        }
    }
}
