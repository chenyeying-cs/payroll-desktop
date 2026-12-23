using System.Data;
using MySqlConnector;
using SalaryMS.Models;

namespace SalaryMS.Data;

/// <summary>员工档案数据访问：多条件检索、增删改、按工号取核算档案。</summary>
public static class EmployeeRepository
{
    public static DataTable Search(string? keyword, string? deptId, int status)
    {
        var sql = """
            SELECT e.emp_id            AS 工号,
                   e.emp_name          AS 姓名,
                   e.gender            AS 性别,
                   e.dept_id           AS 部门编号,
                   d.dept_name         AS 部门,
                   e.post              AS 岗位,
                   e.job_level         AS 职级,
                   s.level_name        AS 职级名称,
                   DATE_FORMAT(e.entry_date,'%Y-%m-%d') AS 入职日期,
                   e.phone             AS 手机号,
                   e.social_base       AS 社保基数,
                   e.special_deduct    AS 专项附加扣除,
                   e.emp_status        AS 状态码,
                   CASE e.emp_status WHEN 1 THEN '在职' WHEN 2 THEN '试用'
                                     WHEN 3 THEN '离职' WHEN 4 THEN '退休' ELSE '未知' END AS 状态
              FROM employee e
              JOIN dept d       ON d.dept_id    = e.dept_id
              JOIN salary_std s ON s.level_code = e.job_level
             WHERE 1 = 1
            """;
        var ps = new List<MySqlParameter>();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sql += " AND (e.emp_id LIKE @kw OR e.emp_name LIKE @kw OR e.idcard LIKE @kw)";
            ps.Add(DbHelper.P("@kw", "%" + keyword.Trim() + "%"));
        }
        if (!string.IsNullOrEmpty(deptId))
        {
            sql += " AND e.dept_id = @dept";
            ps.Add(DbHelper.P("@dept", deptId));
        }
        if (status > 0)
        {
            sql += " AND e.emp_status = @status";
            ps.Add(DbHelper.P("@status", status));
        }
        sql += " ORDER BY e.emp_id";
        return DbHelper.Query(sql, ps.ToArray());
    }

    public static DataTable AllBrief()
        => DbHelper.Query("SELECT emp_id AS 工号, emp_name AS 姓名, dept_id FROM employee ORDER BY emp_id");

    public static EmployeeInfo? GetForPayroll(string empId)
    {
        var table = DbHelper.Query("""
            SELECT e.emp_id, e.emp_name, e.dept_id, d.dept_name, e.post, e.job_level, s.level_name,
                   s.base_wage, s.post_wage, s.perf_base, s.meal_allow, s.traffic_allow,
                   e.social_base, e.fund_rate, e.special_deduct, e.emp_status, e.entry_date
              FROM employee e
              JOIN dept d       ON d.dept_id    = e.dept_id
              JOIN salary_std s ON s.level_code = e.job_level
             WHERE e.emp_id = @id
            """, DbHelper.P("@id", empId));
        if (table.Rows.Count == 0) return null;
        var r = table.Rows[0];
        return new EmployeeInfo
        {
            EmpId = (string)r["emp_id"],
            EmpName = (string)r["emp_name"],
            DeptId = (string)r["dept_id"],
            DeptName = (string)r["dept_name"],
            Post = r["post"] as string ?? "",
            JobLevel = (string)r["job_level"],
            LevelName = (string)r["level_name"],
            BaseWage = (decimal)r["base_wage"],
            PostWage = (decimal)r["post_wage"],
            PerfBase = (decimal)r["perf_base"],
            MealAllow = (decimal)r["meal_allow"],
            TrafficAllow = (decimal)r["traffic_allow"],
            SocialBase = (decimal)r["social_base"],
            FundRate = (decimal)r["fund_rate"],
            SpecialDeduct = (decimal)r["special_deduct"],
            Status = Convert.ToInt32(r["emp_status"]),
            EntryDate = (DateTime)r["entry_date"]
        };
    }

    public static List<EmployeeInfo> ListForPayroll()
    {
        var table = DbHelper.Query("""
            SELECT e.emp_id, e.emp_name, e.dept_id, d.dept_name, e.post, e.job_level, s.level_name,
                   s.base_wage, s.post_wage, s.perf_base, s.meal_allow, s.traffic_allow,
                   e.social_base, e.fund_rate, e.special_deduct, e.emp_status, e.entry_date
              FROM employee e
              JOIN dept d       ON d.dept_id    = e.dept_id
              JOIN salary_std s ON s.level_code = e.job_level
             WHERE e.emp_status IN (1, 2)
             ORDER BY e.dept_id, e.emp_id
            """);
        return table.Rows.Cast<DataRow>().Select(r => new EmployeeInfo
        {
            EmpId = (string)r["emp_id"],
            EmpName = (string)r["emp_name"],
            DeptId = (string)r["dept_id"],
            DeptName = (string)r["dept_name"],
            Post = r["post"] as string ?? "",
            JobLevel = (string)r["job_level"],
            LevelName = (string)r["level_name"],
            BaseWage = (decimal)r["base_wage"],
            PostWage = (decimal)r["post_wage"],
            PerfBase = (decimal)r["perf_base"],
            MealAllow = (decimal)r["meal_allow"],
            TrafficAllow = (decimal)r["traffic_allow"],
            SocialBase = (decimal)r["social_base"],
            FundRate = (decimal)r["fund_rate"],
            SpecialDeduct = (decimal)r["special_deduct"],
            Status = Convert.ToInt32(r["emp_status"]),
            EntryDate = (DateTime)r["entry_date"]
        }).ToList();
    }

    public static DataRow? GetRow(string empId)
    {
        var table = DbHelper.Query("SELECT * FROM employee WHERE emp_id = @id", DbHelper.P("@id", empId));
        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    public static string NextId()
    {
        var max = DbHelper.Scalar("SELECT MAX(emp_id) FROM employee") as string;
        if (string.IsNullOrEmpty(max)) return "E001";
        var number = int.TryParse(max[1..], out var n) ? n + 1 : 1;
        return "E" + number.ToString("000");
    }

    public static void Insert(Dictionary<string, object?> data)
    {
        DbHelper.Execute("""
            INSERT INTO employee
              (emp_id, emp_name, gender, birth, idcard, phone, dept_id, post, job_level,
               entry_date, bank_name, bank_account, social_base, fund_rate, special_deduct, emp_status)
            VALUES
              (@emp_id, @emp_name, @gender, @birth, @idcard, @phone, @dept_id, @post, @job_level,
               @entry_date, @bank_name, @bank_account, @social_base, @fund_rate, @special_deduct, @emp_status)
            """, data.Select(kv => DbHelper.P("@" + kv.Key, kv.Value)).ToArray());
    }

    public static void Update(Dictionary<string, object?> data)
    {
        DbHelper.Execute("""
            UPDATE employee SET
              emp_name = @emp_name, gender = @gender, birth = @birth, idcard = @idcard,
              phone = @phone, dept_id = @dept_id, post = @post, job_level = @job_level,
              entry_date = @entry_date, bank_name = @bank_name, bank_account = @bank_account,
              social_base = @social_base, fund_rate = @fund_rate, special_deduct = @special_deduct,
              emp_status = @emp_status
            WHERE emp_id = @emp_id
            """, data.Select(kv => DbHelper.P("@" + kv.Key, kv.Value)).ToArray());
    }

    public static string CheckDelete(string empId)
    {
        if (DbHelper.Scalar("SELECT COUNT(*) FROM payroll WHERE emp_id = @id", DbHelper.P("@id", empId)) is long p && p > 0)
            return "该员工已存在工资单记录，为保证历史数据完整性不允许删除，可将状态改为“离职”。";
        if (DbHelper.Scalar("SELECT COUNT(*) FROM sys_user WHERE emp_id = @id", DbHelper.P("@id", empId)) is long u && u > 0)
            return "该员工已绑定登录账号，请先在“账号管理”中解除绑定。";
        return "";
    }

    public static void Delete(string empId)
    {
        using var conn = DbHelper.CreateConnection();
        conn.Open();
        using var tran = conn.BeginTransaction();
        try
        {
            using (var cmd = new MySqlCommand("DELETE FROM attendance WHERE emp_id = @id", conn, tran))
            {
                cmd.Parameters.AddWithValue("@id", empId);
                cmd.ExecuteNonQuery();
            }
            using (var cmd = new MySqlCommand("DELETE FROM employee WHERE emp_id = @id", conn, tran))
            {
                cmd.Parameters.AddWithValue("@id", empId);
                cmd.ExecuteNonQuery();
            }
            tran.Commit();
        }
        catch
        {
            tran.Rollback();
            throw;
        }
    }

    public static int CountActive()
        => Convert.ToInt32(DbHelper.Scalar("SELECT COUNT(*) FROM employee WHERE emp_status IN (1,2)") ?? 0);

    public static DataTable DeptDistribution()
        => DbHelper.Query("""
            SELECT d.dept_name AS 部门, COUNT(e.emp_id) AS 人数
              FROM dept d LEFT JOIN employee e ON e.dept_id = d.dept_id AND e.emp_status IN (1,2)
             GROUP BY d.dept_id, d.dept_name ORDER BY d.dept_id
            """);
}
