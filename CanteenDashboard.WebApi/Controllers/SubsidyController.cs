using CanteenDashboard.Data;
using CanteenDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace CanteenDashboard.WebApi.Controllers;

// 提供上月核对、餐补历史和标准设置接口。
[ApiController]
[Route("api/dashboard/subsidy")]
public class SubsidyController : ControllerBase
{
    // 负责餐补预览、历史查询和确认保存的业务服务。
    private readonly SubsidyService subsidy;

    // 接收餐补业务服务，Controller 只处理参数和返回结果。
    public SubsidyController(SubsidyService subsidy)
    {
        this.subsidy = subsidy;
    }

    // 查询历史组织和确认核对都需要补贴归属月份。
    public record SubsidyMonthRequest(string Month);
    // 沿用 leaveDays 参数写入人工值，null 表示恢复使用考勤天数。
    public record ManualLeaveDaysRequest(string Month, long? CustId, decimal? LeaveDays);
    // 接收页面编辑过的人员类别和日补贴金额。
    public record SubsidyRatesRequest(List<SubsidyRateInput> Rates);

    // 根据 History 参数选择查询上月核对或已保存的历史。
    [HttpPost("query-reconciliation-records")]
    public IActionResult PageQuerySubsidy([FromBody] DashboardFilter filter)
    {
        try
        {
            return Ok(subsidy.PageQuerySubsidy(filter.Month, filter.TrimmedKeyword, filter.OrgId,
                filter.History, filter.PageIndex, filter.PageSize));
        }
        catch (ArgumentException error)
        {
            // 把业务校验失败转成页面能显示的提示。
            return BadRequest(new ErrorResponse(error.Message));
        }
    }

    // 从所选月份的历史快照中取组织选项。
    [HttpPost("query-history-organization-options")]
    public IActionResult QuerySubsidyHistoryOrgs([FromBody] SubsidyMonthRequest input)
    {
        var organizations = subsidy.QuerySubsidyHistoryOrgs(input.Month);
        return Ok(organizations);
    }

    // 保存上月单个人员的请假天数。
    [HttpPost("save-leave-days")]
    public IActionResult SaveManualLeaveDays([FromBody] ManualLeaveDaysRequest input)
    {
        try
        {
            subsidy.SaveManualLeaveDays(input.Month, input.CustId, input.LeaveDays);
            return NoContent();
        }
        catch (ArgumentException error)
        {
            return BadRequest(new ErrorResponse(error.Message));
        }
    }

    // 确认上月核对并保存快照，成功时返回 204。
    [HttpPost("confirm-reconciliation")]
    public IActionResult ConfirmMonthlySubsidy([FromBody] SubsidyMonthRequest input)
    {
        try
        {
            subsidy.ConfirmMonthlySubsidy(input.Month);
            return NoContent();
        }
        catch (ArgumentException error)
        {
            return BadRequest(new ErrorResponse(error.Message));
        }
    }

    // 读取可设置的人员类别和日标准。
    [HttpPost("query-rates")]
    public IActionResult QuerySubsidyRates()
    {
        var rates = subsidy.QuerySubsidyRates();
        return Ok(rates);
    }

    // 保存页面提交的日标准，金额以分为单位。
    [HttpPost("save-rates")]
    public IActionResult SaveSubsidyRates([FromBody] SubsidyRatesRequest input)
    {
        try
        {
            subsidy.SaveSubsidyRates(input.Rates);
            return NoContent();
        }
        catch (ArgumentException error)
        {
            return BadRequest(new ErrorResponse(error.Message));
        }
    }
}
