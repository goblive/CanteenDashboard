namespace CanteenDashboard.WebApi;

// 返回给页面的错误信息。页面读取 message 显示提示。
public record ErrorResponse(string Message);
