using CanteenDashboard.Data;

namespace CanteenDashboard.Services;

// 顶部汇总指标。Spent 是消费金额，Refunded 是退款金额，金额单位为分。Visits 是消费订单笔数。
public record SummaryTotals(long Spent, long Refunded, int Visits);
// 地点汇总的一行。CanteenName 和 ShopstallName 用于显示，Spent 与 Refunded 是以分计的金额，Visits 是消费笔数。
public record SummaryPlace(string? CanteenName, string? ShopstallName, long Spent, long Refunded, int Visits);
// 消费汇总结果。Totals 是顶部总计，ByStall 是按食堂和档口汇总，Daily 是每日消费金额。
public record SummaryResult(SummaryTotals Totals, List<SummaryPlace> ByStall, List<DailyAmount> Daily);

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
    public SummaryResult Summary(DateTime from, DateTime to, string? canteenId)
    {
        // 数据层分别按消费时间和退款时间统计各自的金额。
        var orders = repository.OrderTotals(from, to, canteenId);
        var refunds = repository.RefundTotals(from, to, canteenId);
        var daily = repository.DailyTotals(from, to, canteenId);
        // 用食堂和档口标识定位同一行，便于把消费与退款填到对应位置。
        var places = new Dictionary<(string?, string?, string?), SummaryPlace>();

        foreach (var order in orders)
        {
            places[(order.CanteenId, order.ShopstallId, order.StallKey)] =
                new SummaryPlace(order.CanteenName, order.ShopstallName, order.Amount, 0, order.Count);
        }
        foreach (var refund in refunds)
        {
            var key = (refund.CanteenId, refund.ShopstallId, refund.StallKey);
            // 也可能只有退款。此时为该食堂或档口补一行，消费额和次数为零。
            if (!places.TryGetValue(key, out var totals))
                totals = new SummaryPlace(refund.CanteenName, refund.ShopstallName, 0, 0, 0);
            places[key] = totals with { Refunded = refund.Amount, CanteenName = totals.CanteenName ?? refund.CanteenName, ShopstallName = totals.ShopstallName ?? refund.ShopstallName };
        }

        // 三个总计来自日期范围内的各组明细，金额仍以分返回。
        var spent = (from row in orders select row.Amount).Sum();
        var refunded = (from row in refunds select row.Amount).Sum();
        var visits = (from row in orders select row.Count).Sum();
        var summary = new SummaryTotals(spent, refunded, visits);
        var sorted = from row in places.Values orderby row.Spent descending, row.CanteenName select row;
        return new SummaryResult(summary, sorted.ToList(), daily);
    }

    // 按给定条件查消费订单。传入人员 ID 时查询个人订单。
    public PageResult<OrderRow> Orders(DateTime from, DateTime to, string? canteenId, long? custId,
        string? keyword, int page, int size)
    {
        return repository.Orders(from, to, canteenId, custId, keyword, page, size);
    }

    // 按日期、人员和入账类型分页查充值记录。
    public PageResult<RechargeRow> Recharges(DateTime from, DateTime to, long? custId, string? keyword,
        int? tradeType, int page, int size)
    {
        return repository.Recharges(from, to, custId, keyword, tradeType, page, size);
    }

    // 返回当前日期范围内、可选人员的订单食堂选项。
    public List<CanteenOption> OrderCanteens(DateTime from, DateTime to, long? custId)
    {
        return repository.OrderCanteens(from, to, custId);
    }

    // 在本地人员资料中按姓名或工号搜索。
    public List<PersonOption> People(string? keyword)
    {
        return repository.People(keyword);
    }

    // 读取人员已同步的两个钱包余额。
    public WalletView? Wallet(long custId)
    {
        return repository.Wallet(custId);
    }

    // 读取当前人员组织选项。
    public List<OrgOption> Organizations()
    {
        return repository.Organizations();
    }

    // 返回设备资料中已有的食堂选项。
    public List<CanteenOption> DeviceCanteens()
    {
        return repository.DeviceCanteens();
    }

    // 读取各模块最后成功同步时间，供页面显示数据新旧。
    public List<SyncNote> SyncNotes()
    {
        return repository.SyncNotes();
    }

    // 查询设备分页列表，按最近两小时的采集时间判断状态是否有效。
    public PageResult<DeviceRow> Devices(string? keyword, string? canteenId, string? state, int page, int size)
    {
        return repository.Devices(SiteClock.Now.AddHours(-2), keyword, canteenId, state, page, size);
    }
}
