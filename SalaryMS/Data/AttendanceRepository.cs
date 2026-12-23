using System.Data;
using MySqlConnector;
using SalaryMS.Models;

namespace SalaryMS.Data;

/// <summary>月度考勤数据访问。</summary>
public static class AttendanceRepository
{
    public static List<string> Months()
    {
        var table = DbHelper.Query("SELECT DISTINCT att_month FROM attendance ORDER BY att_month DESC");
        var list = table.Rows.Cast<DataRow>().Select(r => (string)r[0]).ToList();
        return list;
    }

    /// <summary>按月份加载全部在职员工考勤（未录入的员工以默认值占位）。</summary>
    public static DataTable ByMonth(string month)
        => DbHelper.Query("""
            SELECT e.emp_id AS 工号, e.emp_name AS 姓名, d.dept_name AS 部门,
                   IFNULL(a.work_days, 21.75) AS 出勤天数,
                   IFNULL(a.leave_days, 0)    AS 请假天数,
                   IFNULL(a.absent_days, 0)   AS 旷工天数,
                   IFNULL(a.overtime_hours,0) AS 加班小时,
                   IFNULL(a.late_times, 0)    AS 迟到次数,
                   IFNULL(a.perf_coef, 1.00)  AS 绩效系数,
                   CASE WHEN a.att_id IS NULL THEN '未录入' ELSE '已录入' END AS 录入状态
              FROM employee e
              JOIN dept d ON d.dept_id = e.dept_id
              LEFT JOIN attendance a ON a.emp_id = e.emp_id AND a.att_month = @m
             WHERE e.emp_status IN (1,2)
             ORDER BY e.dept_id, e.emp_id
            """, DbHelper.P("@m", month));

    public static AttendanceInfo Get(string empId, string month)
    {
        var table = DbHelper.Query("SELECT * FROM attendance WHERE emp_id = @id AND att_month = @m",
            DbHelper.P("@id", empId), DbHelper.P("@m", month));
        if (table.Rows.Count == 0)
            return new AttendanceInfo { EmpId = empId, Month = month, Exists = false };
        var r = table.Rows[0];
        return new AttendanceInfo
        {
            EmpId = empId,
            Month = month,
            WorkDays = (decimal)r["work_days"],
            LeaveDays = (decimal)r["leave_days"],
            AbsentDays = (decimal)r["absent_days"],
            OvertimeHours = (decimal)r["overtime_hours"],
            LateTimes = Convert.ToInt32(r["late_times"]),
            PerfCoef = (decimal)r["perf_coef"],
            Exists = true
        };
    }

    public static int CountByMonth(string month)
        => Convert.ToInt32(DbHelper.Scalar("SELECT COUNT(*) FROM attendance WHERE att_month = @m",
            DbHelper.P("@m", month)) ?? 0);

    /// <summary>批量保存考勤（同一员工同一月份重复保存时覆盖原记录）。</summary>
    public static int SaveBatch(string month, IEnumerable<AttendanceInfo> rows)
    {
        using var conn = DbHelper.CreateConnection();
        conn.Open();
        using var tran = conn.BeginTransaction();
        var count = 0;
        try
        {
            foreach (var row in rows)
            {
                using var cmd = new MySqlCommand("""
                    INSERT INTO attendance (emp_id, att_month, work_days, leave_days, absent_days, overtime_hours, late_times, perf_coef)
                    VALUES (@id, @m, @work, @leave, @absent, @ot, @late, @coef)
                    ON DUPLICATE KEY UPDATE work_days = VALUES(work_days), leave_days = VALUES(leave_days),
                                            absent_days = VALUES(absent_days), overtime_hours = VALUES(overtime_hours),
                                            late_times = VALUES(late_times), perf_coef = VALUES(perf_coef)
                    """, conn, tran);
                cmd.Parameters.AddWithValue("@id", row.EmpId);
                cmd.Parameters.AddWithValue("@m", month);
                cmd.Parameters.AddWithValue("@work", row.WorkDays);
                cmd.Parameters.AddWithValue("@leave", row.LeaveDays);
                cmd.Parameters.AddWithValue("@absent", row.AbsentDays);
                cmd.Parameters.AddWithValue("@ot", row.OvertimeHours);
                cmd.Parameters.AddWithValue("@late", row.LateTimes);
                cmd.Parameters.AddWithValue("@coef", row.PerfCoef);
                cmd.ExecuteNonQuery();
                count++;
            }
            tran.Commit();
        }
        catch
        {
            tran.Rollback();
            throw;
        }
        return count;
    }

    /// <summary>按标准月计薪天数生成全勤考勤（加班、请假等由用户在界面上调整）。</summary>
    public static int GenerateDefault(string month, decimal workDays)
    {
        var emps = DbHelper.Query("SELECT emp_id FROM employee WHERE emp_status IN (1,2)").Rows.Cast<DataRow>()
            .Select(r => (string)r["emp_id"]);
        return SaveBatch(month, emps.Select(id => new AttendanceInfo
        {
            EmpId = id,
            Month = month,
            WorkDays = workDays,
            PerfCoef = 1.00m,
            Exists = true
        }));
    }
}
