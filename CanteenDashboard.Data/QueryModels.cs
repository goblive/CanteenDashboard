using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace CanteenDashboard.Data;

// 分页结果。PageIndex 是从 1 开始的页码，PageSize 是每页条数，TotalNum 是筛选后的总条数，Result 是当前页数据。
public record PageResult<T>(int PageIndex, int PageSize, int TotalNum, List<T> Result);
// 地点下拉的一项。CanteenId 是查询用的食堂或超市编号，CanteenName 是页面显示名称。
public record CanteenOption(string CanteenId, string? CanteenName);
// 组织下拉的一项。OrgId 是查询用的组织编号，OrgFullName 是页面显示的组织全称。
public record OrgOption(string OrgId, string? OrgFullName);
// 同步摘要。Dataset 是模块编号，LastSuccess 是最近成功时间，Failed 表示最近一次尝试是否失败。
public record ModuleSyncStatus(string Dataset, DateTime? LastSuccess, bool Failed);
// 个人看板的人员选项。CustId 是人员 ID，CustName 是姓名，CustNum 是人员编号，OrgFullName 是组织全称。
// 返回给浏览器时把 CustId 写成字符串，避免 64 位人员 ID 丢失精度。
public record PersonOption([property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] long CustId,
    string? CustName, string? CustNum, string? OrgFullName);
// 两个钱包的余额。WalletBal 是个人钱包，SubsidyBal 是补贴钱包。单位为分，空值表示暂无数据。
public record WalletView(long? WalletBal, long? SubsidyBal);
// 每日消费统计。PayDate 是支付日期，RealAmount 是当日实付金额，单位为分。
public record DailyConsumptionAmount(DateTime PayDate, long RealAmount);
// 食堂和档口的分组统计，按 CanteenId 和 ShopstallId 分组。无档口的记录归入所属食堂或超市。
// CanteenName 和 ShopstallName 用于显示。RealAmount 和 RefundAmount 分别是实付、实退合计，单位为分。OrderCount 是消费订单笔数。
public record StallTransactionTotals(string? CanteenId, string? ShopstallId, string? CanteenName, string? ShopstallName,
    long RealAmount, long RefundAmount, int OrderCount);

// 消费明细的一行。金额单位为分，一张订单对应一行。
public class ConsumptionRecord
{
    // 消费订单编号，用于稳定排序和匹配退款记录。
    public string OrdId { get; set; } = string.Empty;
    // 订单支付时间，供消费列表显示和排序。
    public DateTime PayTime { get; set; }
    // 列表显示的人员姓名，优先取人员档案。
    public string? CustName { get; set; }
    // 列表显示的人员工号，优先取人员档案。
    public string? CustNum { get; set; }
    // 从人员档案取出的类别名称。
    public string? PsnTypeName { get; set; }
    // 列表显示的组织全称，优先取人员档案。
    public string? OrgFullName { get; set; }
    // 订单上的食堂或超市名称。
    public string? CanteenName { get; set; }
    // 订单上的档口名称，超市订单可以为空。
    public string? ShopstallName { get; set; }
    // 订单所属餐别，例如午餐。
    public string? IntervalName { get; set; }
    // 页面直接展示的菜品名称、数量和单位文本。
    public string? DetailList { get; set; }
    // 订单金额，单位为分。
    public long? TotalAmount { get; set; }
    // 实付金额，单位为分。
    public long RealAmount { get; set; }
    // 合并退款记录后显示的累计退款金额，单位为分。
    public long RefundAmount { get; set; }
}

// 充值列表的一行。TradeTime 是入账时间，CustName 和 CustNum 是姓名和工号，PsnTypeName 与 OrgFullName 来自人员和组织信息。
// TradeType 区分个人充值和餐补。RechargeState 为 2 表示成功，3 表示已退款或已撤销。Amount 是原单金额，单位为分。
public record RechargeRow(DateTime TradeTime, string? CustName, string? CustNum, string? PsnTypeName,
    string? OrgFullName, int TradeType, int RechargeState, long Amount);
// 设备列表的一行。DeviceName 和 DeviceNum 用于显示设备名称和编号，CanteenName 与 ShopstallName 表示所属地点。
// CommunicationStatus 是根据采集时效计算出的通讯状态，SampledAt 是采集时间。
public record DeviceStatusRow(string? DeviceName, string? DeviceNum, string? CanteenName,
    string? ShopstallName, string CommunicationStatus, DateTime? SampledAt);

public static class Pagination
{
    // 执行分页查询。调用前应先指定排序，以便每次翻页使用一致的顺序。
    public static PageResult<T> PageQuery<T>(this IQueryable<T> query, int pageIndex, int pageSize)
    {
        // 先统计筛选后的总条数，前端用它计算总页数。
        var total = query.Count();
        // 例如第 2 页每页 20 条，先跳过 20 条，再读取 20 条。
        var rows = query.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList();
        return new PageResult<T>(pageIndex, pageSize, total, rows);
    }
}
