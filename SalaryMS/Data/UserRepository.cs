using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace SalaryMS.Data;

/// <summary>系统账号与登录校验。密码以 SHA-256 摘要存储，不保存明文。</summary>
public static class UserRepository
{
    public static string Hash(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static UserSession? Login(string userName, string password)
    {
        var table = DbHelper.Query("""
            SELECT u.user_name, u.user_type, u.emp_id, u.status, e.emp_name
              FROM sys_user u LEFT JOIN employee e ON e.emp_id = u.emp_id
             WHERE u.user_name = @u AND u.user_pwd = @p
            """, DbHelper.P("@u", userName.Trim()), DbHelper.P("@p", Hash(password.Trim())));
        if (table.Rows.Count == 0) return null;
        var r = table.Rows[0];
        if (Convert.ToInt32(r["status"]) == 0) return null;
        return new UserSession
        {
            UserName = (string)r["user_name"],
            UserType = Convert.ToInt32(r["user_type"]),
            EmpId = r["emp_id"] as string,
            RealName = r["emp_name"] as string ?? ""
        };
    }

    public static DataTable List()
        => DbHelper.Query("""
            SELECT u.user_name AS 登录账号, u.user_type AS 类型码,
                   CASE u.user_type WHEN 1 THEN '系统管理员' WHEN 2 THEN '薪酬专员' ELSE '普通员工' END AS 账号类型,
                   IFNULL(u.emp_id,'—') AS 绑定工号, IFNULL(e.emp_name,'—') AS 姓名,
                   CASE u.status WHEN 1 THEN '启用' ELSE '停用' END AS 状态
              FROM sys_user u LEFT JOIN employee e ON e.emp_id = u.emp_id
             ORDER BY u.user_type, u.user_name
            """);

    public static void Create(string userName, string password, int userType, string? empId)
        => DbHelper.Execute("""
            INSERT INTO sys_user (user_name, user_pwd, user_type, emp_id, status)
            VALUES (@u, @p, @t, @e, 1)
            """, DbHelper.P("@u", userName.Trim()), DbHelper.P("@p", Hash(password)),
            DbHelper.P("@t", userType), DbHelper.P("@e", string.IsNullOrEmpty(empId) ? null : empId));

    public static void UpdateType(string userName, int userType, string? empId)
        => DbHelper.Execute("UPDATE sys_user SET user_type = @t, emp_id = @e WHERE user_name = @u",
            DbHelper.P("@u", userName), DbHelper.P("@t", userType),
            DbHelper.P("@e", string.IsNullOrEmpty(empId) ? null : empId));

    public static void ResetPassword(string userName, string newPassword)
        => DbHelper.Execute("UPDATE sys_user SET user_pwd = @p WHERE user_name = @u",
            DbHelper.P("@u", userName), DbHelper.P("@p", Hash(newPassword)));

    public static void SetStatus(string userName, int status)
        => DbHelper.Execute("UPDATE sys_user SET status = @s WHERE user_name = @u",
            DbHelper.P("@u", userName), DbHelper.P("@s", status));

    public static void Delete(string userName)
        => DbHelper.Execute("DELETE FROM sys_user WHERE user_name = @u", DbHelper.P("@u", userName));

    public static bool Exists(string userName)
        => DbHelper.Scalar("SELECT COUNT(*) FROM sys_user WHERE user_name = @u", DbHelper.P("@u", userName)) is long n && n > 0;
}

/// <summary>关键操作日志。</summary>
public static class LogRepository
{
    public static void Add(string user, string action, string detail)
        => DbHelper.Execute("INSERT INTO op_log (user_name, action, detail, log_time) VALUES (@u, @a, @d, NOW())",
            DbHelper.P("@u", user), DbHelper.P("@a", action), DbHelper.P("@d", detail));

    public static DataTable List(int limit = 200)
        => DbHelper.Query($"""
            SELECT log_id AS 序号, user_name AS 操作人, action AS 操作类型, detail AS 操作内容,
                   DATE_FORMAT(log_time,'%Y-%m-%d %H:%i') AS 操作时间
              FROM op_log ORDER BY log_id DESC LIMIT {limit}
            """);
}

