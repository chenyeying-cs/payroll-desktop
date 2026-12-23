using System.Data;
using MySqlConnector;
using SalaryMS.Models;

namespace SalaryMS.Data;

/// <summary>工资批次的生成、查询、发放与统计分析。</summary>
public static class PayrollRepository
{
    public const int StatusCalculated = 1;
    public const int StatusPaid = 2;

    public static DataTable Batches()
        => DbHelper.Query("""
            SELECT batch_id AS 批次号, pay_month AS 工资月份, emp_count AS 人数,
                   total_gross AS 应发合计, total_deduct AS 扣款合计, total_net AS 实发合计,
                   CASE status WHEN 2 THEN '已发放' ELSE '已核算' END AS 状态,
                   create_user AS 核算人,
                   DATE_FORMAT(create_time,'%Y-%m-%d') AS 核算日期,
                   IFNULL(DATE_FORMAT(pay_time,'%Y-%m-%d'),'—') AS 发放日期
              FROM pay_batch ORDER BY pay_month DESC
            """);

    public static PayBatchInfo? BatchOf(string month)
    {
        var table = DbHelper.Query("""
            SELECT batch_id, pay_month, emp_count, total_gross, total_deduct, total_net,
                   status, create_user, pay_time
              FROM pay_batch WHERE pay_month = @m
            """, DbHelper.P("@m", month));
        if (table.Rows.Count == 0) return null;
        var r = table.Rows[0];
        return new PayBatchInfo
        {
            BatchId = (string)r["batch_id"],
            PayMonth = (string)r["pay_month"],
            EmpCount = Convert.ToInt32(r["emp_count"]),
            TotalGross = (decimal)r["total_gross"],
            TotalDeduct = (decimal)r["total_deduct"],
            TotalNet = (decimal)r["total_net"],
            Status = Convert.ToInt32(r["status"]),
            CreateUser = r["create_user"] as string ?? "",
            PayTime = r["pay_time"] is DateTime d ? d : null
        };
    }

    public static DataTable Detail(string month)
        => DbHelper.Query("""
            SELECT e.emp_id AS 工号, e.emp_name AS 姓名, d.dept_name AS 部门, e.post AS 岗位,
                   p.base_wage AS 基本工资, p.post_wage AS 岗位工资, p.perf_wage AS 绩效工资,
                   p.overtime_wage AS 加班工资, p.allowance AS 补贴合计, p.gross_pay AS 应发合计,
                   p.social_ins AS 社保个人, p.housing_fund AS 公积金个人, p.income_tax AS 个人所得税,
                   p.att_deduct AS 考勤扣款, p.other_deduct AS 其他扣款, p.net_pay AS 实发合计
              FROM payroll p
              JOIN pay_batch b ON b.batch_id = p.batch_id
              JOIN employee e  ON e.emp_id   = p.emp_id
              JOIN dept d      ON d.dept_id  = e.dept_id
             WHERE b.pay_month = @m
             ORDER BY e.dept_id, e.emp_id
            """, DbHelper.P("@m", month));

    public static DataTable DetailByBatch(string batchId)
        => DbHelper.Query("""
            SELECT e.emp_id AS 工号, e.emp_name AS 姓名, d.dept_name AS 部门, e.post AS 岗位,
                   p.base_wage AS 基本工资, p.post_wage AS 岗位工资, p.perf_wage AS 绩效工资,
                   p.overtime_wage AS 加班工资, p.allowance AS 补贴合计, p.gross_pay AS 应发合计,
                   p.social_ins AS 社保个人, p.housing_fund AS 公积金个人, p.income_tax AS 个人所得税,
                   p.att_deduct AS 考勤扣款, p.other_deduct AS 其他扣款, p.net_pay AS 实发合计
              FROM payroll p
              JOIN employee e ON e.emp_id = p.emp_id
              JOIN dept d     ON d.dept_id = e.dept_id
             WHERE p.batch_id = @b
             ORDER BY e.dept_id, e.emp_id
            """, DbHelper.P("@b", batchId));

    /// <summary>保存某月份核算结果：旧批次未发放时可覆盖，已发放则禁止重算。</summary>
    public static string SaveBatch(string month, IList<PayrollResult> rows, string user)
    {
        var existing = BatchOf(month);
        if (existing is { Status: StatusPaid })
            throw new InvalidOperationException($"该月份（{month}）工资已发放，不能重新核算。");

        var batchId = "PB" + month.Replace("-", "");
        var totalGross = rows.Sum(r => r.GrossPay);
        var totalDeduct = rows.Sum(r => r.TotalDeduct);
        var totalNet = rows.Sum(r => r.NetPay);

        using var conn = DbHelper.CreateConnection();
        conn.Open();
        using var tran = conn.BeginTransaction();
        try
        {
            if (existing != null)
            {
                using var del = new MySqlCommand("DELETE FROM payroll WHERE batch_id = @b", conn, tran);
                del.Parameters.AddWithValue("@b", existing.BatchId);
                del.ExecuteNonQuery();
                using var delBatch = new MySqlCommand("DELETE FROM pay_batch WHERE batch_id = @b", conn, tran);
                delBatch.Parameters.AddWithValue("@b", existing.BatchId);
                delBatch.ExecuteNonQuery();
            }

            using (var cmd = new MySqlCommand("""
                INSERT INTO pay_batch (batch_id, pay_month, emp_count, total_gross, total_deduct, total_net, status, create_user, create_time)
                VALUES (@id, @m, @c, @g, @d, @n, 1, @u, NOW())
                """, conn, tran))
            {
                cmd.Parameters.AddWithValue("@id", batchId);
                cmd.Parameters.AddWithValue("@m", month);
                cmd.Parameters.AddWithValue("@c", rows.Count);
                cmd.Parameters.AddWithValue("@g", totalGross);
                cmd.Parameters.AddWithValue("@d", totalDeduct);
                cmd.Parameters.AddWithValue("@n", totalNet);
                cmd.Parameters.AddWithValue("@u", user);
                cmd.ExecuteNonQuery();
            }

            foreach (var r in rows)
            {
                using var cmd = new MySqlCommand("""
                    INSERT INTO payroll (batch_id, emp_id, base_wage, post_wage, perf_wage, overtime_wage, allowance,
                                         gross_pay, social_ins, housing_fund, income_tax, att_deduct, other_deduct, net_pay, calc_time)
                    VALUES (@b, @e, @bw, @pw, @fw, @ow, @al, @g, @si, @hf, @tax, @ad, @od, @net, NOW())
                    """, conn, tran);
                cmd.Parameters.AddWithValue("@b", batchId);
                cmd.Parameters.AddWithValue("@e", r.EmpId);
                cmd.Parameters.AddWithValue("@bw", r.BaseWage);
                cmd.Parameters.AddWithValue("@pw", r.PostWage);
                cmd.Parameters.AddWithValue("@fw", r.PerfWage);
                cmd.Parameters.AddWithValue("@ow", r.OvertimeWage);
                cmd.Parameters.AddWithValue("@al", r.Allowance);
                cmd.Parameters.AddWithValue("@g", r.GrossPay);
                cmd.Parameters.AddWithValue("@si", r.SocialIns);
                cmd.Parameters.AddWithValue("@hf", r.HousingFund);
                cmd.Parameters.AddWithValue("@tax", r.IncomeTax);
                cmd.Parameters.AddWithValue("@ad", r.AttDeduct);
                cmd.Parameters.AddWithValue("@od", r.OtherDeduct);
                cmd.Parameters.AddWithValue("@net", r.NetPay);
                cmd.ExecuteNonQuery();
            }
            tran.Commit();
        }
        catch
        {
            tran.Rollback();
            throw;
        }
        return batchId;
    }

    public static void MarkPaid(string batchId, string user)
    {
        DbHelper.Execute("""
            UPDATE pay_batch SET status = 2, pay_time = NOW()
             WHERE batch_id = @b AND status = 1
            """, DbHelper.P("@b", batchId));
        LogRepository.Add(user, "工资发放", $"发放工资批次 {batchId}");
    }

    public static void DeleteBatch(string month, string user)
    {
        var existing = BatchOf(month);
        if (existing == null) return;
        if (existing.Status == StatusPaid)
            throw new InvalidOperationException("已发放的批次不能删除。");
        DbHelper.Execute("DELETE FROM payroll WHERE batch_id = @b", DbHelper.P("@b", existing.BatchId));
        DbHelper.Execute("DELETE FROM pay_batch WHERE batch_id = @b", DbHelper.P("@b", existing.BatchId));
        LogRepository.Add(user, "删除批次", $"删除 {month} 工资核算批次");
    }

    public static List<string> MonthsOfEmployee(string empId)
        => DbHelper.Query("""
            SELECT b.pay_month FROM payroll p JOIN pay_batch b ON b.batch_id = p.batch_id
             WHERE p.emp_id = @e ORDER BY b.pay_month DESC
            """, DbHelper.P("@e", empId)).Rows.Cast<DataRow>().Select(r => (string)r[0]).ToList();

    public static DataTable Payslip(string empId, string month)
        => DbHelper.Query("""
            SELECT e.emp_id AS 工号, e.emp_name AS 姓名, d.dept_name AS 部门, e.post AS 岗位,
                   b.pay_month AS 工资月份, b.status AS 批次状态,
                   p.base_wage AS 基本工资, p.post_wage AS 岗位工资, p.perf_wage AS 绩效工资,
                   p.overtime_wage AS 加班工资, p.allowance AS 补贴合计, p.gross_pay AS 应发合计,
                   p.social_ins AS 社保个人, p.housing_fund AS 公积金个人, p.income_tax AS 个人所得税,
                   p.att_deduct AS 考勤扣款, p.other_deduct AS 其他扣款, p.net_pay AS 实发合计
              FROM payroll p
              JOIN pay_batch b ON b.batch_id = p.batch_id
              JOIN employee e  ON e.emp_id = p.emp_id
              JOIN dept d      ON d.dept_id = e.dept_id
             WHERE p.emp_id = @e AND b.pay_month = @m
            """, DbHelper.P("@e", empId), DbHelper.P("@m", month));

    public static DataTable DeptSummary(string month)
        => DbHelper.Query("""
            SELECT d.dept_name AS 部门, COUNT(*) AS 人数,
                   SUM(p.gross_pay) AS 应发合计,
                   SUM(p.social_ins + p.housing_fund) AS 社保公积金,
                   SUM(p.income_tax) AS 个人所得税,
                   SUM(p.att_deduct) AS 考勤扣款,
                   SUM(p.net_pay) AS 实发合计,
                   ROUND(AVG(p.net_pay), 2) AS 人均实发
              FROM payroll p
              JOIN pay_batch b ON b.batch_id = p.batch_id
              JOIN employee e  ON e.emp_id = p.emp_id
              JOIN dept d      ON d.dept_id = e.dept_id
             WHERE b.pay_month = @m
             GROUP BY d.dept_id, d.dept_name
             ORDER BY d.dept_id
            """, DbHelper.P("@m", month));

    public static DataTable Trend(int limit = 12)
        => DbHelper.Query($"""
            SELECT pay_month, emp_count, total_gross, total_net
              FROM pay_batch ORDER BY pay_month DESC LIMIT {limit}
            """);
}

