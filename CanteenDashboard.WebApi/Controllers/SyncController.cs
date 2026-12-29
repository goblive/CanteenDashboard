using CanteenDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace CanteenDashboard.WebApi.Controllers;

// 提供手动同步的模块列表和执行入口。
[ApiController]
[Route("api/dashboard/sync")]
public class SyncController : ControllerBase
{
    // 列出同步弹窗可勾选的模块。
    [HttpPost("query-available-modules")]
    public IActionResult QuerySyncModules()
    {
        return Ok(SyncService.Modules);
    }

    // 从请求体读取模块编号数组，去重后执行同步并返回结果。
    [HttpPost("run-selected-modules")]
    public IActionResult RunSelectedSyncModules([FromBody] HashSet<string> modules, [FromServices] SyncService sync)
    {
        try
        {
            // 返回空值表示已有同步任务在运行。
            var results = sync.RunSelectedSyncModules(modules);
            return results == null ? Conflict(new ErrorResponse("已有同步正在运行。")) : Ok(results);
        }
        catch (ArgumentException error)
        {
            return BadRequest(new ErrorResponse(error.Message));
        }
    }
}
