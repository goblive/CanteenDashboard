using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 按人员类别保存一份当前餐补标准，适用于尚待确认的月份。
[Table("CANTEEN_SUBSIDY_RATE")]
public class CanteenSubsidyRate : BusinessRow
{
    // 人员类别编号，作为日补贴标准的主键。
    [Key]
    [Column("psnType", TypeName = "nvarchar(64)", Order = 1)]
    public string PsnType { get; set; } = string.Empty;

    // 这个人员类别当前的日补贴标准，单位为分/天。
    [Column("Rate", TypeName = "bigint", Order = 2)]
    public long Rate { get; set; }
}
