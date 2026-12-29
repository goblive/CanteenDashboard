using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace CanteenDashboard.Services;

// 负责给 B 网 Open 接口签名、发送请求并读取结果。
public sealed class OpenClient
{
    // Open 拉取人员及业务列表时使用的分页大小。
    public const int PageSize = 200;
    // 复用启动时配置好的 HTTP 客户端，通过它发送 B 网 Open 请求。
    private readonly HttpClient client;
    // appId 是 Open 应用编号，secret 是仅在服务端参与签名的应用密钥。
    private readonly string appId, secret;
    // 参与签名和写入请求的 JSON 采用相同的格式。
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    // 接收已配置的 HTTP 客户端，并从本机配置读应用 ID 和密钥。
    public OpenClient(HttpClient client, IConfiguration config)
    {
        this.client = client;
        appId = config["Open:AppId"] ?? throw new InvalidOperationException("缺少 Open 应用 ID。");
        secret = config["Open:Secret"] ?? throw new InvalidOperationException("缺少 Open 密钥。");
    }
    // 请求一次 Open 接口。短暂网络错误时等待后重试一次。
    public JsonElement QueryOpenApiWithRetry(string path, Dictionary<string, object?> parameters)
    {
        try
        {
            return QueryOpenApiOnce(path, parameters);
        }
        catch (Exception error) when (IsRetryableOpenError(error))
        {
            Thread.Sleep(TimeSpan.FromSeconds(1));
            return QueryOpenApiOnce(path, parameters);
        }
    }
    // 判断异常是否适合重试，例如超时、限流或服务暂时不可用。
    private static bool IsRetryableOpenError(Exception error)
    {
        if (error is JsonException || error is OperationCanceledException) return true;
        if (error is not HttpRequestException http) return false;
        if (http.StatusCode == null) return true;

        var statusCode = (int)http.StatusCode;
        return statusCode == 408 || statusCode == 429 || statusCode >= 500;
    }
    // 按 Open 协议生成签名，发起请求并提取响应中的 data。
    private JsonElement QueryOpenApiOnce(string path, Dictionary<string, object?> parameters)
    {
        // 业务参数先按字段名排序，签名和实际发送的 content 就会使用相同的数据。
        var sorted = new SortedDictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var p in JsonSerializer.SerializeToElement(parameters).EnumerateObject())
            if (p.Value.ValueKind != JsonValueKind.Null) sorted[p.Name] = p.Value;
        var content = JsonSerializer.Serialize(sorted, Json);
        // 每次请求生成随机串和毫秒时间戳，供 B 网校验这次请求。
        var nonce = Guid.NewGuid().ToString("N");
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        var payload = $"appid={appId}&content={content}&nonce={nonce}&signtype=md5&timestamp={timestamp}&version=1.0.0&appsecret={secret}";
        // 按接口规定对签名原文求 MD5，密钥只在服务端参与计算。
        var sign = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(payload)));
        var body = new Dictionary<string, object?>
        {
            ["appid"] = appId,
            ["content"] = sorted,
            ["nonce"] = nonce,
            ["signtype"] = "md5",
            ["timestamp"] = timestamp,
            ["version"] = "1.0.0",
            ["sign"] = sign
        };
        // Send 会等待本次请求的响应。请求体使用 UTF-8 JSON。
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        using var response = client.Send(request);
        // 先检查 HTTP 是否成功，再检查 B 网返回的业务状态码。
        response.EnsureSuccessStatusCode();
        using var stream = response.Content.ReadAsStream();
        using var doc = JsonDocument.Parse(stream);
        var root = doc.RootElement;
        if (root.Text("code") != "10000") throw new InvalidDataException($"{path} 返回 {root.Text("code")} {root.Text("msg")}");
        // 复制 data 后再返回，离开方法时原始 JSON 文档会释放。
        return root.GetProperty("data").Clone();
    }
    // 逐页拉取数据。每页用 map 将 JSON 转成业务对象，全部拉完后返回列表。
    public List<T> ReadAllOpenPages<T>(string path, string listName, Dictionary<string, object?> filter, Func<JsonElement, T> map)
    {
        var result = new List<T>();
        long? expected = null;
        for (int page = 1; ; page++)
        {
            // 保留业务筛选条件，只更新当前页码和每页条数。
            filter["pageNum"] = page;
            filter["pageSize"] = PageSize;
            var data = QueryOpenApiWithRetry(path, filter);
            var rows = data.GetProperty(listName);

            // 检查各页总数是否一致，避免源端数据变化时把不完整的批次当成成功。
            var total = data.RequiredLong("count");
            if (expected.HasValue && total != expected.Value) throw new InvalidDataException(path + " 分页总数已发生变化，本批次需重试");
            expected = total;
            if (rows.ValueKind != JsonValueKind.Array || total < 0) throw new InvalidDataException(path + " 分页结构异常");

            // 已收条数加本页条数不能超过总数，未收齐时也不能出现空页。
            int length = rows.GetArrayLength();
            if (result.Count + length > total || (length == 0 && result.Count < total)) throw new InvalidDataException(path + " 分页行数与总数不一致");

            // 例如同步订单时，map 就是 OpenMapper.MapConsumptionOrder，列表里只保存转换后的订单。
            foreach (var row in rows.EnumerateArray()) result.Add(map(row));

            // 收齐后结束循环。总数为 0 时，第一页就会结束。
            if (result.Count == total) break;
        }
        return result;
    }
}
// 为读取 Open 的 JSON 字段提供统一的字段校验方法。
public static class OpenFields
{
    // 读取可选文本字段。字段缺失、空值或空白时返回 null。
    public static string? Text(this JsonElement row, string key)
    {
        if (!row.TryGetProperty(key, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        var text = value.ToString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
    // 读取必填字段，缺失时提示字段名。
    public static string Required(this JsonElement row, string key)
    {
        var text = row.Text(key);
        if (text == null) throw new InvalidDataException("Open 响应缺少 " + key);
        return text;
    }

    // 读取必填的 64 位整数，常用于金额和 Open 返回的大编号。
    public static long RequiredLong(this JsonElement row, string key)
    {
        if (row.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.Number && field.TryGetInt64(out var number))
            return number;
        if (!long.TryParse(row.Required(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new InvalidDataException("Open 整数字段异常 " + key);
        return value;
    }
}
