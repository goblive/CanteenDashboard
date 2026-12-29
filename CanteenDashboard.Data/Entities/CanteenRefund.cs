using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 退款记录实体。一笔退款对应一行。
[Table("CANTEEN_REFUND")]
public class CanteenRefund : BusinessRow
{
    // 退款单编号，作为退款记录的主键。
    [Key]
    [Column("refundOrdId", TypeName = "nvarchar(64)", Order = 1)]
    public string RefundOrdId { get; set; } = string.Empty;

    // 原消费订单编号，用来把退款关联到对应订单。
    [Column("ordId", TypeName = "nvarchar(64)", Order = 2)]
    public string OrdId { get; set; } = string.Empty;

    // 退款关联的人员 ID。
    [Column("custId", TypeName = "bigint", Order = 3)]
    public long? CustId { get; set; }

    // 退款记录保存的人员姓名。
    [Column("custName", TypeName = "nvarchar(256)", Order = 4)]
    public string? CustName { get; set; }

    // 退款记录保存的人员工号。
    [Column("custNum", TypeName = "nvarchar(64)", Order = 5)]
    public string? CustNum { get; set; }

    // 退款申请时间，消费汇总按这个时间统计退款。
    [Column("applyTime", TypeName = "datetime2(0)", Order = 6)]
    public DateTime ApplyTime { get; set; }

    // 本笔退款金额，单位为分。
    [Column("realAmount", TypeName = "bigint", Order = 7)]
    public long RefundAmount { get; set; }
}
