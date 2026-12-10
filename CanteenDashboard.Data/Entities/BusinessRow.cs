using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 所有业务表通用的审计字段。Order 从 100 起，建表时这些列排在业务字段之后。
public abstract class BusinessRow
{
    // 记录补充说明。
    [Column("Remark", TypeName = "nvarchar(1000)", Order = 100)]
    public string? Remark { get; set; }

    // 记录录入人或同步程序的标识。
    [Column("InputStaId", TypeName = "nvarchar(64)", Order = 101)]
    public string InputStaId { get; set; } = "open-sync";

    // 记录录入人或同步程序的名称。
    [Column("InputStaName", TypeName = "nvarchar(128)", Order = 102)]
    public string InputStaName { get; set; } = "Open 同步服务";

    // 记录录入人所在部门的 ID。
    [Column("InputStaDeptId", TypeName = "nvarchar(64)", Order = 103)]
    public string? InputStaDeptId { get; set; }

    // 记录录入人所在部门的名称。
    [Column("InputStaDeptName", TypeName = "nvarchar(256)", Order = 104)]
    public string? InputStaDeptName { get; set; }

    // 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [Column("DelFlag", TypeName = "bit", Order = 105)]
    public bool DelFlag { get; set; }

    // 记录录入人所属顶级部门的标签。
    [Column("DeptTopTag", TypeName = "nvarchar(128)", Order = 106)]
    public string? DeptTopTag { get; set; }
}
