using CanteenDashboard.Data;

namespace CanteenDashboard.Services;

// 顶部汇总指标。RealAmount 是实付金额，RefundAmount 是退款金额，单位为分。OrderCount 是消费订单笔数。
public record ConsumptionTotals(long RealAmount, long RefundAmount, int OrderCount);
// 地点汇总的一行，按食堂和档口展示消费和退款。
public class ConsumptionByStall
{
    // 食堂或超市名称。
    public string? CanteenName { get; set; }
    // 档口名称。
    public string? ShopstallName { get; set; }
    // 消费实付金额合计，单位为分。
    public long RealAmount { get; set; }
    // 实退金额合计，单位为分。
    public long RefundAmount { get; set; }
    // 消费订单笔数。
    public int OrderCount { get; set; }
}

// 消费汇总结果。Totals 是顶部总计，ByStall 是按食堂和档口汇总，Daily 是每日消费金额。
public record ConsumptionSummaryResult(ConsumptionTotals Totals, List<ConsumptionByStall> ByStall,
    List<DailyConsumptionAmount> Daily);

// 把 Controller 的查询交给数据层，并合并消费和退款的汇总结果。
public class DashboardService
{
    // 看板服务用于读取订单、充值、人员、设备等本地数据的查询仓库。
    private readonly DashboardRepository repository;

    // 接收负责访问数据库的查询仓储。
    public DashboardService(DashboardRepository repository)
    {
        this.repository = repository;
    }

    // 读取消费、退款和每日统计，合成管理者看板要展示的数据。
    public ConsumptionSummaryResult QueryConsumptionSummary(DateTime from, DateTime to, string? canteenId)
    {
        // 数据层分别按消费时间和退款时间统计各自的金额。
        var orders = repository.QueryStallOrderTotals(from, to, canteenId);
        var refunds = repository.QueryStallRefundTotals(from, to, canteenId);
        var daily = repository.QueryDailyConsumption(from, to, canteenId);
        // 用食堂和档口标识定位同一行，便于把消费与退款填到对应位置。
        var places = new Dictionary<(string? CanteenId, string? ShopstallId), ConsumptionByStall>();

        foreach (var order in orders)
        {
            var key = (order.CanteenId, order.ShopstallId);
            places[key] = new ConsumptionByStall
            {
                CanteenName = order.CanteenName,
                ShopstallName = order.ShopstallName,
                RealAmount = order.RealAmount,
                OrderCount = order.OrderCount
            };
        }
        foreach (var refund in refunds)
        {
            var key = (refund.CanteenId, refund.ShopstallId);
            if (places.TryGetValue(key, out var totals))
            {
                // 直接修改字典里的汇总，缺少名称时用退款记录补齐。
                totals.RefundAmount = refund.RefundAmount;
                totals.CanteenName ??= refund.CanteenName;
                totals.ShopstallName ??= refund.ShopstallName;
            }
            else
            {
                // 只有退款时补一行，消费金额和笔数默认为零。
                places.Add(key, new ConsumptionByStall
                {
                    CanteenName = refund.CanteenName,
                    ShopstallName = refund.ShopstallName,
                    RefundAmount = refund.RefundAmount
                });
            }
        }

        // 三个总计来自日期范围内的各组明细，金额仍以分返回。
        var realAmount = (from row in orders select row.RealAmount).Sum();
        var refundAmount = (from row in refunds select row.RefundAmount).Sum();
        var orderCount = (from row in orders select row.OrderCount).Sum();
        var summary = new ConsumptionTotals(realAmount, refundAmount, orderCount);
        var sorted = from row in places.Values orderby row.RealAmount descending, row.CanteenName select row;
        return new ConsumptionSummaryResult(summary, sorted.ToList(), daily);
    }

    // 按给定条件查消费订单。传入人员 ID 时查询个人订单。
    public PageResult<ConsumptionRecord> PageQueryConsumption(DateTime from, DateTime to, string? canteenId, long? custId,
        string? keyword, int pageIndex, int pageSize)
    {
        return repository.PageQueryConsumption(from, to, canteenId, custId, keyword, pageIndex, pageSize);
    }

    // 按日期、人员和入账类型分页查充值记录。
    public PageResult<RechargeRow> PageQueryRecharge(DateTime from, DateTime to, long? custId, string? keyword,
        int? tradeType, int pageIndex, int pageSize)
    {
        return repository.PageQueryRecharge(from, to, custId, keyword, tradeType, pageIndex, pageSize);
    }

    // 返回当前日期范围内、可选人员的订单食堂选项。
    public List<CanteenOption> QueryOrderCanteens(DateTime from, DateTime to, long? custId)
    {
        return repository.QueryOrderCanteens(from, to, custId);
    }

    // 在本地人员资料中按姓名或工号搜索。
    public List<PersonOption> QueryPersonnel(string? keyword)
    {
        return repository.QueryPersonnel(keyword);
    }

    // 读取人员已同步的两个钱包余额。
    public WalletView? QueryWalletBalances(long custId)
    {
        return repository.QueryWalletBalances(custId);
    }

    // 读取当前人员组织选项。
    public List<OrgOption> QueryOrgOptions()
    {
        return repository.QueryOrgOptions();
    }

    // 返回设备资料中已有的食堂选项。
    public List<CanteenOption> QueryDeviceCanteens()
    {
        return repository.QueryDeviceCanteens();
    }

    // 读取各模块最后成功同步时间，供页面显示数据新旧。
    public List<ModuleSyncStatus> QueryModuleSyncStatus()
    {
        return repository.QueryModuleSyncStatus();
    }

    // 查询设备分页列表，按最近两小时的采集时间判断状态是否有效。
    public PageResult<DeviceStatusRow> PageQueryDeviceStatus(string? keyword, string? canteenId, string? state,
        int pageIndex, int pageSize)
    {
        return repository.PageQueryDeviceStatus(SiteClock.Now.AddHours(-2), keyword, canteenId, state, pageIndex, pageSize);
    }
}
