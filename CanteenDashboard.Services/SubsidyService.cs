using System.Globalization;
using CanteenDashboard.Data;

namespace CanteenDashboard.Services;

// 餐补列表响应。Page 是分页数据，Covered 表示订单是否覆盖整月，Month 是归属月份，ConfirmedAt 是已有的确认时间。
public record SubsidyResult(PageResult<SubsidyRow> Page, bool Covered, string Month, DateTime? ConfirmedAt);

// 管理餐补预览、确认、历史和类别日标准。
public class SubsidyService
{
    // 独立看板直接进入页面，确认及设置时统一将录入人标记为看板。
    private const string Operator = "看板";
    // 同一服务进程内串行确认，避免两次点击一同写入同月结果。
    private static readonly object ConfirmationLock = new object();
    // 餐补服务用于查询就餐信息、读取标准和保存确认结果的数据仓库。
    private readonly SubsidyRepository repository;

    // 接收负责查询就餐天数和保存餐补结果的数据仓储。
    public SubsidyService(SubsidyRepository repository)
    {
        this.repository = repository;
    }

    // 按页面模式选择查历史快照，或计算上月核对预览。
    public SubsidyResult Query(string? month, string? keyword, string? orgId, bool history,
        int pageIndex, int pageSize)
    {
        // 历史查询直接读当时确认的快照，因此日标准后来改变也不会影响旧结果。
        if (history)
        {
            if (!DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw new ArgumentException("请选择有效的补贴月份。");
            var confirmedAt = repository.LastConfirmedAt(month!);
            var rows = repository.History(month!, keyword, orgId, pageIndex, pageSize);
            return new SubsidyResult(rows, false, month!, confirmedAt);
        }

        // 上月核对按北京时间确定月份。页面查询只计算和展示。
        var previous = SiteClock.PreviousMonth();
        var monthKey = previous.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var preview = repository.Preview(previous, keyword, orgId, pageIndex, pageSize);
        Calculate(preview.Result);
        var covered = repository.CoversMonth(previous);
        return new SubsidyResult(preview, covered, monthKey, null);
    }

    // 检查上月数据是否完整，重新计算全月并保存核对结果。
    public void Confirm(string monthKey)
    {
        lock (ConfirmationLock)
        {
            var previous = SiteClock.PreviousMonth();
            // 页面长时间打开可能遇到跨月，这里再次校验提交的月份。
            if (monthKey != previous.ToString("yyyy-MM", CultureInfo.InvariantCulture))
                throw new ArgumentException("核对月份已变更，请重新查询后确认。");
            if (!repository.CoversMonth(previous))
                throw new ArgumentException("上月就餐记录尚未完整入库。");

            // 确认保存整月人员结果，页面当前的分页和筛选只影响展示。
            var rows = repository.PreviewAll(previous);
            Calculate(rows);
            repository.SaveHistory(monthKey, rows, Operator, SiteClock.Now);
        }
    }

    // 为每条人员记录套用类别日标准，计算暂算应上卡金额。
    private void Calculate(List<SubsidyRow> rows)
    {
        var rates = repository.RateValues();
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
    public List<OrgOption> HistoryOrganizations(string month)
    {
        return repository.HistoryOrganizations(month);
    }

    // 读取当前人员类别及对应日标准。
    public List<RateRow> Rates()
    {
        return repository.Rates();
    }

    // 校验日标准列表，并写入各类别的设置。
    public void SaveRates(List<RateInput> rates)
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
        var available = repository.Rates();
        var categoryIds = (from row in available select row.PsnType).ToHashSet();
        if (!submittedIds.IsSubsetOf(categoryIds))
            throw new ArgumentException("人员类别已变更，请重新查询。");
        repository.SaveRates(rates, Operator);
    }
}
