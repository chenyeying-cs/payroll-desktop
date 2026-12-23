using SalaryMS.Data;
using SalaryMS.Models;

namespace SalaryMS.Services;

/// <summary>
/// 工资核算业务核心：按“应发－社保公积金－个税－考勤扣款”顺序计算每一名员工的月度工资。
/// 计算公式与参数全部来自 salary_std / salary_param / tax_rate，便于业务人员自行调整。
/// </summary>
public static class PayrollService
{
    public static SalaryParams Params { get; private set; } = new();

    public static TaggedResults Calculate(string month)
    {
        Params = SalaryStdRepository.LoadParams();
        var brackets = SalaryStdRepository.LoadTaxBrackets();
        var employees = EmployeeRepository.ListForPayroll();
        var rows = new List<PayrollResult>();
        var warnings = new List<string>();

        foreach (var emp in employees)
        {
            var att = AttendanceRepository.Get(emp.EmpId, month);
            if (!att.Exists) warnings.Add($"{emp.EmpId} {emp.EmpName} 未录入 {month} 考勤，按全勤默认值计算");

            rows.Add(CalculateOne(emp, att, brackets));
        }
        return new TaggedResults(rows, warnings);
    }

    public static PayrollResult CalculateOne(EmployeeInfo emp, AttendanceInfo att, IEnumerable<TaxBracket> brackets)
    {
        var p = Params;
        var baseWage = emp.BaseWage;
        var postWage = emp.PostWage;
        var perfWage = Round(emp.PerfBase * (att.Exists ? att.PerfCoef : 1.0m));
        var allowance = emp.MealAllow + emp.TrafficAllow;

        var dailyWage = (baseWage + postWage) / (p.WorkDays <= 0 ? 21.75m : p.WorkDays);
        var hourlyWage = dailyWage / 8m;
        var overtimeWage = Round(hourlyWage * p.OvertimeRate * att.OvertimeHours);

        var gross = Round(baseWage + postWage + perfWage + overtimeWage + allowance);

        var socialIns = Round(emp.SocialBase * p.SocialRate / 100m);
        var housingFund = Round(emp.SocialBase * emp.FundRate / 100m);

        var taxable = gross - socialIns - housingFund - p.TaxThreshold - emp.SpecialDeduct;
        if (taxable < 0) taxable = 0;
        var tax = CalcTax(taxable, brackets);

        var attDeduct = Round(att.AbsentDays * dailyWage
                              + att.LeaveDays * dailyWage * p.LeaveRate
                              + att.LateTimes * p.LateFee);

        var net = Round(gross - socialIns - housingFund - tax - attDeduct);

        return new PayrollResult
        {
            EmpId = emp.EmpId,
            EmpName = emp.EmpName,
            DeptName = emp.DeptName,
            Post = emp.Post,
            BaseWage = baseWage,
            PostWage = postWage,
            PerfWage = perfWage,
            OvertimeWage = overtimeWage,
            Allowance = allowance,
            GrossPay = gross,
            SocialIns = socialIns,
            HousingFund = housingFund,
            IncomeTax = tax,
            AttDeduct = attDeduct,
            OtherDeduct = 0m,
            NetPay = net
        };
    }

    /// <summary>按七级超额累进税率计算应纳税额。</summary>
    public static decimal CalcTax(decimal taxable, IEnumerable<TaxBracket> brackets)
    {
        if (taxable <= 0) return 0;
        foreach (var b in brackets)
        {
            if (taxable > b.Lower && taxable <= b.Upper)
                return Round(taxable * b.Rate / 100m - b.QuickDeduct);
        }
        return 0;
    }

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

public sealed record TaggedResults(List<PayrollResult> Rows, List<string> Warnings);
