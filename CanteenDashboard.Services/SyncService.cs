using System.Globalization;
using System.Text.Json;
using CanteenDashboard.Data;
using CanteenDashboard.Data.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CanteenDashboard.Services;

// 同步模块选项。Dataset 是页面提交的模块编号，Name 是弹窗显示的模块名称。
public record SyncModule(string Dataset, string Name);
// 单个模块的执行结果。Dataset 和 Name 标识模块，Success 说明是否成功，Message 是可选提示。
public record SyncResult(string Dataset, string Name, bool Success, string? Message = null);

// 按勾选模块通过 B 网 Open 拉取数据，并维护各模块的同步进度。
public class SyncService
{
    // 模块在此处的顺序就是实际同步顺序。人员资料排在钱包余额之前。
    public static readonly SyncModule[] Modules =
    {
        new("orders", "消费订单"), new("refunds", "退款记录"), new("recharges", "充值记录"),
        new("customers", "人员资料"), new("balances", "钱包余额"), new("devices", "设备状态")
    };

    // 这个信号量让同一服务进程一次只跑一个同步批次。
    private static readonly SemaphoreSlim SyncLock = new(1, 1);
    // 同步时查询本地名单和进度，并写入拉取结果的数据仓库。
    private readonly SyncRepository repository;
    // 用于给请求签名并调用 B 网 Open 接口的客户端。
    private readonly OpenClient open;
    // 项目配置，用于读取首次交易同步的历史起点等设置。
    private readonly IConfiguration config;
    // 同步服务的日志记录器，用于记录后端失败详情。
    private readonly ILogger<SyncService> logger;

    // 接收数据仓储、Open 客户端、配置和日志服务。
    public SyncService(SyncRepository repository, OpenClient open, IConfiguration config, ILogger<SyncService> logger)
    {
        this.repository = repository;
        this.open = open;
        this.config = config;
        this.logger = logger;
    }

    // 校验所选模块并逐个同步，返回每个模块的成功或失败结果。
    public List<SyncResult>? Run(HashSet<string> requested)
    {
        // 集合里的模块编号已经去重。沿用 Modules 的顺序执行。
        var selected = (from module in Modules where requested.Contains(module.Dataset) select module).ToList();
        if (selected.Count == 0 || selected.Count != requested.Count)
            throw new ArgumentException("请选择可用的同步模块。");

        // 等待时间为零。有同步在运行时立即返回，让 Controller 提示稍后重试。
        if (!SyncLock.Wait(0)) return null;

        try
        {
            var results = new List<SyncResult>();
            bool customerSyncFailed = false;
            // 同一轮同步共用一个固定截止时间。
            var cutoff = DateTime.ParseExact(Stamp(SiteClock.Now), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            foreach (var module in selected)
            {
                // 本轮人员同步失败时，钱包余额跳过，避免用到不完整的人员范围。
                if (module.Dataset == "balances" && customerSyncFailed)
                {
                    results.Add(new SyncResult(module.Dataset, module.Name, false, "请先同步成功人员资料。"));
                    continue;
                }

                try
                {
                    switch (module.Dataset)
                    {
                        case "customers": Customers(cutoff); break;
                        case "balances":
                            var roster = repository.FindState("customers");
                            if (roster?.LastSuccess == null)
                            {
                                results.Add(new SyncResult(module.Dataset, module.Name, false, "请先同步人员资料。"));
                                continue;
                            }
                            Balances(cutoff);
                            break;
                        case "devices": Devices(cutoff); break;
                        default: Transactions(module.Dataset, cutoff); break;
                    }
                    results.Add(new SyncResult(module.Dataset, module.Name, true));
                }
                // 单个模块失败时记录原因，本轮其余选中模块仍可继续。
                catch (Exception error)
                {
                    if (module.Dataset == "customers") customerSyncFailed = true;
                    logger.LogWarning(error, "模块 {Module} 同步失败", module.Dataset);
                    repository.SaveFailure(module.Dataset, SiteClock.Now, error.Message);
                    results.Add(new SyncResult(module.Dataset, module.Name, false, "同步失败，请稍后重试。"));
                }
            }
            return results;
        }
        // 无论成功还是失败，都要释放同步锁，下一次才能继续。
        finally
        {
            SyncLock.Release();
        }
    }

    // 按最多七天的窗口同步消费、退款或充值记录。
    private void Transactions(string dataset, DateTime cutoff)
    {
        var state = repository.FindState(dataset);
        var currentMonth = new DateTime(cutoff.Year, cutoff.Month, 1);
        // 首次没有同步进度时，从三个月前的月初开始。配置可以指定其他起点。
        var start = currentMonth.AddMonths(-3);
        if (config["Open:HistoryStart"] is string date && !string.IsNullOrWhiteSpace(date))
            start = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        // 再次同步时向前多取两分钟，确保窗口边界的记录也能入库。
        if (state?.Cutoff is DateTime last) start = last.AddMinutes(-2);
        if (state?.Cutoff > cutoff) throw new InvalidOperationException("本次时间早于上次同步。");
        if (start >= cutoff) throw new InvalidOperationException("请检查订单同步开始日期。");

        // 每完成一个时间窗口就提交一次进度，下一次可从成功位置接着拉。
        while (start < cutoff)
        {
            var end = start.AddDays(7);
            if (end > cutoff) end = cutoff;

            if (dataset == "orders")
            {
                var filter = Window(start, end, "PayDateTime");
                // 订单接口只拉取已支付记录。
                filter["payState"] = 3;
                var rows = ReadPages(OpenEndpoints.Orders, "orderInfoList", filter, OpenMapper.Order);
                repository.SaveRows<CanteenOrder, string>(rows, false);
            }
            else if (dataset == "refunds")
            {
                var rows = ReadPages(OpenEndpoints.Refunds, "refundOrdInfoList",
                    Window(start, end, "PayDateTime"), OpenMapper.Refund);
                var originals = new List<CanteenOrder>();
                // 按退款关联的订单 ID 补查原订单，让列表能将退款显示在原订单上。
                var orderIds = from row in rows select row.OrdId;
                foreach (var id in orderIds.Distinct())
                {
                    var orderId = long.Parse(id, CultureInfo.InvariantCulture);
                    var details = open.Query(OpenEndpoints.OrderDetail, new Dictionary<string, object?> { ["orderId"] = orderId });
                    originals.Add(OpenMapper.Order(details));
                }
                repository.SaveRows<CanteenOrder, string>(originals, false);
                repository.SaveRows<CanteenRefund, string>(rows, false);
            }
            else
            {
                var rows = ReadPages(OpenEndpoints.Recharges, "recordList",
                    Window(start, end, "DateTime"), OpenMapper.Recharge);
                repository.SaveRows<CanteenRecharge, string>(rows, false);
            }

            // 本窗口的业务数据和同步进度一起保存。
            repository.SaveSuccess(dataset, start, end, SiteClock.Now);
            start = end;
        }
    }

    // 同步人员资料。首次获取全量，之后按上次成功时间获取变化。
    private void Customers(DateTime cutoff)
    {
        var previous = repository.FindState("customers")?.Cutoff;
        var filter = new Dictionary<string, object?>();
        if (previous.HasValue)
        {
            if (previous.Value > cutoff) throw new InvalidOperationException("本次时间早于上次同步。");
            filter = Window(previous.Value.AddMinutes(-2), cutoff, "DateTime");
        }

        var rows = ReadPages(OpenEndpoints.Customers, "customerList", filter, OpenMapper.Customer);
        // 人员 ID 是唯一键。分页结果含重复人员时，本批不保存。
        var rowIds = from row in rows select row.CustId;
        if (rowIds.Distinct().Count() != rows.Count)
            throw new InvalidDataException("人员分页数据存在重复。");

        repository.SaveRows<CanteenCustomer, long>(rows, !previous.HasValue);
        repository.SaveSuccess("customers", null, cutoff, SiteClock.Now);
    }

    // 按本地正常人员名单分批同步个人钱包和补贴钱包余额。
    private void Balances(DateTime cutoff)
    {
        var balances = new Dictionary<long, WalletBalance>();
        var customerIds = repository.CustomerIds();
        // 每次只给 Open 一批人员 ID，大小与接口分页大小一致。
        foreach (var batch in customerIds.Chunk(OpenClient.PageSize))
        {
            var requested = batch.ToHashSet();
            var filter = new Dictionary<string, object?> { ["custIds"] = batch };
            foreach (var row in open.Pages(OpenEndpoints.Balances, "recordList", filter))
            {
                var custId = row.RequiredLong("custId");
                // 成功移出 ID 表示本批首次返回该人员。重复或批次外的 ID 会报错。
                if (!requested.Remove(custId)) throw new InvalidDataException("余额接口返回了重复人员或批次外人员。");
                balances.Add(custId, new WalletBalance(OpenMapper.Long(row, "walletBal"), OpenMapper.Long(row, "subsidyBal"),
                    OpenMapper.Long(row, "redEnvelope"), OpenMapper.Int(row, "accStatus")));
            }
        }
        // 先拉完所有批次，再回写正常人员的余额。
        repository.ApplyBalances(balances);
        repository.SaveSuccess("balances", null, cutoff, SiteClock.Now);
    }

    // 分页拉取设备状态与所属位置，完成后替换本地设备快照。
    private void Devices(DateTime cutoff)
    {
        var rows = new List<CanteenDevice>();
        int page = 1;
        long? expected = null;
        while (true)
        {
            var filter = new Dictionary<string, object?> { ["pageNum"] = page, ["pageSize"] = OpenClient.PageSize };
            var data = open.Query(OpenEndpoints.Devices, filter);
            var sampled = OpenMapper.Time(data.Required("sampledAt"));
            var devices = data.GetProperty("devices");
            var entries = devices.GetProperty("records");
            var total = devices.RequiredLong("total");
            var length = entries.GetArrayLength();
            // 同一轮分页总数必须稳定，防止把漏页后的结果覆盖到本地。
            if ((expected.HasValue && expected != total) || rows.Count + length > total || (length == 0 && rows.Count < total))
                throw new InvalidDataException("设备接口返回的分页数量不一致。");
            expected = total;
            foreach (var item in entries.EnumerateArray())
                rows.Add(OpenMapper.Device(item, sampled));
            if (rows.Count == total) break;
            page++;
        }

        var rowIds = from row in rows select row.DeviceId;
        if (rowIds.Distinct().Count() != rows.Count)
            throw new InvalidDataException("设备分页数据存在重复。");
        // 设备接口同步全量快照，因此可将这次已不在列表的设备标记为删除。
        repository.SaveRows<CanteenDevice, string>(rows, true);
        repository.SaveSuccess("devices", null, cutoff, SiteClock.Now);
    }

    // 逐页拉取 JSON，并用调用方指定的映射方法转换成业务记录。
    private List<T> ReadPages<T>(string path, string key, Dictionary<string, object?> filter,
        Func<JsonElement, T> map)
    {
        var rows = new List<T>();
        foreach (var item in open.Pages(path, key, filter))
            rows.Add(map(item));
        return rows;
    }

    // 按接口需要的时间字段后缀，生成开始和结束参数。
    private static Dictionary<string, object?> Window(DateTime from, DateTime to, string suffix)
    {
        return new Dictionary<string, object?> { ["start" + suffix] = Stamp(from), ["end" + suffix] = Stamp(to) };
    }

    // 按 Open 接口约定格式化日期和时刻。
    private static string Stamp(DateTime date)
    {
        return date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
