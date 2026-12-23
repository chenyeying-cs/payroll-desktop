using System.Data;
using SalaryMS.Models;

namespace SalaryMS.Data;

/// <summary>薪资标准（职级工资）与核算参数数据访问。</summary>
public static class SalaryStdRepository
{
    public static DataTable List()
        => DbHelper.Query("""
            SELECT level_code AS 职级代码, level_name AS 职级名称, base_wage AS 基本工资,
                   post_wage AS 岗位工资, perf_base AS 绩效基数,
                   (base_wage + post_wage) AS 固定工资合计,
                   meal_allow AS 餐补, traffic_allow AS 交通补贴
              FROM salary_std ORDER BY level_code
            """);

    public static DataRow? Get(string levelCode)
    {
        var table = DbHelper.Query("SELECT * FROM salary_std WHERE level_code = @c", DbHelper.P("@c", levelCode));
        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    public static void Save(string code, string name, decimal baseWage, decimal postWage,
        decimal perfBase, decimal meal, decimal traffic)
        => DbHelper.Execute("""
            INSERT INTO salary_std (level_code, level_name, base_wage, post_wage, perf_base, meal_allow, traffic_allow)
            VALUES (@c, @n, @b, @p, @f, @m, @t)
            ON DUPLICATE KEY UPDATE level_name = VALUES(level_name), base_wage = VALUES(base_wage),
                                    post_wage = VALUES(post_wage), perf_base = VALUES(perf_base),
                                    meal_allow = VALUES(meal_allow), traffic_allow = VALUES(traffic_allow)
            """,
            DbHelper.P("@c", code), DbHelper.P("@n", name), DbHelper.P("@b", baseWage),
            DbHelper.P("@p", postWage), DbHelper.P("@f", perfBase),
            DbHelper.P("@m", meal), DbHelper.P("@t", traffic));

    public static string CheckDelete(string code)
        => DbHelper.Scalar("SELECT COUNT(*) FROM employee WHERE job_level = @c", DbHelper.P("@c", code)) is long n && n > 0
            ? "该职级下仍有员工，不能删除。"
            : "";

    public static void Delete(string code)
        => DbHelper.Execute("DELETE FROM salary_std WHERE level_code = @c", DbHelper.P("@c", code));

    public static SalaryParams LoadParams()
    {
        var table = DbHelper.Query("SELECT param_key, param_value FROM salary_param");
        var map = table.Rows.Cast<DataRow>().ToDictionary(r => (string)r["param_key"], r => (decimal)r["param_value"]);
        return new SalaryParams
        {
            SocialRate = map.GetValueOrDefault("SOCIAL_RATE", 10.5m),
            FundDefault = map.GetValueOrDefault("FUND_DEFAULT", 7m),
            TaxThreshold = map.GetValueOrDefault("TAX_THRESHOLD", 5000m),
            OvertimeRate = map.GetValueOrDefault("OT_RATE", 1.5m),
            LateFee = map.GetValueOrDefault("LATE_FEE", 20m),
            LeaveRate = map.GetValueOrDefault("LEAVE_RATE", 0.5m),
            WorkDays = map.GetValueOrDefault("WORK_DAYS", 21.75m)
        };
    }

    public static void SaveParam(string key, decimal value)
        => DbHelper.Execute("UPDATE salary_param SET param_value = @v WHERE param_key = @k",
            DbHelper.P("@v", value), DbHelper.P("@k", key));

    public static List<string> ParamNames()
        => DbHelper.Query("SELECT param_key, param_name FROM salary_param ORDER BY param_key")
            .Rows.Cast<DataRow>().Select(r => $"{r["param_key"]}|{r["param_name"]}").ToList();

    public static DataTable TaxTable()
        => DbHelper.Query("SELECT level_no AS 级数, lower_bound AS 下限, upper_bound AS 上限, rate AS 税率, quick_deduct AS 速算扣除数 FROM tax_rate ORDER BY level_no");

    public static List<TaxBracket> LoadTaxBrackets()
        => DbHelper.Query("SELECT lower_bound, upper_bound, rate, quick_deduct FROM tax_rate ORDER BY level_no")
            .Rows.Cast<DataRow>().Select(r => new TaxBracket
            {
                Lower = (decimal)r["lower_bound"],
                Upper = (decimal)r["upper_bound"],
                Rate = (decimal)r["rate"],
                QuickDeduct = (decimal)r["quick_deduct"]
            }).ToList();
}
