namespace SalaryMS;

/// <summary>登录会话信息，保存当前操作员的身份与权限。</summary>
public sealed class UserSession
{
    public string UserName { get; init; } = "";
    public string RealName { get; init; } = "";
    public int UserType { get; init; }          // 1管理员 2薪酬专员 3普通员工
    public string? EmpId { get; init; }

    public bool IsAdmin => UserType == 1;
    public bool IsHr => UserType == 2;
    public bool IsStaff => UserType == 3;
    public bool CanManage => IsAdmin || IsHr;

    public string RoleName => UserType switch
    {
        1 => "系统管理员",
        2 => "薪酬专员",
        _ => "普通员工"
    };
}

public static class Session
{
    public static UserSession? CurrentUser { get; set; }

    public static UserSession Require()
        => CurrentUser ?? throw new InvalidOperationException("尚未登录，无法执行该操作。");
}
