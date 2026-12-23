using System.Data;
using SalaryMS.Models;

namespace SalaryMS.Data;

/// <summary>部门组织架构数据访问。</summary>
public static class DeptRepository
{
    public static DataTable List()
        => DbHelper.Query("""
            SELECT d.dept_id   AS 部门编号,
                   d.dept_name AS 部门名称,
                   IFNULL(d.dept_head,'—') AS 负责人,
                   IFNULL((SELECT e.emp_name FROM employee e WHERE e.emp_id = d.dept_head),'—') AS 负责人姓名,
                   IFNULL(d.parent_dept_id,'—') AS 上级部门,
                   IFNULL((SELECT p.dept_name FROM dept p WHERE p.dept_id = d.parent_dept_id),'—') AS 上级部门名称,
                   (SELECT COUNT(*) FROM employee x WHERE x.dept_id = d.dept_id) AS 员工人数
              FROM dept d
             ORDER BY d.dept_id
            """);

    public static DataTable ComboList()
        => DbHelper.Query("SELECT dept_id, dept_name FROM dept ORDER BY dept_id");

    public static DataRow? Get(string deptId)
    {
        var table = DbHelper.Query("SELECT * FROM dept WHERE dept_id = @id", DbHelper.P("@id", deptId));
        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    public static string NextId()
    {
        var max = DbHelper.Scalar("SELECT MAX(dept_id) FROM dept") as string;
        if (string.IsNullOrEmpty(max)) return "D001";
        var number = int.TryParse(max[1..], out var n) ? n + 1 : 1;
        return "D" + number.ToString("000");
    }

    public static void Insert(string deptId, string name, string? head, string? parent)
        => DbHelper.Execute("""
            INSERT INTO dept (dept_id, dept_name, dept_head, parent_dept_id)
            VALUES (@id, @name, @head, @parent)
            """,
            DbHelper.P("@id", deptId), DbHelper.P("@name", name),
            DbHelper.P("@head", string.IsNullOrEmpty(head) ? null : head),
            DbHelper.P("@parent", string.IsNullOrEmpty(parent) ? null : parent));

    public static void Update(string deptId, string name, string? head, string? parent)
        => DbHelper.Execute("""
            UPDATE dept SET dept_name = @name, dept_head = @head, parent_dept_id = @parent
             WHERE dept_id = @id
            """,
            DbHelper.P("@id", deptId), DbHelper.P("@name", name),
            DbHelper.P("@head", string.IsNullOrEmpty(head) ? null : head),
            DbHelper.P("@parent", string.IsNullOrEmpty(parent) ? null : parent));

    public static string CheckDelete(string deptId)
    {
        if (DbHelper.Scalar("SELECT COUNT(*) FROM employee WHERE dept_id = @id", DbHelper.P("@id", deptId)) is long e && e > 0)
            return "该部门下仍有员工，请先将员工调整到其他部门再删除。";
        if (DbHelper.Scalar("SELECT COUNT(*) FROM dept WHERE parent_dept_id = @id", DbHelper.P("@id", deptId)) is long c && c > 0)
            return "该部门下仍有下级部门，请先删除或调整下级部门。";
        return "";
    }

    public static void Delete(string deptId)
        => DbHelper.Execute("DELETE FROM dept WHERE dept_id = @id", DbHelper.P("@id", deptId));

    public static string? NameOf(string deptId)
        => DbHelper.Scalar("SELECT dept_name FROM dept WHERE dept_id = @id", DbHelper.P("@id", deptId)) as string;
}
