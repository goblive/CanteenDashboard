using CanteenDashboard.Data;
using CanteenDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace CanteenDashboard.WebApi.Controllers;

// 负责接收看板查询请求，数据查询交给 DashboardService。
[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    // 处理看板查询的业务服务，由 ASP.NET Core 在构造控制器时传入。
    private readonly DashboardService dashboard;

    // 接收程序启动时注册的看板业务服务。
    public DashboardController(DashboardService dashboard)
    {
        this.dashboard = dashboard;
    }

    // 返回北京时间对应的今天日期和各模块的最后同步时间。
    [HttpPost("query-dashboard-status")]
    public IActionResult QueryDashboardStatus()
    {
        var sync = dashboard.QueryModuleSyncStatus();
        return Ok(new DashboardStatus(SiteClock.Now.ToString("yyyy-MM-dd"), sync));
    }

    // 按日期和食堂查询消费总额、退款总额、次数以及分组汇总。
    [HttpPost("query-consumption-summary")]
    public IActionResult QueryConsumptionSummary([FromBody] DashboardFilter filter)
    {
        if (!filter.ValidRange) return InvalidDateRange();
        return Ok(dashboard.QueryConsumptionSummary(filter.FirstDay, filter.LastSecond, filter.CanteenId));
    }

    // 从所选日期内的订单中获取管理者看板的食堂下拉选项。
    [HttpPost("query-order-canteens")]
    public IActionResult QueryOrderCanteens([FromBody] DashboardFilter filter)
    {
        if (!filter.ValidRange) return InvalidDateRange();
        return Ok(dashboard.QueryOrderCanteens(filter.FirstDay, filter.LastSecond, null));
    }

    // 分页查询管理者消费明细，可按人员和食堂筛选。
    [HttpPost("query-consumption-records")]
    public IActionResult PageQueryConsumption([FromBody] DashboardFilter filter)
    {
        if (!filter.ValidRange) return InvalidDateRange();
        return Ok(dashboard.PageQueryConsumption(filter.FirstDay, filter.LastSecond, filter.CanteenId, null,
            filter.TrimmedKeyword, filter.PageIndex, filter.PageSize));
    }

    // 分页查询管理者充值记录，可按人员和入账类型筛选。
    [HttpPost("query-recharge-records")]
    public IActionResult PageQueryRecharge([FromBody] DashboardFilter filter)
    {
        if (!filter.ValidRange) return InvalidDateRange();
        return Ok(dashboard.PageQueryRecharge(filter.FirstDay, filter.LastSecond, null, filter.TrimmedKeyword,
            filter.GetRechargeTradeType(), filter.PageIndex, filter.PageSize));
    }

    // 按姓名或工号搜索人员，给个人看板的人员列表使用。
    [HttpPost("query-personnel")]
    public IActionResult QueryPersonnel([FromBody] DashboardFilter filter)
    {
        var people = dashboard.QueryPersonnel(filter.TrimmedKeyword);
        return Ok(people);
    }

    // 查询本地人员资料中的组织选项。
    [HttpPost("query-organization-options")]
    public IActionResult QueryOrgOptions()
    {
        var organizations = dashboard.QueryOrgOptions();
        return Ok(organizations);
    }

    // 按设备、食堂和通讯状态筛选设备列表。
    [HttpPost("query-device-status")]
    public IActionResult PageQueryDeviceStatus([FromBody] DashboardFilter filter)
    {
        var devices = dashboard.PageQueryDeviceStatus(filter.TrimmedKeyword, filter.CanteenId,
            filter.CommunicationStatus, filter.PageIndex, filter.PageSize);
        return Ok(devices);
    }

    // 从设备记录中提取设备状态页的食堂下拉选项。
    [HttpPost("query-device-canteens")]
    public IActionResult QueryDeviceCanteens()
    {
        var canteens = dashboard.QueryDeviceCanteens();
        return Ok(canteens);
    }

    // 读取选中人员的个人钱包余额和补贴钱包余额。
    [HttpPost("personal/query-wallet-balances")]
    public IActionResult QueryPersonalWallet([FromBody] DashboardFilter filter)
    {
        var custId = filter.CustId;
        if (!custId.HasValue) return InvalidCustomerSelection();
        var wallet = dashboard.QueryWalletBalances(custId.Value);
        return wallet == null ? InvalidCustomerSelection() : Ok(wallet);
    }

    // 分页查询选中人员在所选日期内的消费订单。
    [HttpPost("personal/query-consumption-records")]
    public IActionResult PageQueryPersonalConsumption([FromBody] DashboardFilter filter)
    {
        // 先校验日期，再确认人员存在。避免把空人员条件当作查询全体。
        if (!filter.ValidRange) return InvalidDateRange();
        var custId = filter.CustId;
        if (!custId.HasValue || dashboard.QueryWalletBalances(custId.Value) == null) return InvalidCustomerSelection();
        return Ok(dashboard.PageQueryConsumption(filter.FirstDay, filter.LastSecond, filter.CanteenId, custId, null,
            filter.PageIndex, filter.PageSize));
    }

    // 从这个人的订单中获取食堂下拉选项，随所选日期变化。
    [HttpPost("personal/query-order-canteens")]
    public IActionResult QueryPersonalCanteens([FromBody] DashboardFilter filter)
    {
        if (!filter.ValidRange) return InvalidDateRange();
        var custId = filter.CustId;
        if (!custId.HasValue || dashboard.QueryWalletBalances(custId.Value) == null) return InvalidCustomerSelection();
        return Ok(dashboard.QueryOrderCanteens(filter.FirstDay, filter.LastSecond, custId));
    }

    // 分页查询选中人员的个人充值和餐补到账记录。
    [HttpPost("personal/query-recharge-records")]
    public IActionResult PageQueryPersonalRecharge([FromBody] DashboardFilter filter)
    {
        if (!filter.ValidRange) return InvalidDateRange();
        var custId = filter.CustId;
        if (!custId.HasValue || dashboard.QueryWalletBalances(custId.Value) == null) return InvalidCustomerSelection();
        return Ok(dashboard.PageQueryRecharge(filter.FirstDay, filter.LastSecond, custId, null,
            filter.GetRechargeTradeType(), filter.PageIndex, filter.PageSize));
    }

    // 返回 400 并提示先选择有效人员。
    private BadRequestObjectResult InvalidCustomerSelection()
    {
        return BadRequest(new ErrorResponse("请选择有效的人员。"));
    }

    // 返回 400 并提示重新检查查询日期。
    private BadRequestObjectResult InvalidDateRange()
    {
        return BadRequest(new ErrorResponse("请检查开始日期和结束日期。"));
    }

    // 页面启动用的信息。Today 是后端按北京时间计算的今天日期，Sync 是各模块的同步摘要。
    private record DashboardStatus(string Today, List<ModuleSyncStatus> Sync);
}
