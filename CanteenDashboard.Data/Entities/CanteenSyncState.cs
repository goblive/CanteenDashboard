using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 按模块记录同步状态，每个数据集只有一行。
[Table("CANTEEN_SYNC_STATE")]
public class CanteenSyncState : BusinessRow
{
    // 同步模块编号，例如 orders。每个模块对应一条进度记录。
    [Key]
    [Column("Dataset", TypeName = "nvarchar(64)", Order = 1)]
    public string Dataset { get; set; } = string.Empty;

    // 首次成功同步所覆盖的开始时间。
    [Column("CoveredFrom", TypeName = "datetime2(0)", Order = 2)]
    public DateTime? CoveredFrom { get; set; }

    // 最近一次成功同步的截止时间，供下次增量同步使用。
    [Column("Cutoff", TypeName = "datetime2(0)", Order = 3)]
    public DateTime? Cutoff { get; set; }

    // 最近一次成功入库的时间，供看板显示。
    [Column("LastSuccess", TypeName = "datetime2(0)", Order = 4)]
    public DateTime? LastSuccess { get; set; }

    // 最近一次尝试同步的时间，成功和失败都会记录。
    [Column("LastAttempt", TypeName = "datetime2(0)", Order = 5)]
    public DateTime? LastAttempt { get; set; }

    // 最近一次失败原因，模块同步成功后清空。
    [Column("LastError", TypeName = "nvarchar(2048)", Order = 6)]
    public string? LastError { get; set; }
}
