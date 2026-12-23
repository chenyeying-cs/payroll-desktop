using System.Configuration;
using System.Data;
using MySqlConnector;

namespace SalaryMS.Data;

/// <summary>数据库访问基础类：统一连接字符串、参数化查询与异常包装。</summary>
public static class DbHelper
{
    public static string ConnectionString =>
        ConfigurationManager.ConnectionStrings["SalaryMS"]?.ConnectionString
        ?? throw new InvalidOperationException("未在 App.config 中配置 SalaryMS 连接字符串。");

    public static MySqlConnection CreateConnection() => new(ConnectionString);

    public static void TestConnection()
    {
        using var conn = CreateConnection();
        conn.Open();
    }

    public static MySqlParameter P(string name, object? value)
        => new(name, value ?? DBNull.Value);

    public static DataTable Query(string sql, params MySqlParameter[] parameters)
    {
        using var conn = CreateConnection();
        using var cmd = new MySqlCommand(sql, conn);
        if (parameters.Length > 0) cmd.Parameters.AddRange(parameters);
        using var adapter = new MySqlDataAdapter(cmd);
        var table = new DataTable();
        try
        {
            adapter.Fill(table);
        }
        catch (MySqlException ex)
        {
            throw new DataAccessException("读取数据失败，请检查数据库服务是否已启动。", ex);
        }
        return table;
    }

    public static DataTable Query(string sql, Dictionary<string, object?> parameters)
    {
        var ps = parameters.Select(kv => P(kv.Key, kv.Value)).ToArray();
        return Query(sql, ps);
    }

    public static int Execute(string sql, params MySqlParameter[] parameters)
    {
        using var conn = CreateConnection();
        using var cmd = new MySqlCommand(sql, conn);
        if (parameters.Length > 0) cmd.Parameters.AddRange(parameters);
        try
        {
            conn.Open();
            return cmd.ExecuteNonQuery();
        }
        catch (MySqlException ex)
        {
            throw new DataAccessException(Translate(ex), ex);
        }
    }

    public static object? Scalar(string sql, params MySqlParameter[] parameters)
    {
        using var conn = CreateConnection();
        using var cmd = new MySqlCommand(sql, conn);
        if (parameters.Length > 0) cmd.Parameters.AddRange(parameters);
        try
        {
            conn.Open();
            var result = cmd.ExecuteScalar();
            return result is DBNull ? null : result;
        }
        catch (MySqlException ex)
        {
            throw new DataAccessException(Translate(ex), ex);
        }
    }

    public static decimal ScalarDecimal(string sql, params MySqlParameter[] parameters)
        => Scalar(sql, parameters) is decimal d ? d : 0m;

    private static string Translate(MySqlException ex) => ex.Number switch
    {
        1062 => "数据重复：该编号或身份证号已经存在，请勿重复录入。",
        1452 => "数据关联错误：引用的部门、职级或员工不存在。",
        1451 => "存在关联数据，不能直接删除，请先处理下级数据。",
        1042 => "无法连接数据库服务器，请确认 MySQL 服务已启动。",
        1045 => "数据库账号或密码错误。",
        _ => "数据库操作失败：" + ex.Message
    };
}

public sealed class DataAccessException : Exception
{
    public DataAccessException(string message, Exception? inner = null) : base(message, inner) { }
}
