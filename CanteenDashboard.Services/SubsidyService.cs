using System.Data;
using System.Globalization;
using CanteenDashboard.Data;
using Microsoft.EntityFrameworkCore;

namespace CanteenDashboard.Services;

// 餐补列表响应。Page 是分页数据，Covered 表示订单是否覆盖整月，Month 是归属月份，ConfirmedAt 是已有的确认时间。
public record SubsidyReconciliationResult(PageResult<SubsidyReconciliationRow> Page, bool Covered,
    string Month, DateTime? ConfirmedAt);

// 管理餐补预览、确认、历史和类别日标准。
public class SubsidyService
{
    // 独立看板直接进入页面，确认及设置时统一将录入人标记为看板。
    private const string Operator = "看板";
    // 同一进程内，保存请假和确认核对依次执行。
    private static readonly object ReconciliationLock = new object();
    // 与仓库共用的数据库上下文，用于提交餐补标准和控制核对事务。
    private readonly DashboardDbContext db;
    // 查询就餐信息，处理餐补标准和历史记录。
    private readonly SubsidyRepository repository;

    // 接收本次请求的数据库上下文和餐补仓库。
    public SubsidyService(DashboardDbContext db, SubsidyRepository repository)
    {
        this.db = db;
        this.repository = repository;
    }

    // 按页面模式选择查历史快照，或计算上月核对预览。
    public SubsidyReconciliationResult PageQuerySubsidy(string? month, string? keyword,
        string? orgId, bool history, int pageIndex, int pageSize)
    {
        // 历史查询直接读当时确认的快照，因此日标准后来改变也不会影响旧结果。
        if (history)
        {
            if (!DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw new ArgumentException("请选择有效的补贴月份。");
            var confirmedAt = repository.GetSubsidyConfirmedAt(month!);
            var rows = repository.PageQuerySubsidyHistory(month!, keyword, orgId, pageIndex, pageSize);
            return new SubsidyReconciliationResult(rows, false, month!, confirmedAt);
        }

        // 上月核对按北京时间确定月份。页面查询只计算和展示。
        var previous = SiteClock.PreviousMonth();
        var monthKey = previous.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var preview = repository.PageQuerySubsidyPreview(previous, keyword, orgId, pageIndex, pageSize);
        CalculateSubsidy(preview.Result);
        var covered = repository.OrdersCoverMonth(previous);
        return new SubsidyReconciliationResult(preview, covered, monthKey, null);
    }

    // 页面可能跨月停留，保存请假和确认时都要重新核对月份。
    private static DateTime ValidateSubsidyMonth(string monthKey)
    {
        var previous = SiteClock.PreviousMonth();
        if (monthKey != previous.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            throw new ArgumentException("核对月份已变更，请重新查询。");
        return previous;
    }

    // 保存请假只影响预览，历史结果等到点击确认核对时才更新。
    public void SaveManualLeaveDays(string monthKey, long? custId, decimal? leaveDays)
    {
        lock (ReconciliationLock)
        {
            var previous = ValidateSubsidyMonth(monthKey);
            if (!custId.HasValue)
                throw new ArgumentException("请选择核对人员。");

            var maxDays = DateTime.DaysInMonth(previous.Year, previous.Month);
            if (leaveDays.HasValue && (leaveDays < 0 || leaveDays > maxDays ||
                decimal.Round(leaveDays.Value, 2) != leaveDays.Value))
                throw new ArgumentException($"请假天数应在 0 到 {maxDays} 之间，最多保留两位小数。");

            repository.UpdateManualLeaveDays(monthKey, custId.Value, leaveDays, Operator);
            db.SaveChanges();
        }
    }

    // 确认上月餐补，重新计算全员金额，并将核对结果保存到餐补历史表。
    public void ConfirmMonthlySubsidy(string monthKey)
    {
        lock (ReconciliationLock)
        {
            var previous = ValidateSubsidyMonth(monthKey);
            if (!repository.OrdersCoverMonth(previous))
                throw new ArgumentException("上月就餐记录尚未完整入库。");

            // 确认保存整月人员结果，页面当前的分页和筛选只影响展示。
            var rows = repository.QuerySubsidyPreview(previous);
            CalculateSubsidy(rows);
            // 删除和新增放在同一事务中。提交前发生异常时，释放事务会自动回滚。
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);

            // 先执行删除，避免新旧记录使用相同的月份和人员 ID。
            repository.DeleteSubsidyHistory(monthKey);
            db.SaveChanges();

            // 写入新结果，两步都成功后再提交事务。
            repository.AddSubsidyHistory(monthKey, rows, Operator, SiteClock.Now);
            db.SaveChanges();
            transaction.Commit();
        }
    }

    // 为每条人员记录套用类别日标准，计算暂算应上卡金额。
    private void CalculateSubsidy(List<SubsidyReconciliationRow> rows)
    {
        var rates = repository.GetSubsidyRateMap();
        foreach (var row in rows)
        {
            // 没有类别标准时，保留空金额供页面提示。
            if (!row.PsnType.HasValue || !rates.TryGetValue(row.PsnType.Value.ToString(CultureInfo.InvariantCulture), out var rate))
                continue;
            row.Rate = rate;
            // 扣减请假天数后最低为零。乘以日标准后，将金额四舍五入到整数分。
            var payableDays = Math.Max(0, row.MealDays - (row.LeaveDays ?? 0));
            row.Amount = (long)Math.Round(payableDays * rate, 0, MidpointRounding.AwayFromZero);
        }
    }

    // 从历史月份的确认快照查询组织筛选项。
    public List<OrgOption> QuerySubsidyHistoryOrgs(string month)
    {
        return repository.QuerySubsidyHistoryOrgs(month);
    }

    // 读取当前人员类别及对应日标准。
    public List<SubsidyRateRow> QuerySubsidyRates()
    {
        return repository.QuerySubsidyRates();
    }

    // 校验日标准列表，并写入各类别的设置。
    public void SaveSubsidyRates(List<SubsidyRateInput> rates)
    {
        if (rates.Count > 1000)
            throw new ArgumentException("请检查日标准金额。");

        var submittedIds = new HashSet<string>();
        foreach (var rate in rates)
        {
            if (rate.Rate < 0 || rate.Rate > 100000000 || !submittedIds.Add(rate.PsnType))
                throw new ArgumentException("请检查日标准金额。");
        }

        // 保存前确认类别仍存在，避免使用已经失效的页面选项。
        var available = repository.QuerySubsidyRates();
        var categoryIds = (from row in available select row.PsnType).ToHashSet();
        if (!submittedIds.IsSubsetOf(categoryIds))
            throw new ArgumentException("人员类别已变更，请重新查询。");
        repository.UpdateSubsidyRates(rates, Operator);
        db.SaveChanges();
    }
}
