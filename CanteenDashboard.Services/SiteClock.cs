namespace CanteenDashboard.Services;

// 集中处理看板使用的北京时间。
public static class SiteClock
{
    // 获取当前北京时间，避免随服务器本地时区变化。
    public static DateTime Now
    {
        get
        {
            return DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime;
        }
    }

    // 取得上月第一天，用作餐补所属月份的起点。
    public static DateTime PreviousMonth()
    {
        var today = Now;
        return new DateTime(today.Year, today.Month, 1).AddMonths(-1);
    }
}
