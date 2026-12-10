using CanteenDashboard.Data;
using CanteenDashboard.Services;
using CanteenDashboard.WebApi;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

// 创建应用构建器。配置、服务注册和启动入口都在这里。
var builder = WebApplication.CreateBuilder(args);
// 依次读取本机用户机密、本机配置文件和环境变量。后读取的同名配置优先。
builder.Configuration.AddUserSecrets<Program>(optional: true)
    .AddJsonFile("appsettings.Local.json", optional: true)
    .AddEnvironmentVariables();
// Visual Studio 的调试配置可以指定地址。没有指定时使用本机预览端口 5088。
if (string.IsNullOrEmpty(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://127.0.0.1:5088");

// 启动时检查 SQL Server 连接串，配置缺失会在这里报错。
var connection = builder.Configuration.GetConnectionString("Dashboard")
    ?? throw new InvalidOperationException("请配置 ConnectionStrings:Dashboard。");
// 让 EF Core 使用 SQL Server。DbContext 负责把 LINQ 查询转换为数据库可执行的语句。
builder.Services.AddDbContext<DashboardDbContext>(ConfigureDatabase);
// Scoped 表示同一次请求共用一套服务实例。Controller 的构造函数会自动收到所需服务。
builder.Services.AddScoped<DashboardRepository>();
builder.Services.AddScoped<SubsidyRepository>();
builder.Services.AddScoped<SyncRepository>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<SubsidyService>();
builder.Services.AddScoped<SyncService>();
// 为访问 B 网的 OpenClient 设置独立的地址和超时时间。
builder.Services.AddHttpClient<OpenClient>(ConfigureOpenClient)
    .ConfigurePrimaryHttpMessageHandler(CreateOpenHandler);

// 注册 Controller，供后面的 MapControllers 将 URL 接到对应的方法。
builder.Services.AddControllers();

var app = builder.Build();
// 只有明确传入 --init-db 才按 EF Core 模型初始化空库。平时启动直接提供查询页面。
if (args.Contains("--init-db"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<DashboardDbContext>();
    var created = db.Database.EnsureCreated();
    Console.WriteLine(created ? "数据库初始化完成。" : "数据库已初始化。");
    return;
}
// 意外异常统一返回 500 和简短提示，具体错误由服务日志记录。
app.UseExceptionHandler("/error");
app.UseRouting();
app.Map("/error", ReportError);
// 根地址优先访问 wwwroot 里的 index.html，这是 Vue 构建后的入口。
app.UseDefaultFiles();
// 把 wwwroot 里的 JS、CSS 等文件提供给浏览器。
app.UseStaticFiles();
// 将 /api 下的业务 POST 路由映射到 Controller。
app.MapControllers();
// 启动 HTTP 服务并保持运行，等待浏览器请求。
app.Run();

// 给当前项目的数据库上下文配置 SQL Server 连接串。
void ConfigureDatabase(DbContextOptionsBuilder options)
{
    options.UseSqlServer(connection);
}

// 配置 B 网 Open 接口地址和请求超时。
void ConfigureOpenClient(HttpClient client)
{
    var baseUrl = builder.Configuration["Open:BaseUrl"];
    // 内网网关可以配置 HTTP 地址，也支持 HTTPS。
    if (string.IsNullOrWhiteSpace(baseUrl)
        || !Uri.TryCreate(baseUrl.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var address)
        || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
        throw new InvalidOperationException("Open:BaseUrl 需配置完整的 HTTP 或 HTTPS 地址。");
    client.BaseAddress = address;
    client.Timeout = TimeSpan.FromSeconds(60);
}

// 关闭自动跳转，让 Open 请求使用配置中的网关地址。
static HttpClientHandler CreateOpenHandler()
{
    return new HttpClientHandler { AllowAutoRedirect = false };
}

// 由异常中间件调用，返回页面可显示的错误信息。
static IResult ReportError(HttpContext context)
{
    if (context.Features.Get<IExceptionHandlerFeature>() == null)
        return Results.NotFound();

    var response = new ErrorResponse("服务暂时无法处理请求，请稍后重试。");
    return Results.Json(response, statusCode: StatusCodes.Status500InternalServerError);
}
