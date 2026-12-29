using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 同一人员同一月份的人工值和考勤值分别保存，两种来源互不覆盖。
[Table("CANTEEN_SUBSIDY_LEAVE")]
public class CanteenSubsidyLeave : BusinessRow
{
    // 就餐月份，与人员 ID 组成主键。
    [Column("Month", TypeName = "char(7)", Order = 1)]
    public string Month { get; set; } = string.Empty;

    [Column("custId", TypeName = "bigint", Order = 2)]
    public long CustId { get; set; }

    // null 表示沿用考勤，0 表示管理者明确指定不扣减。
    [Column("ManualLeaveDays", TypeName = "decimal(8,2)", Order = 3)]
    public decimal? ManualLeaveDays { get; set; }

    // 考勤同步只更新此值，未同步时为空。
    [Column("AttendanceLeaveDays", TypeName = "decimal(8,2)", Order = 4)]
    public decimal? AttendanceLeaveDays { get; set; }
}
