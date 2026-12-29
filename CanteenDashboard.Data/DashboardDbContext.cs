using CanteenDashboard.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CanteenDashboard.Data;

// EF Core 的数据库入口。DbSet 对应可以查询和保存的一张表。
public class DashboardDbContext : DbContext
{
    // 接收启动时注册的配置，其中包括 SQL Server 连接信息。
    public DashboardDbContext(DbContextOptions<DashboardDbContext> options) : base(options)
    {
    }

    // 人员档案，含个人钱包和补贴钱包余额。
    public DbSet<CanteenCustomer> Customers
    {
        get
        {
            return Set<CanteenCustomer>();
        }
    }

    // 消费订单，含菜品展示文本。
    public DbSet<CanteenOrder> Orders
    {
        get
        {
            return Set<CanteenOrder>();
        }
    }

    // 独立退款记录，通过原订单 ID 关联消费订单。
    public DbSet<CanteenRefund> Refunds
    {
        get
        {
            return Set<CanteenRefund>();
        }
    }

    // 充值和补贴到账记录。
    public DbSet<CanteenRecharge> Recharges
    {
        get
        {
            return Set<CanteenRecharge>();
        }
    }

    // 设备列表和最近采集的通讯状态。
    public DbSet<CanteenDevice> Devices
    {
        get
        {
            return Set<CanteenDevice>();
        }
    }

    // 按人员类别保存当前日补贴标准。
    public DbSet<CanteenSubsidyRate> SubsidyRates
    {
        get
        {
            return Set<CanteenSubsidyRate>();
        }
    }

    // 按月份和人员保存人工填写和考勤同步的请假天数。
    public DbSet<CanteenSubsidyLeave> SubsidyLeaves
    {
        get
        {
            return Set<CanteenSubsidyLeave>();
        }
    }

    // 按月份和人员保存已确认的餐补结果。
    public DbSet<CanteenSubsidyHistory> SubsidyHistory
    {
        get
        {
            return Set<CanteenSubsidyHistory>();
        }
    }

    // 每个同步模块的覆盖范围、同步进度和执行结果。
    public DbSet<CanteenSyncState> SyncStates
    {
        get
        {
            return Set<CanteenSyncState>();
        }
    }

    // 配置实体主键和常用查询索引，EF Core 建库时使用这些规则。
    protected override void OnModelCreating(ModelBuilder model)
    {
        // 同一补贴月份内，每个人各有一条请假记录和核对结果。
        model.Entity<CanteenSubsidyLeave>().HasKey(nameof(CanteenSubsidyLeave.Month), nameof(CanteenSubsidyLeave.CustId));
        model.Entity<CanteenSubsidyHistory>().HasKey(nameof(CanteenSubsidyHistory.Month), nameof(CanteenSubsidyHistory.CustId));
        // 人员 ID 和类别编号取自上游人员档案，由应用写入。
        model.Entity<CanteenCustomer>().Property<long>(nameof(CanteenCustomer.CustId)).ValueGeneratedNever();
        model.Entity<CanteenSubsidyRate>().Property<string>(nameof(CanteenSubsidyRate.PsnType)).ValueGeneratedNever();
        // 给页面常用的人员、支付时间、就餐日期和入账时间筛选添加索引。
        model.Entity<CanteenCustomer>().HasIndex(nameof(CanteenCustomer.CustNum));
        model.Entity<CanteenCustomer>().HasIndex(nameof(CanteenCustomer.OrgId));
        model.Entity<CanteenOrder>().HasIndex(nameof(CanteenOrder.PayTime));
        model.Entity<CanteenOrder>().HasIndex(nameof(CanteenOrder.CustId), nameof(CanteenOrder.OrderDate));
        model.Entity<CanteenRefund>().HasIndex(nameof(CanteenRefund.ApplyTime));
        model.Entity<CanteenRefund>().HasIndex(nameof(CanteenRefund.OrdId));
        model.Entity<CanteenRecharge>().HasIndex(nameof(CanteenRecharge.TradeTime));
        model.Entity<CanteenRecharge>().HasIndex(nameof(CanteenRecharge.CustId), nameof(CanteenRecharge.TradeTime));
    }
}
