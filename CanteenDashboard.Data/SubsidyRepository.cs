using System.Text.Json.Serialization;
using CanteenDashboard.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CanteenDashboard.Data;

// 餐补预览和历史列表共用的返回模型，Rate 和 Amount 都以分为单位。
public class SubsidyReconciliationRow
{
    // 人员 ID，用来关联餐补结果。发给浏览器时转成字符串，避免 64 位 ID 丢失精度。
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public long CustId { get; set; }
    // 核对列表中的人员姓名，用于展示和筛选。
    public string? CustName { get; set; }
    // 核对列表中的人员工号，用于展示和筛选。
    public string? CustNum { get; set; }
    // 人员类别编号，用来查找日补贴标准。
    public int? PsnType { get; set; }
    // 人员类别名称，供核对列表显示。
    public string? PsnTypeName { get; set; }
    // 所属组织编号，用于按组织筛选。
    public string? OrgId { get; set; }
    // 所属组织的完整名称，供核对列表显示。
    public string? OrgFullName { get; set; }
    // 本月去重后的就餐天数。同一天多笔有效订单只计一天。
    public int MealDays { get; set; }
    // 预览时返回两种来源，历史只使用确认时保存的实际天数。
    public decimal? AttendanceLeaveDays { get; set; }
    public decimal? ManualLeaveDays { get; set; }
    // 实际用于扣减的天数。两种来源都为空时，金额计算按 0 天处理。
    public decimal? LeaveDays { get; set; }
    // 本次计算采用的日补贴标准，单位为分/天。
    public long? Rate { get; set; }
    // 按就餐天数和请假天数计算的应上卡金额，单位为分。
    public long? Amount { get; set; }
}

// 餐补标准列表的一行。PsnType 是类别编号，PsnTypeName 是类别名称，Rate 是日标准，单位为分/天。
public record SubsidyRateRow(string PsnType, string? PsnTypeName, long? Rate);
// 保存餐补标准时页面传入的一项。PsnType 指定人员类别，Rate 为空时清除该类别的日标准。
public record SubsidyRateInput(string PsnType, long? Rate);

public class SubsidyRepository
{
    // 餐补仓库访问人员档案、补贴标准和历史记录的数据库上下文。
    private readonly DashboardDbContext db;
    // 复用看板仓库的已支付订单查询，作为统计就餐天数的基础。
    private readonly DashboardRepository dashboard;

    // 接收数据库上下文和公共订单查询仓库。
    public SubsidyRepository(DashboardDbContext db, DashboardRepository dashboard)
    {
        this.db = db;
        this.dashboard = dashboard;
    }

    // 判断订单同步覆盖范围是否包含整个月，用来提示餐补数据是否齐全。
    public bool OrdersCoverMonth(DateTime month)
    {
        // 用下月第一天减 1 秒，得到本月最后一秒。
        var last = month.AddMonths(1).AddSeconds(-1);
        var orders = from row in db.SyncStates
                     where row.Dataset == "orders" && row.CoveredFrom <= month && row.Cutoff >= last
                     select row;
        return orders.Any();
    }

    // 查询可参与餐补核对的人员，排除内置游客。
    private IQueryable<CanteenCustomer> QuerySubsidyCustomers()
    {
        return from row in db.Customers.AsNoTracking()
               where !row.DelFlag && (row.CustState ?? 1) == 1
                   && row.CustId != CanteenCustomer.BuiltInVisitorCustId
               select row;
    }

    // 查询指定月份生效的餐补历史，排除旧记录里的内置游客。
    private IQueryable<CanteenSubsidyHistory> QuerySubsidyHistory(string month)
    {
        return from row in db.SubsidyHistory.AsNoTracking()
               where row.Month == month && !row.DelFlag && row.CustId != CanteenCustomer.BuiltInVisitorCustId
               select row;
    }

    // 读取这个月份最新的确认时间。还没有确认记录时返回空值。
    public DateTime? GetSubsidyConfirmedAt(string month)
    {
        var dates = from row in QuerySubsidyHistory(month)
                    select (DateTime?)row.ConfirmedAt;
        return dates.Max();
    }

    // 手工编辑只修改人工值。清空时保留整行，以便沿用当前或后续同步的考勤。
    public void UpdateManualLeaveDays(string month, long custId, decimal? leaveDays, string login)
    {
        if (!QuerySubsidyCustomers().Any(customer => customer.CustId == custId))
            throw new ArgumentException("该人员已不在核对名单中，请重新查询。");

        var leave = db.SubsidyLeaves.Find(month, custId);
        if (leave == null)
        {
            if (!leaveDays.HasValue) return;
            leave = new CanteenSubsidyLeave { Month = month, CustId = custId };
            db.SubsidyLeaves.Add(leave);
        }
        leave.ManualLeaveDays = leaveDays;
        leave.DelFlag = false;
        leave.InputStaId = login;
        leave.InputStaName = login;
    }

    // 预览和确认共用同一查询，就餐天数只从订单统计，请假按人员和月份匹配。
    private IQueryable<SubsidyReconciliationRow> BuildSubsidyPreview(DateTime month)
    {
        var nextMonth = month.AddMonths(1);
        var monthKey = month.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        var leaves = from row in db.SubsidyLeaves.AsNoTracking()
                     where row.Month == monthKey && !row.DelFlag
                     select row;
        // 按人汇总去重后的就餐日期。同一天多笔订单只计一天，类型 2 的超市订单不计入。
        var mealDays = from order in dashboard.QueryPaidOrders()
                       where order.CustId != null && order.CustId != CanteenCustomer.BuiltInVisitorCustId && order.OrdType != 2
                           && order.OrderDate >= month && order.OrderDate < nextMonth
                       group order.OrderDate by order.CustId into dates
                       select new CustomerMealDayCount { CustId = dates.Key, MealDays = dates.Distinct().Count() };
        // 以在用人员档案作为名单，左连接就餐结果，确保零单人员也能进入预览。
        return from customer in QuerySubsidyCustomers()
               join consumed in mealDays on customer.CustId equals consumed.CustId into days
               from consumed in days.DefaultIfEmpty()
               join leave in leaves on customer.CustId equals leave.CustId into monthlyLeaves
               from leave in monthlyLeaves.DefaultIfEmpty()
               select new SubsidyReconciliationRow
               {
                   CustId = customer.CustId, CustName = customer.CustName, CustNum = customer.CustNum,
                   PsnType = customer.PsnType, PsnTypeName = customer.PsnTypeName,
                   OrgId = customer.OrgId, OrgFullName = customer.OrgFullName,
                   // 未匹配到订单时，就餐天数为 0。
                   MealDays = consumed.MealDays ?? 0,
                   AttendanceLeaveDays = leave.AttendanceLeaveDays,
                   ManualLeaveDays = leave.ManualLeaveDays,
                   // 人工填 0 同样优先，只有 null 才使用考勤值。
                   LeaveDays = leave.ManualLeaveDays ?? leave.AttendanceLeaveDays
               };
    }

    // 按组织、姓名或工号筛选餐补结果，并给分页确定排序。
    private static IOrderedQueryable<SubsidyReconciliationRow> FilterAndSortSubsidies(
        IQueryable<SubsidyReconciliationRow> query, string? keyword, string? orgId)
    {
        bool anyOrganization = string.IsNullOrEmpty(orgId);
        bool noKeyword = string.IsNullOrEmpty(keyword);
        return from row in query
               where (anyOrganization || row.OrgId == orgId)
                   && (noKeyword || (row.CustName != null && row.CustName.Contains(keyword!))
                       || (row.CustNum != null && row.CustNum.Contains(keyword!)))
               orderby row.MealDays descending, row.CustNum, row.CustId
               select row;
    }

    // 返回仍按当前数据计算的餐补预览页。
    public PageResult<SubsidyReconciliationRow> PageQuerySubsidyPreview(DateTime month, string? keyword, string? orgId,
        int pageIndex, int pageSize)
    {
        return FilterAndSortSubsidies(BuildSubsidyPreview(month), keyword, orgId).PageQuery(pageIndex, pageSize);
    }

    // 读取本月预览的全部人员，确认时使用完整名单。
    public List<SubsidyReconciliationRow> QuerySubsidyPreview(DateTime month)
    {
        return BuildSubsidyPreview(month).ToList();
    }

    // 查询已保存的餐补历史，使用确认时记录的人员信息、标准和金额。
    public PageResult<SubsidyReconciliationRow> PageQuerySubsidyHistory(string month, string? keyword, string? orgId,
        int pageIndex, int pageSize)
    {
        var query = from row in QuerySubsidyHistory(month)
                    select new SubsidyReconciliationRow
                    {
                        CustId = row.CustId, CustName = row.CustName, CustNum = row.CustNum,
                        PsnType = row.PsnType, PsnTypeName = row.PsnTypeName, OrgId = row.OrgId,
                        OrgFullName = row.OrgFullName, MealDays = row.MealDays, LeaveDays = row.LeaveDays,
                        Rate = row.Rate, Amount = row.Amount
                    };
        return FilterAndSortSubsidies(query, keyword, orgId).PageQuery(pageIndex, pageSize);
    }

    // 从所选月的历史记录中提取组织下拉选项。
    public List<OrgOption> QuerySubsidyHistoryOrgs(string month)
    {
        var query = from row in QuerySubsidyHistory(month)
                    where row.OrgId != null
                    group row.OrgFullName by row.OrgId into names
                    orderby names.Max()
                    select new OrgOption(names.Key!, names.Max());
        return query.ToList();
    }

    // 读取当前有效的补贴标准，用类别 ID 作为字典键。
    public Dictionary<string, long> GetSubsidyRateMap()
    {
        var query = from row in db.SubsidyRates.AsNoTracking()
                    where !row.DelFlag
                    select row;
        var values = new Dictionary<string, long>();
        foreach (var row in query)
        {
            values.Add(row.PsnType, row.Rate);
        }
        return values;
    }

    // 列出在用人员档案中的类别及其当前日补贴标准。
    public List<SubsidyRateRow> QuerySubsidyRates()
    {
        var query = from row in QuerySubsidyCustomers()
                    where row.PsnType != null
                    group row.PsnTypeName by row.PsnType!.Value into names
                    orderby names.Max()
                    select new PersonnelCategoryOption(names.Key, names.Max());
        var categories = query.ToList();
        var values = GetSubsidyRateMap();
        var result = new List<SubsidyRateRow>();
        foreach (var category in categories)
        {
            // 类别编号转为字符串，用于匹配标准表的主键。未设置标准时返回空值。
            var psnType = category.PsnType.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long? amount = values.TryGetValue(psnType, out var rate) ? rate : null;
            result.Add(new SubsidyRateRow(psnType, category.PsnTypeName, amount));
        }
        return result;
    }

    // 新增、更新或清除人员类别当前使用的日补贴标准。
    public void UpdateSubsidyRates(List<SubsidyRateInput> inputs, string login)
    {
        var saved = new Dictionary<string, CanteenSubsidyRate>();
        foreach (var rate in db.SubsidyRates)
        {
            saved.Add(rate.PsnType, rate);
        }
        foreach (var item in inputs)
        {
            if (!saved.TryGetValue(item.PsnType, out var rate))
            {
                if (!item.Rate.HasValue) continue;
                rate = new CanteenSubsidyRate { PsnType = item.PsnType };
                db.SubsidyRates.Add(rate);
            }
            // 输入留空时标记已有标准为删除，有金额时恢复为有效。
            if (item.Rate.HasValue) rate.Rate = item.Rate.Value;
            rate.DelFlag = !item.Rate.HasValue;
            rate.InputStaId = login;
            rate.InputStaName = login;
        }
    }

    // 将指定月份的旧核对结果标记为待删除。
    public void DeleteSubsidyHistory(string month)
    {
        var previous = from row in db.SubsidyHistory
                       where row.Month == month
                       select row;
        db.SubsidyHistory.RemoveRange(previous);
    }

    // 按人员添加本次确认的餐补历史记录。
    public void AddSubsidyHistory(string month, List<SubsidyReconciliationRow> rows, string login, DateTime now)
    {
        foreach (var row in rows)
        {
            // 保存本次确认时的人员信息、就餐情况和计算结果。
            db.SubsidyHistory.Add(new CanteenSubsidyHistory
            {
                Month = month,
                CustId = row.CustId,
                CustName = row.CustName,
                CustNum = row.CustNum,
                PsnType = row.PsnType,
                PsnTypeName = row.PsnTypeName,
                OrgId = row.OrgId,
                OrgFullName = row.OrgFullName,
                MealDays = row.MealDays,
                LeaveDays = row.LeaveDays,
                Rate = row.Rate,
                Amount = row.Amount,
                ConfirmedAt = now,
                InputStaId = login,
                InputStaName = login,
                DelFlag = false
            });
        }
    }

    // 每个人在统计月份内去重后的就餐天数。
    private class CustomerMealDayCount
    {
        // 按人分组得到的人员 ID，用于关联人员档案。
        public long? CustId { get; set; }
        // 这个人员去重后的就餐天数，左连接无匹配时由预览按 0 天显示。
        public int? MealDays { get; set; }
    }

    // 从在用人员档案汇总的类别选项。PsnType 是类别编号，PsnTypeName 是类别名称。
    private record PersonnelCategoryOption(int PsnType, string? PsnTypeName);
}
