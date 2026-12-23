using System.Data;
using System.Text;
using SalaryMS.Data;

namespace SalaryMS.Services;

/// <summary>数据备份与导出：整库 SQL 备份、报表 CSV、银行代发文件。</summary>
public static class BackupService
{
    private static readonly (string Table, string[] Columns)[] Tables =
    {
        ("dept", new[] { "dept_id", "dept_name", "dept_head", "parent_dept_id" }),
        ("salary_std", new[] { "level_code", "level_name", "base_wage", "post_wage", "perf_base", "meal_allow", "traffic_allow" }),
        ("employee", new[] { "emp_id", "emp_name", "gender", "birth", "idcard", "phone", "dept_id", "post", "job_level", "entry_date", "bank_name", "bank_account", "social_base", "fund_rate", "special_deduct", "emp_status" }),
        ("attendance", new[] { "att_id", "emp_id", "att_month", "work_days", "leave_days", "absent_days", "overtime_hours", "late_times", "perf_coef" }),
        ("salary_param", new[] { "param_key", "param_name", "param_value", "remark" }),
        ("tax_rate", new[] { "level_no", "lower_bound", "upper_bound", "rate", "quick_deduct" }),
        ("pay_batch", new[] { "batch_id", "pay_month", "emp_count", "total_gross", "total_deduct", "total_net", "status", "create_user", "create_time", "pay_time" }),
        ("payroll", new[] { "pay_id", "batch_id", "emp_id", "base_wage", "post_wage", "perf_wage", "overtime_wage", "allowance", "gross_pay", "social_ins", "housing_fund", "income_tax", "att_deduct", "other_deduct", "net_pay", "calc_time" }),
        ("sys_user", new[] { "user_name", "user_pwd", "user_type", "emp_id", "status" }),
        ("op_log", new[] { "log_id", "user_name", "action", "detail", "log_time" })
    };

    /// <summary>导出 salary_ms 全部业务数据为可直接执行的 SQL 脚本。</summary>
    public static int ExportDatabase(string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- 工资管理信息系统 数据备份");
        sb.AppendLine($"-- 生成时间：{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("SET NAMES utf8mb4;");
        sb.AppendLine("USE salary_ms;");
        sb.AppendLine();

        var total = 0;
        foreach (var (table, columns) in Tables)
        {
            var data = DbHelper.Query($"SELECT {string.Join(", ", columns)} FROM {table}");
            sb.AppendLine($"-- ---------- {table}（{data.Rows.Count} 行） ----------");
            foreach (DataRow row in data.Rows)
            {
                var values = columns.Select(c => Literal(row[c])).ToArray();
                sb.AppendLine($"INSERT INTO {table} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)});");
            }
            sb.AppendLine();
            total += data.Rows.Count;
        }
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        return total;
    }

    private static string Literal(object? value)
    {
        return value switch
        {
            null or DBNull => "NULL",
            DateTime dt => $"'{dt:yyyy-MM-dd HH:mm:ss}'",
            decimal d => d.ToString("0.00"),
            int or long or short or byte => value.ToString()!,
            _ => $"'{value.ToString()!.Replace("'", "''")}'"
        };
    }

    public static void ExportCsv(DataTable table, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", table.Columns.Cast<DataColumn>().Select(c => $"\"{c.ColumnName}\"")));
        foreach (DataRow row in table.Rows)
        {
            sb.AppendLine(string.Join(",", table.Columns.Cast<DataColumn>()
                .Select(c => $"\"{Convert.ToString(row[c])?.Replace("\"", "\"\"")}\"")));
        }
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
    }

    /// <summary>生成银行代发文本：序号|工资卡号|姓名|实发金额。</summary>
    public static int ExportBankFile(string month, string filePath)
    {
        var data = DbHelper.Query("""
            SELECT e.emp_id, e.emp_name, IFNULL(e.bank_account,''), p.net_pay
              FROM payroll p
              JOIN pay_batch b ON b.batch_id = p.batch_id
              JOIN employee e  ON e.emp_id = p.emp_id
             WHERE b.pay_month = @m AND p.net_pay > 0
             ORDER BY e.emp_id
            """, DbHelper.P("@m", month));

        var sb = new StringBuilder();
        var index = 1;
        foreach (DataRow row in data.Rows)
        {
            sb.AppendLine($"{index}|{row["bank_account"]}|{row["emp_name"]}|{Convert.ToDecimal(row["net_pay"]):0.00}");
            index++;
        }
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        return data.Rows.Count;
    }
}
