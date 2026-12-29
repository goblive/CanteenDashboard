using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 入账记录实体，同时保存个人充值和餐补到账。
[Table("CANTEEN_RECHARGE")]
public class CanteenRecharge : BusinessRow
{
    // 入账记录编号，作为充值表的主键。
    [Key]
    [Column("rechargeId", TypeName = "nvarchar(64)", Order = 1)]
    public string RechargeId { get; set; } = string.Empty;

    // 入账人员 ID，用来关联人员档案。
    [Column("custId", TypeName = "bigint", Order = 2)]
    public long? CustId { get; set; }

    // 这笔入账记录保存的人员姓名。
    [Column("custName", TypeName = "nvarchar(256)", Order = 3)]
    public string? CustName { get; set; }

    // 这笔入账记录保存的人员工号。
    [Column("custNum", TypeName = "nvarchar(64)", Order = 4)]
    public string? CustNum { get; set; }

    // 入账时记录的人员所属组织编号。
    [Column("orgId", TypeName = "nvarchar(64)", Order = 5)]
    public string? OrgId { get; set; }

    // 入账时记录的人员所属组织全称。
    [Column("orgFullName", TypeName = "nvarchar(1000)", Order = 6)]
    public string? OrgFullName { get; set; }

    // 入账交易时间，页面按这个时间筛选。
    [Column("tradeTime", TypeName = "datetime2(0)", Order = 7)]
    public DateTime TradeTime { get; set; }

    // 入账类型。1 是个人充值，2 是餐补到账。
    [Column("tradeType", TypeName = "int", Order = 8)]
    public int TradeType { get; set; }

    // 充值状态。2 表示成功，3 表示已退款或已撤销。
    [Column("rechargeState", TypeName = "int", Order = 9)]
    public int RechargeState { get; set; }

    // 本笔入账金额，单位为分。
    [Column("amount", TypeName = "bigint", Order = 10)]
    public long Amount { get; set; }
}
