namespace CanteenDashboard.Services;

// B 网 Open 接口的相对路径。网关地址由 Open:BaseUrl 配置。
internal static class OpenEndpoints
{
    // 按支付时间分页拉取消费订单，订单可以带随单返回的菜品明细。
    public const string Orders = "leopen/order/flow/query";

    // 分页拉取退款记录，用原订单编号将退款金额关联到消费订单。
    public const string Refunds = "leopen/order/flow/refund/query";

    // 按订单编号查原订单，供退款同步时补齐订单资料。
    public const string OrderDetail = "leopen/order/detail/query";

    // 分页拉取个人充值和餐补流水，包含已退款或已撤销的充值单。
    public const string Recharges = "leopen/account/flow/query";

    // 分页拉取人员资料。首次拉全量，后续按时间范围拉取更新。
    public const string Customers = "leopen/customer/query";

    // 按人员 ID 分批分页查询个人钱包、补贴钱包和红包余额。
    public const string Balances = "leopen/account/balance/query/page";

    // 分页拉取消费设备通讯状态，以及设备所属食堂、超市和档口。
    public const string Devices = "leopen/dashboard/device-status/query";
}
