namespace SalaryMS.Models;

/// <summary>参与工资核算的员工档案（含职级薪资标准）。</summary>
public sealed class EmployeeInfo
{
    public string EmpId { get; set; } = "";
    public string EmpName { get; set; } = "";
    public string DeptId { get; set; } = "";
    public string DeptName { get; set; } = "";
    public string Post { get; set; } = "";
    public string JobLevel { get; set; } = "";
    public string LevelName { get; set; } = "";
    public decimal BaseWage { get; set; }
    public decimal PostWage { get; set; }
    public decimal PerfBase { get; set; }
    public decimal MealAllow { get; set; }
    public decimal TrafficAllow { get; set; }
    public decimal SocialBase { get; set; }
    public decimal FundRate { get; set; }
    public decimal SpecialDeduct { get; set; }
    public int Status { get; set; }
    public DateTime EntryDate { get; set; }
}

/// <summary>月度考勤数据。</summary>
public sealed class AttendanceInfo
{
    public string EmpId { get; set; } = "";
    public string Month { get; set; } = "";
    public decimal WorkDays { get; set; } = 21.75m;
    public decimal LeaveDays { get; set; }
    public decimal AbsentDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public int LateTimes { get; set; }
    public decimal PerfCoef { get; set; } = 1.00m;
    public bool Exists { get; set; }
}

/// <summary>工资核算参数。</summary>
public sealed class SalaryParams
{
    public decimal SocialRate { get; set; } = 10.5m;
    public decimal FundDefault { get; set; } = 7m;
    public decimal TaxThreshold { get; set; } = 5000m;
    public decimal OvertimeRate { get; set; } = 1.5m;
    public decimal LateFee { get; set; } = 20m;
    public decimal LeaveRate { get; set; } = 0.5m;
    public decimal WorkDays { get; set; } = 21.75m;
}

/// <summary>一条工资单计算结果。</summary>
public sealed class PayrollResult
{
    public string EmpId { get; set; } = "";
    public string EmpName { get; set; } = "";
    public string DeptName { get; set; } = "";
    public string Post { get; set; } = "";
    public decimal BaseWage { get; set; }
    public decimal PostWage { get; set; }
    public decimal PerfWage { get; set; }
    public decimal OvertimeWage { get; set; }
    public decimal Allowance { get; set; }
    public decimal GrossPay { get; set; }
    public decimal SocialIns { get; set; }
    public decimal HousingFund { get; set; }
    public decimal IncomeTax { get; set; }
    public decimal AttDeduct { get; set; }
    public decimal OtherDeduct { get; set; }
    public decimal NetPay { get; set; }
    public decimal TotalDeduct => SocialIns + HousingFund + IncomeTax + AttDeduct + OtherDeduct;
}

/// <summary>个税税率表行。</summary>
public sealed class TaxBracket
{
    public decimal Lower { get; set; }
    public decimal Upper { get; set; }
    public decimal Rate { get; set; }
    public decimal QuickDeduct { get; set; }
}

/// <summary>发放批次汇总。</summary>
public sealed class PayBatchInfo
{
    public string BatchId { get; set; } = "";
    public string PayMonth { get; set; } = "";
    public int EmpCount { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalDeduct { get; set; }
    public decimal TotalNet { get; set; }
    public int Status { get; set; }
    public string StatusText => Status == 2 ? "已发放" : "已核算";
    public DateTime? PayTime { get; set; }
    public string CreateUser { get; set; } = "";
}
