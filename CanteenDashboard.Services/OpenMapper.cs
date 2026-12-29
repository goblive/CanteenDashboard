using System.Globalization;
using System.Text.Json;
using CanteenDashboard.Data;
using CanteenDashboard.Data.Entities;

namespace CanteenDashboard.Services;

// 读取 B 网 Open 字段并填入同名实体属性。
internal static class OpenMapper
{
    // 转换一条人员资料，包含工号、组织、人员类别和卡状态。
    public static CanteenCustomer MapCustomerProfile(JsonElement item)
    {
        return new CanteenCustomer
        {
            // CustId 是 Open 返回的 64 位人员 ID，CustNum 是人员编号。
            CustId = item.RequiredLong("custId"),
            CustThirdId = item.Text("custThirdId"),
            CustNum = item.Text("custNum"),
            CustName = item.Text("custName"),
            OrgFullName = item.Text("orgFullName"),
            OrgId = item.Text("orgId"),
            OrgNum = item.Text("orgNum"),
            Mobile = item.Text("mobile"),
            IdCard = item.Text("idCard"),
            PsnType = ReadOptionalInt(item, "psnType"),
            PsnTypeName = item.Text("psnTypeName"),
            CustState = ReadOptionalInt(item, "custState"),
            AccStatus = ReadOptionalInt(item, "accStatus"),
            SerialNum = item.Text("serialNum"),
            CardStatus = ReadOptionalInt(item, "cardStatus"),
            EndDate = ReadOptionalOpenTime(item, "endDate"),
            Uptime = ReadOptionalOpenTime(item, "uptime")
        };
    }

    // 转换一条钱包余额，按人员 ID 匹配本地人员档案。
    public static WalletBalance MapWalletBalance(JsonElement item)
    {
        return new WalletBalance(item.RequiredLong("custId"), ReadOptionalLong(item, "walletBal"),
            ReadOptionalLong(item, "subsidyBal"), ReadOptionalLong(item, "redEnvelope"),
            ReadOptionalInt(item, "accStatus"));
    }

    // 转换一笔支付订单，保留接口返回的食堂、档口和金额。
    public static CanteenOrder MapConsumptionOrder(JsonElement item)
    {
        var paymentTime = ParseOpenTimestamp(item.Required("payTime"));
        return new CanteenOrder
        {
            OrdId = item.Required("ordId"),
            CustId = ReadOptionalLong(item, "custId"),
            CustName = item.Text("custName"),
            CustNum = item.Text("custNum"),
            OrgFullName = item.Text("orgFullName"),
            OrgId = item.Text("orgId"),
            // 食堂和档口直接取订单中的字段，字段未返回时保留空值。
            CanteenId = item.Text("canteenId"),
            CanteenName = item.Text("canteenName"),
            ShopstallId = item.Text("shopstallId"),
            ShopstallName = item.Text("shopstallName"),
            IntervalName = item.Text("intervalName"),
            PayTime = paymentTime,
            // 优先使用订单的就餐日期。缺失时取付款当天。
            OrderDate = (ReadOptionalOpenTime(item, "orderDate") ?? paymentTime).Date,
            OrdType = checked((int)item.RequiredLong("ordType")),
            PayState = checked((int)item.RequiredLong("payState")),
            TotalAmount = ReadOptionalLong(item, "totalAmount"),
            RealAmount = item.RequiredLong("realAmount"),
            RefundAmount = ReadOptionalLong(item, "refundTotalAmount"),
            // 把菜品数组转换成看板列表直接展示的文字。
            DetailList = FormatOrderDishes(item)
        };
    }

    // 转换一笔退款，并通过原订单 ID 关联消费订单。
    public static CanteenRefund MapRefundRecord(JsonElement item)
    {
        return new CanteenRefund
        {
            RefundOrdId = item.Required("refundOrdId"),
            OrdId = item.Required("ordId"),
            CustId = ReadOptionalLong(item, "custId"),
            CustName = item.Text("custName"),
            CustNum = item.Text("custNum"),
            ApplyTime = ParseOpenTimestamp(item.Required("applyTime")),
            RefundAmount = item.RequiredLong("realAmount")
        };
    }

    // 转换一笔入账记录，保留充值类别、入账状态和金额。
    public static CanteenRecharge MapRechargeRecord(JsonElement item)
    {
        return new CanteenRecharge
        {
            RechargeId = item.Required("rechargeId"),
            CustId = ReadOptionalLong(item, "custId"),
            CustName = item.Text("custName"),
            CustNum = item.Text("custNum"),
            OrgFullName = item.Text("orgFullName"),
            OrgId = item.Text("orgId"),
            TradeTime = ParseOpenTimestamp(item.Required("tradeTime")),
            TradeType = checked((int)item.RequiredLong("tradeType")),
            RechargeState = checked((int)item.RequiredLong("rechargeState")),
            Amount = item.RequiredLong("amount")
        };
    }

    // 转换设备状态。一台设备按接口返回的单一食堂和档口关联。
    public static CanteenDevice MapDeviceStatus(JsonElement item, DateTime sampled)
    {
        var canteen = ReadSingleDeviceLocation(item, "canteens");
        var stall = ReadSingleDeviceLocation(item, "stalls");
        return new CanteenDevice
        {
            DeviceId = item.Required("deviceId"),
            DeviceNum = item.Text("deviceNum"),
            DeviceName = item.Text("deviceName"),
            DeviceType = item.Text("deviceType"),
            OnlineState = ReadOptionalInt(item, "onlineState"),
            SampledAt = sampled,
            CanteenId = canteen?.Text("canteenId"),
            CanteenName = canteen?.Text("canteenName"),
            ShopstallId = stall?.Text("stallId"),
            ShopstallName = stall?.Text("stallName")
        };
    }

    // 取位置数组里唯一一个对象。空数组或多个位置时留空。
    private static JsonElement? ReadSingleDeviceLocation(JsonElement item, string name)
    {
        if (item.TryGetProperty(name, out var locations) && locations.ValueKind == JsonValueKind.Array
            && locations.GetArrayLength() == 1 && locations[0].ValueKind == JsonValueKind.Object)
            return locations[0];
        return null;
    }

    // 将菜品数组转换成以逗号分隔的「菜名*数量」文本。
    private static string? FormatOrderDishes(JsonElement order)
    {
        // 返回 null 表示接口没有给明细。同步更新订单时可以沿用已有菜品。
        if (!order.TryGetProperty("detailList", out var list) || list.ValueKind == JsonValueKind.Null) return null;
        if (list.ValueKind != JsonValueKind.Array) throw new InvalidDataException("订单菜品不是列表。");

        var dishes = new List<string>();
        foreach (var item in list.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var name = item.Text("goodsDishesName");
            if (name == null) continue;
            if (decimal.TryParse(item.Text("quantity"), NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity))
            {
                // 称重销售显示克，其他商品沿用接口提供的单位。
                var unit = item.Text("salesMode") == "2" ? "克" : item.Text("unitName");
                name += "*" + quantity.ToString("0.########", CultureInfo.InvariantCulture) + unit;
            }
            dishes.Add(name);
        }
        return string.Join(",", dishes);
    }

    // 读取可选的 64 位整数字段。
    public static long? ReadOptionalLong(JsonElement item, string name)
    {
        return item.Text(name) == null ? null : item.RequiredLong(name);
    }

    // 读取可选整数。checked 会在数值超过 int 范围时明确报错。
    public static int? ReadOptionalInt(JsonElement item, string name)
    {
        return checked((int?)ReadOptionalLong(item, name));
    }

    // 读取可选时间字段，允许接口省略时间。
    private static DateTime? ReadOptionalOpenTime(JsonElement item, string name)
    {
        var value = item.Text(name);
        return value == null ? null : ParseOpenTimestamp(value);
    }

    // 按 Open 回包的时间格式读取日期，并统一处理带时区的时间。
    public static DateTime ParseOpenTimestamp(string text)
    {
        // 无时区的时间沿用接口给出的日期和时刻。带时区的时间换成北京时间。
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
            && date.Kind == DateTimeKind.Unspecified)
            return date;
        return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture).ToOffset(TimeSpan.FromHours(8)).DateTime;
    }
}
