using System.Reflection;
using CanteenDashboard.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CanteenDashboard.Data;

public class SyncRepository
{
    // 查询本地数据，跟踪本次同步涉及的实体变更。
    private readonly DashboardDbContext db;

    // 与 SyncService 共用本次请求的数据库上下文。
    public SyncRepository(DashboardDbContext db)
    {
        this.db = db;
    }

    // 按同步模块名读取上次状态，用于决定本轮同步从哪里开始。
    public CanteenSyncState? FindSyncState(string dataset)
    {
        var query = from row in db.SyncStates.AsNoTracking()
                    where row.Dataset == dataset
                    select row;
        return query.SingleOrDefault();
    }

    // 读取正常且未删除的人员 ID，供余额接口分批查人使用。
    public List<long> QueryActiveCustomerIds()
    {
        var query = from row in QueryActiveCustomers()
                    orderby row.CustId
                    select row.CustId;
        return query.ToList();
    }

    // 查询正常且未删除的人员，供余额拉取和回写使用。
    private IQueryable<CanteenCustomer> QueryActiveCustomers()
    {
        // CustState 为 1 表示正常。
        return from row in db.Customers
               where row.CustState == 1 && !row.DelFlag
               select row;
    }

    // 根据同步模式合并远端数据。全量快照会处理缺失记录，增量只合并本次返回的记录。
    public void MergeSyncedRecords<T, TKey>(List<T> rows, bool replaceSnapshot)
        where T : BusinessRow
        where TKey : notnull
    {
        var set = db.Set<T>();
        // 直接使用 EF Core 配置的主键，例如人员的 CustId、订单的 OrdId。
        var key = db.Model.FindEntityType(typeof(T))!.FindPrimaryKey()!.Properties[0];
        var keyProperty = key.PropertyInfo!;
        var incoming = new Dictionary<TKey, T>();
        foreach (var row in rows)
        {
            incoming[GetKey<TKey>(keyProperty, row)] = row;
        }

        // 只有全量快照才可把远端列表中已经不存在的本地记录标为删除。
        if (replaceSnapshot)
        {
            var existing = set.ToList();
            foreach (var saved in existing)
            {
                if (!incoming.ContainsKey(GetKey<TKey>(keyProperty, saved))) saved.DelFlag = true;
            }
            ApplySyncedRecords(set, incoming, existing, keyProperty);
            return;
        }

        // 增量按每批 200 条 ID 查已有数据，无需扫描整张表。
        foreach (var batch in incoming.Chunk(200))
        {
            var ids = (from row in batch select row.Key).ToArray();
            var query = from row in set
                        where ids.Contains(EF.Property<TKey>(row, key.Name))
                        select row;
            var existing = query.ToList();
            ApplySyncedRecords(set, batch, existing, keyProperty);
        }
    }

    // 根据主键判断新增或更新，把结果交给 EF Core 跟踪。
    private void ApplySyncedRecords<T, TKey>(DbSet<T> set, IEnumerable<KeyValuePair<TKey, T>> incoming, List<T> existing,
        PropertyInfo keyProperty)
        where T : BusinessRow
        where TKey : notnull
    {
        var byId = new Dictionary<TKey, T>();
        foreach (var row in existing)
        {
            byId.Add(GetKey<TKey>(keyProperty, row), row);
        }
        foreach (var pair in incoming)
        {
            var row = pair.Value;
            if (!byId.TryGetValue(pair.Key, out var saved))
            {
                set.Add(row);
                continue;
            }

            // 人员资料和余额单独同步。更新人员档案时保留本地已有余额。
            if (row is CanteenCustomer customer && saved is CanteenCustomer oldCustomer)
            {
                customer.WalletBal = oldCustomer.WalletBal;
                customer.SubsidyBal = oldCustomer.SubsidyBal;
                customer.RedEnvelope = oldCustomer.RedEnvelope;
            }
            // 订单增量未带菜品明细时，沿用已经保存的明细文本。
            if (row is CanteenOrder order && saved is CanteenOrder oldOrder)
            {
                order.DetailList ??= oldOrder.DetailList;
            }

            // 将远端映射后的属性复制到 EF 正在跟踪的实体。
            db.Entry(saved).CurrentValues.SetValues(row);
        }
    }

    // 读取当前实体的实际主键，沿用主键属性的类型。
    private static TKey GetKey<TKey>(PropertyInfo keyProperty, BusinessRow row)
    {
        return (TKey)keyProperty.GetValue(row)!;
    }

    // 将本轮查询得到的钱包余额更新到正常且未删除的人员档案。
    public void UpdateWalletBalances(Dictionary<long, WalletBalance> balances)
    {
        foreach (var customer in QueryActiveCustomers())
        {
            // 余额接口没有回传该人员时，钱包值记为空。账户状态有新值才更新。
            balances.TryGetValue(customer.CustId, out var balance);
            customer.WalletBal = balance?.WalletBal;
            customer.SubsidyBal = balance?.SubsidyBal;
            customer.RedEnvelope = balance?.RedEnvelope;
            customer.AccStatus = balance?.AccStatus ?? customer.AccStatus;
        }
    }

    // 更新同步成功状态和下次增量同步的起点。
    public void UpdateSyncSuccess(string dataset, DateTime? coveredFrom, DateTime cutoff, DateTime now)
    {
        var state = GetOrAddSyncState(dataset);
        // CoveredFrom 只记录首次覆盖起点，Cutoff 会在每轮成功后向前推进。
        state.CoveredFrom ??= coveredFrom;
        state.Cutoff = cutoff;
        state.LastSuccess = now;
        state.LastAttempt = now;
        state.LastError = null;
    }

    // 记录本轮同步失败原因，保留上一次成功的同步进度。
    public void UpdateSyncFailure(string dataset, DateTime now, string message)
    {
        var state = GetOrAddSyncState(dataset);
        state.LastAttempt = now;
        state.LastError = message.Length > 2048 ? message.Substring(0, 2048) : message;
    }

    // 读取正在跟踪的进度记录，缺少时新建该模块的状态对象。
    private CanteenSyncState GetOrAddSyncState(string dataset)
    {
        var query = from row in db.SyncStates
                    where row.Dataset == dataset
                    select row;
        var state = query.SingleOrDefault();
        if (state != null) return state;

        state = new CanteenSyncState { Dataset = dataset };
        db.SyncStates.Add(state);
        return state;
    }
}

// 余额同步收到的一条数据。CustId 是人员 ID，WalletBal 是个人钱包，SubsidyBal 是补贴钱包，RedEnvelope 是红包余额。
// 三个余额单位均为分。AccStatus 是账户状态，为空时沿用原状态。
public record WalletBalance(long CustId, long? WalletBal, long? SubsidyBal, long? RedEnvelope, int? AccStatus);
