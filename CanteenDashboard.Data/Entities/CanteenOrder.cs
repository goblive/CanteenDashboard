using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 订单实体。Column 的第一个参数指定数据库列名，与 Open 接口字段对应。
[Table("CANTEEN_ORDER")]
public class CanteenOrder : BusinessRow
{
    // 订单编号，作为订单表主键和同步去重依据。
    [Key]
    [Column("ordId", TypeName = "nvarchar(64)", Order = 1)]
    public string OrdId { get; set; } = string.Empty;

    // 消费人员编号，用来关联人员档案。
    [Column("custId", TypeName = "bigint", Order = 2)]
    public long? CustId { get; set; }

    // 订单保存的人员姓名。没有匹配的档案时可用来展示。
    [Column("custName", TypeName = "nvarchar(256)", Order = 3)]
    public string? CustName { get; set; }

    // 订单保存的人员工号。没有匹配的档案时可用来展示。
    [Column("custNum", TypeName = "nvarchar(64)", Order = 4)]
    public string? CustNum { get; set; }

    // 下单人员所属组织编号。
    [Column("orgId", TypeName = "nvarchar(64)", Order = 5)]
    public string? OrgId { get; set; }

    // 订单保存的人员组织全称。
    [Column("orgFullName", TypeName = "nvarchar(1000)", Order = 6)]
    public string? OrgFullName { get; set; }

    // 订单所属食堂或超市的编号，用于筛选和分组。
    [Column("canteenId", TypeName = "nvarchar(64)", Order = 7)]
    public string? CanteenId { get; set; }

    // 订单所属食堂或超市的名称。
    [Column("canteenName", TypeName = "nvarchar(256)", Order = 8)]
    public string? CanteenName { get; set; }

    // 订单所属档口编号，用于按档口分组。
    [Column("shopstallId", TypeName = "nvarchar(64)", Order = 9)]
    public string? ShopstallId { get; set; }

    // 订单所属档口名称。超市订单可以留空。
    [Column("shopstallName", TypeName = "nvarchar(256)", Order = 10)]
    public string? ShopstallName { get; set; }

    // 订单所属餐别名称，例如午餐。
    [Column("intervalName", TypeName = "nvarchar(256)", Order = 11)]
    public string? IntervalName { get; set; }

    // 支付完成时间，消费明细和消费汇总按它筛选。
    [Column("payTime", TypeName = "datetime2(0)", Order = 12)]
    public DateTime PayTime { get; set; }

    // 订单的就餐日期，餐补按这个日期去重计算天数。
    [Column("orderDate", TypeName = "date", Order = 13)]
    public DateTime OrderDate { get; set; }

    // B 网定义的订单类型，类型 2 是超市订单。
    [Column("ordType", TypeName = "int", Order = 14)]
    public int OrdType { get; set; }

    // B 网定义的支付状态，值为 3 表示已支付。
    [Column("payState", TypeName = "int", Order = 15)]
    public int PayState { get; set; }

    // 订单金额，单位为分。上游未返回时为空。
    [Column("totalAmount", TypeName = "bigint", Order = 16)]
    public long? TotalAmount { get; set; }

    // 订单实付金额，单位为分。
    [Column("realAmount", TypeName = "bigint", Order = 17)]
    public long RealAmount { get; set; }

    // 订单记录的累计退款金额，单位为分。
    [Column("refundTotalAmount", TypeName = "bigint", Order = 18)]
    public long? RefundTotalAmount { get; set; }

    // 列表直接显示的菜品文本，由菜名、数量和单位组成。
    [Column("detailList", TypeName = "nvarchar(max)", Order = 19)]
    public string? DetailList { get; set; }
}
