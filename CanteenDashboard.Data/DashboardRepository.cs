using CanteenDashboard.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CanteenDashboard.Data;

public class DashboardRepository
{
    // 已支付消费的订单类型范围，包含超市订单（类型 2）。
    private static readonly int[] PaidOrderTypes = { 1, 2, 3, 6, 7, 11, 12, 13, 21, 22, 30 };
    // 看板查询使用的 EF Core 上下文，用于访问本地 SQL Server 的业务表。
    private readonly DashboardDbContext db;

    // 接收 EF Core 数据库上下文，供本仓库查询设备、消费和人员等数据。
    public DashboardRepository(DashboardDbContext db)
    {
        this.db = db;
    }

    // 建立已支付消费订单的公共查询，供汇总、明细和餐补使用。
    public IQueryable<CanteenOrder> QueryPaidOrders()
    {
        // AsNoTracking 表示只读取结果，EF 不需要记录这些实体的改动。
        return from order in db.Orders.AsNoTracking()
               where !order.DelFlag && order.PayState == 3 && PaidOrderTypes.Contains(order.OrdType)
               select order;
    }

    // 按支付时间筛选已支付订单，并按需限定食堂或人员。
    private IQueryable<CanteenOrder> QueryPaidOrdersByDate(DateTime start, DateTime end,
        string? canteenId = null, long? custId = null)
    {
        // 起止时间都参与筛选。筛选参数为空时，包含所有对应的记录。
        bool anyCanteen = string.IsNullOrEmpty(canteenId);
        return from order in QueryPaidOrders()
               where order.PayTime >= start && order.PayTime <= end
                   && (anyCanteen || order.CanteenId == canteenId)
                   && (custId == null || order.CustId == custId)
               select order;
    }

    // 从指定日期范围的订单提取食堂和超市选项。传入人员 ID 时只看此人的订单。
    public List<CanteenOption> QueryOrderCanteens(DateTime start, DateTime end, long? custId)
    {
        // 有 ID 和名称的地点才进入下拉。按 ID 分组，每个地点只显示一次。
        var query = from order in QueryPaidOrdersByDate(start, end, custId: custId)
                    where order.CanteenId != null && order.CanteenName != null && order.CanteenName.Trim() != ""
                    group order.CanteenName by order.CanteenId into names
                    orderby names.Max(), names.Key
                    select new CanteenOption(names.Key!, names.Max());
        return query.ToList();
    }

    // 按食堂和档口累计订单实付金额、订单笔数。
    public List<StallTransactionTotals> QueryStallOrderTotals(DateTime start, DateTime end, string? canteenId)
    {
        var query = from order in QueryPaidOrdersByDate(start, end, canteenId)
                    group order by new { order.CanteenId, order.ShopstallId } into rows
                    select new StallTransactionTotals(rows.Key.CanteenId, rows.Key.ShopstallId,
                        rows.Max(row => row.CanteenName), rows.Max(row => row.ShopstallName),
                        rows.Sum(row => row.RealAmount), 0, rows.Count());
        return query.ToList();
    }

    // 按退款申请时间累计退款金额，并从原订单取得食堂和档口。
    public List<StallTransactionTotals> QueryStallRefundTotals(DateTime start, DateTime end, string? canteenId)
    {
        bool anyCanteen = string.IsNullOrEmpty(canteenId);

        // 先按退款申请时间查询明细，食堂和档口取自原订单。
        var refundDetails = (
            from refund in db.Refunds.AsNoTracking()
            join order in QueryPaidOrders() on refund.OrdId equals order.OrdId
            where !refund.DelFlag && refund.ApplyTime >= start && refund.ApplyTime <= end
                && (anyCanteen || order.CanteenId == canteenId)
            select new
            {
                order.CanteenId,
                order.ShopstallId,
                order.CanteenName,
                order.ShopstallName,
                refund.RefundAmount
            }).ToList();

        var refundsByPlace = refundDetails.GroupBy(row => new { row.CanteenId, row.ShopstallId });

        return refundsByPlace.Select(rows => new StallTransactionTotals(
            rows.Key.CanteenId,
            rows.Key.ShopstallId,
            rows.Max(row => row.CanteenName),
            rows.Max(row => row.ShopstallName),
            0,
            rows.Sum(row => row.RefundAmount),
            0)).ToList();
    }

    // 按支付日期累计每天的实付金额，供消费汇总图表展示。
    public List<DailyConsumptionAmount> QueryDailyConsumption(DateTime start, DateTime end, string? canteenId)
    {
        var query = from order in QueryPaidOrdersByDate(start, end, canteenId)
                    group order.RealAmount by order.PayTime.Date into amounts
                    orderby amounts.Key
                    select new DailyConsumptionAmount(amounts.Key, amounts.Sum());
        return query.ToList();
    }

    // 按订单分页读取消费明细，并把同一订单的退款金额汇总到该行。
    public PageResult<ConsumptionRecord> PageQueryConsumption(DateTime start, DateTime end, string? canteenId, long? custId,
        string? keyword, int pageIndex, int pageSize)
    {
        var customers = from row in db.Customers.AsNoTracking()
                        where !row.DelFlag
                        select row;

        // 左连接保留未匹配到人员档案的订单，姓名和工号可以用订单自带的内容。
        var query = from order in QueryPaidOrdersByDate(start, end, canteenId, custId)
                    join customer in customers on order.CustId equals customer.CustId into people
                    from customer in people.DefaultIfEmpty()
                    select new ConsumptionRecord
                    {
                        OrdId = order.OrdId,
                        PayTime = order.PayTime,
                        CustName = customer.CustName ?? order.CustName,
                        CustNum = customer.CustNum ?? order.CustNum,
                        PsnTypeName = customer.PsnTypeName,
                        OrgFullName = customer.OrgFullName ?? order.OrgFullName,
                        CanteenName = order.CanteenName,
                        ShopstallName = order.ShopstallName,
                        IntervalName = order.IntervalName,
                        DetailList = order.DetailList,
                        TotalAmount = order.TotalAmount,
                        RealAmount = order.RealAmount,
                        RefundAmount = order.RefundAmount ?? 0
                    };
        if (!string.IsNullOrEmpty(keyword))
        {
            query = from row in query
                    where (row.CustName != null && row.CustName.Contains(keyword))
                        || (row.CustNum != null && row.CustNum.Contains(keyword))
                    select row;
        }

        // 按支付时间倒序，同一秒的订单再按 ID 排序，保证分页顺序稳定。
        var sorted = from row in query orderby row.PayTime descending, row.OrdId descending select row;
        var result = sorted.PageQuery(pageIndex, pageSize);
        if (result.Result.Count == 0) return result;

        // 只查当前页的订单退款，一次查询完成每个订单的退款分组。
        var orderIds = (from row in result.Result select row.OrdId).ToArray();
        var refunds = from row in db.Refunds.AsNoTracking()
                      where !row.DelFlag && orderIds.Contains(row.OrdId)
                      group row.RefundAmount by row.OrdId into amounts
                      select new OrderRefundAmount(amounts.Key, amounts.Sum());
        var refundAmounts = new Dictionary<string, long>();
        foreach (var refund in refunds)
        {
            refundAmounts.Add(refund.OrdId, refund.RefundAmount);
        }

        foreach (var row in result.Result)
        {
            // 订单自带退款总额，也同步了独立退款记录。取两者较大值，避免重复相加。
            if (refundAmounts.TryGetValue(row.OrdId, out var refundAmount))
                row.RefundAmount = Math.Max(row.RefundAmount, refundAmount);
        }
        return result;
    }

    // 分页读取个人充值和餐补记录，保留已退款或已撤销的原充值单。
    public PageResult<RechargeRow> PageQueryRecharge(DateTime start, DateTime end, long? custId, string? keyword,
        int? tradeType, int pageIndex, int pageSize)
    {
        // 充值状态 2 表示成功，3 表示已退款或已撤销。
        var recharges = from row in db.Recharges.AsNoTracking()
                        where !row.DelFlag && (row.RechargeState == 2 || row.RechargeState == 3)
                            && (row.TradeType == 1 || row.TradeType == 2)
                            && row.TradeTime >= start && row.TradeTime <= end
                            && (custId == null || row.CustId == custId)
                            && (!tradeType.HasValue || row.TradeType == tradeType)
                        select row;
        var customers = from row in db.Customers.AsNoTracking()
                        where !row.DelFlag
                        select row;
        bool noKeyword = string.IsNullOrEmpty(keyword);
        var query = from recharge in recharges
                    join customer in customers on recharge.CustId equals customer.CustId into people
                    from customer in people.DefaultIfEmpty()
                    let custName = customer.CustName ?? recharge.CustName
                    let custNum = customer.CustNum ?? recharge.CustNum
                    where noKeyword || (custName != null && custName.Contains(keyword!))
                        || (custNum != null && custNum.Contains(keyword!))
                    orderby recharge.TradeTime descending, recharge.RechargeId descending
                    select new RechargeRow(recharge.TradeTime, custName, custNum, customer.PsnTypeName,
                        customer.OrgFullName ?? recharge.OrgFullName, recharge.TradeType,
                        recharge.RechargeState, recharge.Amount);
        return query.PageQuery(pageIndex, pageSize);
    }

    // 按姓名或工号查找在用人员，返回个人看板的候选列表。
    public List<PersonOption> QueryPersonnel(string? keyword)
    {
        bool noKeyword = string.IsNullOrEmpty(keyword);
        // 工号完全匹配的项排最前，最多回传 25 条候选。
        var query = from row in db.Customers.AsNoTracking()
                    where !row.DelFlag && (row.CustState ?? 1) == 1
                        && (noKeyword || (row.CustName != null && row.CustName.Contains(keyword!))
                            || (row.CustNum != null && row.CustNum.Contains(keyword!)))
                    orderby row.CustNum == keyword descending, row.CustNum, row.CustId
                    select new PersonOption(row.CustId, row.CustName, row.CustNum, row.OrgFullName);
        return query.Take(25).ToList();
    }

    // 从人员档案读取指定人员的两个钱包余额。
    public WalletView? QueryWalletBalances(long custId)
    {
        var query = from row in db.Customers.AsNoTracking()
                    where row.CustId == custId && !row.DelFlag && (row.CustState ?? 1) == 1
                    select new WalletView(row.WalletBal, row.SubsidyBal);
        return query.SingleOrDefault();
    }

    // 读取各同步模块的最近成功时间和失败标记，供页面显示。
    public List<ModuleSyncStatus> QueryModuleSyncStatus()
    {
        var query = from row in db.SyncStates.AsNoTracking()
                    where !row.DelFlag
                    select new ModuleSyncStatus(row.Dataset, row.LastSuccess, row.LastError != null);
        return query.ToList();
    }

    // 从人员档案按组织 ID 去重，生成餐补核对的组织筛选项。
    public List<OrgOption> QueryOrgOptions()
    {
        var query = from row in db.Customers.AsNoTracking()
                    where !row.DelFlag && row.OrgId != null && row.CustId != CanteenCustomer.BuiltInVisitorCustId
                    group row.OrgFullName by row.OrgId into names
                    orderby names.Max()
                    select new OrgOption(names.Key!, names.Max());
        return query.ToList();
    }

    // 从设备列表提取所属地点，作为设备页的食堂和超市筛选项。
    public List<CanteenOption> QueryDeviceCanteens()
    {
        var query = from row in db.Devices.AsNoTracking()
                    where !row.DelFlag && row.CanteenId != null && row.CanteenName != null
                    group row.CanteenName by row.CanteenId into names
                    orderby names.Max()
                    select new CanteenOption(names.Key!, names.Max());
        return query.ToList();
    }

    // 按名称或编号、地点和通讯状态查询设备，并分页返回。
    public PageResult<DeviceStatusRow> PageQueryDeviceStatus(DateTime fresh, string? keyword, string? canteenId,
        string? communicationStatusFilter, int pageIndex, int pageSize)
    {
        bool noKeyword = string.IsNullOrEmpty(keyword);
        bool anyCanteen = string.IsNullOrEmpty(canteenId);
        bool anyState = string.IsNullOrEmpty(communicationStatusFilter);
        // 只有采集时间在有效期内才显示在线或离线，其余情况归为状态未知。
        var query = from row in db.Devices.AsNoTracking()
                    where !row.DelFlag && (anyCanteen || row.CanteenId == canteenId)
                        && (noKeyword || (row.DeviceName != null && row.DeviceName.Contains(keyword!))
                            || (row.DeviceNum != null && row.DeviceNum.Contains(keyword!)))
                    let communicationStatus = row.SampledAt >= fresh && row.OnlineState == 1 ? "在线"
                        : row.SampledAt >= fresh && row.OnlineState == 2 ? "离线" : "状态未知"
                    where anyState || communicationStatus == communicationStatusFilter
                    orderby row.DeviceName, row.DeviceId
                    select new DeviceStatusRow(row.DeviceName, row.DeviceNum, row.CanteenName,
                        row.ShopstallName, communicationStatus, row.SampledAt);
        return query.PageQuery(pageIndex, pageSize);
    }

    // 按单汇总的退款。OrdId 是原订单编号，RefundAmount 是累计退款金额，单位为分。
    private record OrderRefundAmount(string OrdId, long RefundAmount);
}
