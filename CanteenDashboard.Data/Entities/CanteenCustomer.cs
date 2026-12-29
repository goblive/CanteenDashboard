using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 人员档案实体。人员 ID 还用于关联订单、充值和餐补历史。
[Table("CANTEEN_CUSTOMER")]
public class CanteenCustomer : BusinessRow
{
    // Open 人员档案里的内置游客编号。
    internal const long BuiltInVisitorCustId = -1;

    // 人员 ID（custId），是人员表主键，用于关联订单、充值和余额。
    [Key]
    [Column("custId", TypeName = "bigint", Order = 1)]
    public long CustId { get; set; }

    // 第三方人员 ID（custThirdId），用于匹配外部系统中的同一人员。
    [Column("custThirdId", TypeName = "nvarchar(64)", Order = 2)]
    public string? CustThirdId { get; set; }

    // 人员编号，用于列表显示和搜索。
    [Column("custNum", TypeName = "nvarchar(64)", Order = 3)]
    public string? CustNum { get; set; }

    // 人员姓名，供看板显示和按姓名搜索。
    [Column("custName", TypeName = "nvarchar(256)", Order = 4)]
    public string? CustName { get; set; }

    // 人员所属组织的完整路径名称。
    [Column("orgFullName", TypeName = "nvarchar(1000)", Order = 5)]
    public string? OrgFullName { get; set; }

    // 人员手机号码，按文本保存。
    [Column("mobile", TypeName = "nvarchar(64)", Order = 6)]
    public string? Mobile { get; set; }

    // 人员身份证号码，按文本保存。
    [Column("idCard", TypeName = "nvarchar(64)", Order = 7)]
    public string? IdCard { get; set; }

    // 所属组织的业务编号。
    [Column("orgNum", TypeName = "nvarchar(64)", Order = 8)]
    public string? OrgNum { get; set; }

    // 所属组织的唯一编号，用于按组织筛选。
    [Column("orgId", TypeName = "nvarchar(64)", Order = 9)]
    public string? OrgId { get; set; }

    // 人员类别编号，用来匹配日补贴标准。
    [Column("psnType", TypeName = "int", Order = 10)]
    public int? PsnType { get; set; }

    // 人员类别名称，供页面显示。
    [Column("psnTypeName", TypeName = "nvarchar(256)", Order = 11)]
    public string? PsnTypeName { get; set; }

    // 人员档案状态。1 表示正常，2 表示注销。
    [Column("custState", TypeName = "int", Order = 12)]
    public int? CustState { get; set; }

    // 钱包账户状态。1 表示正常，2 表示冻结，3 表示销户。
    [Column("accStatus", TypeName = "int", Order = 13)]
    public int? AccStatus { get; set; }

    // Open 返回的实体卡号，本项目每人保存一张卡。
    [Column("serialNum", TypeName = "nvarchar(64)", Order = 14)]
    public string? SerialNum { get; set; }

    // 实体卡状态。1 表示正常，2 表示冻结，4 表示挂失。
    [Column("cardStatus", TypeName = "int", Order = 15)]
    public int? CardStatus { get; set; }

    // 钱包账户的有效截止日期。
    [Column("endDate", TypeName = "date", Order = 16)]
    public DateTime? EndDate { get; set; }

    // 个人钱包余额，单位为分。
    [Column("walletBal", TypeName = "bigint", Order = 17)]
    public long? WalletBal { get; set; }

    // 补贴钱包余额，单位为分。
    [Column("subsidyBal", TypeName = "bigint", Order = 18)]
    public long? SubsidyBal { get; set; }

    // 红包余额，单位为分。
    [Column("redEnvelope", TypeName = "bigint", Order = 19)]
    public long? RedEnvelope { get; set; }

    // 人员档案在 B 网的更新时间。
    [Column("uptime", TypeName = "datetime2(3)", Order = 20)]
    public DateTime? Uptime { get; set; }
}
