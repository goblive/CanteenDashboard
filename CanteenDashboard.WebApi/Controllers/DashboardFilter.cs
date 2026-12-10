using System.ComponentModel.DataAnnotations;

namespace CanteenDashboard.WebApi.Controllers;

// 接收页面查询条件。FromBody 会把 POST 请求中的 JSON 填进这个对象。
public class DashboardFilter
{
    // 开始日期。消费汇总、消费明细和充值记录从这一天的零点起筛选。
    public DateTime? From { get; set; }

    // 结束日期。消费和充值查询包含这一天。
    public DateTime? To { get; set; }

    // 搜索关键字。人员按姓名或工号，设备按名称或编号。最多 180 个字符。
    [StringLength(180)]
    public string? Keyword { get; set; }

    // 选中的食堂或超市编号，用于消费和设备查询。留空表示所有地点。
    public string? CanteenId { get; set; }

    // 选中的组织编号，用于筛选餐补核对和历史餐补名单。
    public string? OrgId { get; set; }

    // 个人看板选中的人员编号。余额、消费和充值都用它匹配人员。
    public long? CustId { get; set; }

    // 历史餐补的归属月份，格式为 yyyy-MM。上月核对由服务层确定月份。
    public string? Month { get; set; }

    // 页面传来的入账类型。字符串 1 为个人充值，2 为餐补到账。
    public string? TradeType { get; set; }

    // 设备状态页的筛选值。可传在线、离线或状态未知，留空表示全部。
    public string? CommunicationStatus { get; set; }

    // 餐补查询方式。true 查询已确认的历史，false 预览上月的核对结果。
    public bool History { get; set; }

    // 页码从 1 开始，默认查询第 1 页。
    [Range(1, 10000000)]
    public int Page { get; set; } = 1;

    // 每页记录数，默认 20 条，接口允许 1 到 100 条。
    [Range(1, 100)]
    public int Size { get; set; } = 20;

    // 将开始日期取到当天零点。起始日期为空时使用最小时间。
    public DateTime FirstDay
    {
        get
        {
            return From?.Date ?? DateTime.MinValue;
        }
    }

    // 将结束日期取到当天的 23:59:59。结束日期为空时使用最大时间。
    public DateTime LastSecond
    {
        get
        {
            if (!To.HasValue) return DateTime.MaxValue;
            return To.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
        }
    }

    // 开始时间小于或等于结束时间时返回 true，供接口校验日期范围。
    public bool ValidRange
    {
        get
        {
            return FirstDay <= LastSecond;
        }
    }

    // 去掉搜索关键字两端的空格，供人员和设备查询使用。
    public string? TrimmedKeyword
    {
        get
        {
            return Keyword?.Trim();
        }
    }

    // 把页面传来的 TradeType 转为查询用的整数。值为空时查询全部支持的入账类型。
    public int? RechargeType
    {
        get
        {
            if (TradeType == "1") return 1;
            if (TradeType == "2") return 2;
            return null;
        }
    }
}
