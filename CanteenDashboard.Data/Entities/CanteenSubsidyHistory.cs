using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 已确认的餐补结果。月份和人员 ID 组成主键。
[Table("CANTEEN_SUBSIDY_HISTORY")]
public class CanteenSubsidyHistory : BusinessRow
{
    // 补贴归属月份，格式为 yyyy-MM，与人员 ID 共同组成主键。
    [Column("Month", TypeName = "char(7)", Order = 1)]
    public string Month { get; set; } = string.Empty;

    // 被核对人员的 ID，与月份共同组成主键。
    [Column("custId", TypeName = "bigint", Order = 2)]
    public long CustId { get; set; }

    // 确认核对时保存的人员工号。
    [Column("custNum", TypeName = "nvarchar(64)", Order = 3)]
    public string? CustNum { get; set; }

    // 确认核对时保存的人员姓名。
    [Column("custName", TypeName = "nvarchar(256)", Order = 4)]
    public string? CustName { get; set; }

    // 确认核对时保存的所属组织编号。
    [Column("orgId", TypeName = "nvarchar(64)", Order = 5)]
    public string? OrgId { get; set; }

    // 确认核对时保存的所属组织全称。
    [Column("orgFullName", TypeName = "nvarchar(1000)", Order = 6)]
    public string? OrgFullName { get; set; }

    // 确认核对时保存的人员类别编号。
    [Column("psnType", TypeName = "int", Order = 7)]
    public int? PsnType { get; set; }

    // 确认核对时保存的人员类别名称。
    [Column("psnTypeName", TypeName = "nvarchar(256)", Order = 8)]
    public string? PsnTypeName { get; set; }

    // 确认时统计的就餐天数，同一天多笔订单只计一天。
    [Column("MealDays", TypeName = "int", Order = 9)]
    public int MealDays { get; set; }

    // 确认时的请假天数，允许小数，暂无数据时为空。
    [Column("LeaveDays", TypeName = "decimal(8,2)", Order = 10)]
    public decimal? LeaveDays { get; set; }

    // 确认时采用的日补贴标准，单位为分/天。
    [Column("Rate", TypeName = "bigint", Order = 11)]
    public long? Rate { get; set; }

    // 确认时计算的应上卡金额，单位为分。
    [Column("Amount", TypeName = "bigint", Order = 12)]
    public long? Amount { get; set; }

    // 本次结果被确认并保存的时间。
    [Column("ConfirmedAt", TypeName = "datetime2(0)", Order = 13)]
    public DateTime ConfirmedAt { get; set; }
}
