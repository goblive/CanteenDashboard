-- 智慧食堂数据看板 · SQL Server 初始建表
-- 由 CanteenDashboardNext 的 DashboardDbContext（EF Core 6）生成。
-- 在 SSMS 中选择目标空库后执行整份脚本。表使用 dbo 架构。

-- 人员档案及钱包余额
CREATE TABLE [dbo].[CANTEEN_CUSTOMER] (
    [custId] bigint NOT NULL,                   -- 人员 ID（custId），是人员表主键，用于关联订单、充值和余额。
    [custThirdId] nvarchar(64) NULL,            -- 第三方人员 ID（custThirdId），用于匹配外部系统中的同一人员。
    [custNum] nvarchar(64) NULL,                -- 人员编号，用于列表显示和搜索。
    [custName] nvarchar(256) NULL,              -- 人员姓名，供看板显示和按姓名搜索。
    [orgFullName] nvarchar(1000) NULL,          -- 人员所属组织的完整路径名称。
    [mobile] nvarchar(64) NULL,                 -- 人员手机号码，按文本保存。
    [idCard] nvarchar(64) NULL,                 -- 人员身份证号码，按文本保存。
    [orgNum] nvarchar(64) NULL,                 -- 所属组织的业务编号。
    [orgId] nvarchar(64) NULL,                  -- 所属组织的唯一编号，用于按组织筛选。
    [psnType] int NULL,                         -- 人员类别编号，用来匹配日补贴标准。
    [psnTypeName] nvarchar(256) NULL,           -- 人员类别名称，供页面显示。
    [custState] int NULL,                       -- 人员档案状态。1 表示正常，2 表示注销。
    [accStatus] int NULL,                       -- 钱包账户状态。1 表示正常，2 表示冻结，3 表示销户。
    [serialNum] nvarchar(64) NULL,              -- Open 返回的实体卡号，本项目每人保存一张卡。
    [cardStatus] int NULL,                      -- 实体卡状态。1 表示正常，2 表示冻结，4 表示挂失。
    [endDate] date NULL,                        -- 钱包账户的有效截止日期。
    [walletBal] bigint NULL,                    -- 个人钱包余额，单位为分。
    [subsidyBal] bigint NULL,                   -- 补贴钱包余额，单位为分。
    [redEnvelope] bigint NULL,                  -- 红包余额，单位为分。
    [uptime] datetime2(3) NULL,                 -- 人员档案在 B 网的更新时间。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_CUSTOMER] PRIMARY KEY ([custId])
);
GO


-- 设备状态及所属食堂、档口
CREATE TABLE [dbo].[CANTEEN_DEVICE] (
    [deviceId] nvarchar(64) NOT NULL,           -- 设备在 B 网中的唯一编号，作为设备表主键。
    [deviceNum] nvarchar(64) NULL,              -- 设备对外显示的编号，设备列表可以按它搜索。
    [deviceName] nvarchar(256) NULL,            -- 设备名称，供页面显示和按名称搜索。
    [deviceType] nvarchar(64) NULL,             -- B 网返回的设备类型。
    [onlineState] int NULL,                     -- 采集到的通讯状态。1 为在线，2 为离线。
    [sampledAt] datetime2(0) NULL,              -- 设备状态采集时间，用来判断这次状态是否仍有效。
    [canteenId] nvarchar(64) NULL,              -- 设备所属食堂或超市的编号。
    [canteenName] nvarchar(256) NULL,           -- 设备所属食堂或超市的名称。
    [stallId] nvarchar(64) NULL,                -- 设备所属档口编号，设备无所属档口时为空。
    [stallName] nvarchar(256) NULL,             -- 设备所属档口名称，超市设备可留空。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_DEVICE] PRIMARY KEY ([deviceId])
);
GO


-- 消费订单及菜品明细
CREATE TABLE [dbo].[CANTEEN_ORDER] (
    [ordId] nvarchar(64) NOT NULL,              -- 订单编号，作为订单表主键和同步去重依据。
    [custId] bigint NULL,                       -- 消费人员 ID，用来关联人员档案。
    [custName] nvarchar(256) NULL,              -- 订单保存的人员姓名。没有匹配的档案时可用来展示。
    [custNum] nvarchar(64) NULL,                -- 订单保存的人员工号。没有匹配的档案时可用来展示。
    [orgId] nvarchar(64) NULL,                  -- 下单人员所属组织编号。
    [orgFullName] nvarchar(1000) NULL,          -- 订单保存的人员组织全称。
    [canteenId] nvarchar(64) NULL,              -- 订单所属食堂或超市的编号，用于筛选和分组。
    [canteenName] nvarchar(256) NULL,           -- 订单所属食堂或超市的名称。
    [shopstallId] nvarchar(64) NULL,            -- 订单所属档口编号，用于按档口分组。
    [shopstallName] nvarchar(256) NULL,         -- 订单所属档口名称。超市订单可以留空。
    [intervalName] nvarchar(256) NULL,          -- 订单所属餐别名称，例如午餐。
    [payTime] datetime2(0) NOT NULL,            -- 支付完成时间，消费明细和消费汇总按它筛选。
    [orderDate] date NOT NULL,                  -- 订单的就餐日期，餐补按这个日期去重计算天数。
    [ordType] int NOT NULL,                     -- B 网定义的订单类型，类型 2 是超市订单。
    [payState] int NOT NULL,                    -- B 网定义的支付状态，值为 3 表示已支付。
    [totalAmount] bigint NULL,                  -- 订单金额，单位为分。上游未返回时为空。
    [realAmount] bigint NOT NULL,               -- 订单实付金额，单位为分。
    [refundTotalAmount] bigint NULL,            -- 订单记录的累计退款金额，单位为分。
    [detailList] nvarchar(max) NULL,            -- 列表直接显示的菜品文本，由菜名、数量和单位组成。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_ORDER] PRIMARY KEY ([ordId])
);
GO


-- 个人充值及餐补到账记录
CREATE TABLE [dbo].[CANTEEN_RECHARGE] (
    [rechargeId] nvarchar(64) NOT NULL,         -- 入账记录编号，作为充值表的主键。
    [custId] bigint NULL,                       -- 入账人员 ID，用来关联人员档案。
    [custName] nvarchar(256) NULL,              -- 这笔入账记录保存的人员姓名。
    [custNum] nvarchar(64) NULL,                -- 这笔入账记录保存的人员工号。
    [orgId] nvarchar(64) NULL,                  -- 入账时记录的人员所属组织编号。
    [orgFullName] nvarchar(1000) NULL,          -- 入账时记录的人员所属组织全称。
    [tradeTime] datetime2(0) NOT NULL,          -- 入账交易时间，页面按这个时间筛选。
    [tradeType] int NOT NULL,                   -- 入账类型。1 是个人充值，2 是餐补到账。
    [rechargeState] int NOT NULL,               -- 入账处理状态，值为 2 表示成功。
    [amount] bigint NOT NULL,                   -- 本笔入账金额，单位为分。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_RECHARGE] PRIMARY KEY ([rechargeId])
);
GO


-- 退款记录
CREATE TABLE [dbo].[CANTEEN_REFUND] (
    [refundOrdId] nvarchar(64) NOT NULL,        -- 退款单编号，作为退款记录的主键。
    [ordId] nvarchar(64) NOT NULL,              -- 原消费订单编号，用来把退款关联到对应订单。
    [custId] bigint NULL,                       -- 退款关联的人员 ID。
    [custName] nvarchar(256) NULL,              -- 退款记录保存的人员姓名。
    [custNum] nvarchar(64) NULL,                -- 退款记录保存的人员工号。
    [applyTime] datetime2(0) NOT NULL,          -- 退款申请时间，消费汇总按这个时间统计退款。
    [realAmount] bigint NOT NULL,               -- 本笔退款金额，单位为分。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_REFUND] PRIMARY KEY ([refundOrdId])
);
GO


-- 已确认的餐补核对结果
CREATE TABLE [dbo].[CANTEEN_SUBSIDY_HISTORY] (
    [Month] char(7) NOT NULL,                   -- 补贴归属月份，格式为 yyyy-MM，与人员 ID 共同组成主键。
    [custId] bigint NOT NULL,                   -- 被核对人员的 ID，与月份共同组成主键。
    [custNum] nvarchar(64) NULL,                -- 确认核对时保存的人员工号。
    [custName] nvarchar(256) NULL,              -- 确认核对时保存的人员姓名。
    [orgId] nvarchar(64) NULL,                  -- 确认核对时保存的所属组织编号。
    [orgFullName] nvarchar(1000) NULL,          -- 确认核对时保存的所属组织全称。
    [psnType] int NULL,                         -- 确认核对时保存的人员类别编号。
    [psnTypeName] nvarchar(256) NULL,           -- 确认核对时保存的人员类别名称。
    [MealDays] int NOT NULL,                    -- 确认时统计的就餐天数，同一天多笔订单只计一天。
    [LeaveDays] decimal(8,2) NULL,              -- 确认时的请假天数，允许小数，暂无数据时为空。
    [Rate] bigint NULL,                         -- 确认时采用的日补贴标准，单位为分/天。
    [Amount] bigint NULL,                       -- 确认时计算的应上卡金额，单位为分。
    [ConfirmedAt] datetime2(0) NOT NULL,        -- 本次结果被确认并保存的时间。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_SUBSIDY_HISTORY] PRIMARY KEY ([Month], [custId])
);
GO


-- 餐补请假天数（人工填写和考勤同步）
CREATE TABLE [dbo].[CANTEEN_SUBSIDY_LEAVE] (
    [Month] char(7) NOT NULL,                   -- 补贴归属月份，格式为 yyyy-MM，与人员 ID 共同组成主键。
    [custId] bigint NOT NULL,                   -- 被核对人员的 ID，与月份共同组成主键。
    [ManualLeaveDays] decimal(8,2) NULL,        -- 人工填写的请假天数。0 表示不扣减，空值沿用考勤。
    [AttendanceLeaveDays] decimal(8,2) NULL,    -- 考勤同步的请假天数，未同步时为空。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 整条记录的软删除标记，清空人工值不会删除考勤。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_SUBSIDY_LEAVE] PRIMARY KEY ([Month], [custId])
);
GO


-- 按人员类别配置的餐补日标准
CREATE TABLE [dbo].[CANTEEN_SUBSIDY_RATE] (
    [psnType] nvarchar(64) NOT NULL,            -- 人员类别编号，作为日补贴标准的主键。
    [Rate] bigint NOT NULL,                     -- 这个人员类别当前的日补贴标准，单位为分/天。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_SUBSIDY_RATE] PRIMARY KEY ([psnType])
);
GO


-- 各业务模块的同步进度
CREATE TABLE [dbo].[CANTEEN_SYNC_STATE] (
    [Dataset] nvarchar(64) NOT NULL,            -- 同步模块编号，例如 orders。每个模块对应一条进度记录。
    [CoveredFrom] datetime2(0) NULL,            -- 首次成功同步所覆盖的开始时间。
    [Cutoff] datetime2(0) NULL,                 -- 最近一次成功同步的截止时间，供下次增量同步使用。
    [LastSuccess] datetime2(0) NULL,            -- 最近一次成功入库的时间，供看板显示。
    [LastAttempt] datetime2(0) NULL,            -- 最近一次尝试同步的时间，成功和失败都会记录。
    [LastError] nvarchar(2048) NULL,            -- 最近一次失败原因，模块同步成功后清空。
    [Remark] nvarchar(1000) NULL,               -- 记录补充说明。
    [InputStaId] nvarchar(64) NOT NULL,         -- 记录录入人或同步程序的标识。
    [InputStaName] nvarchar(128) NOT NULL,      -- 记录录入人或同步程序的名称。
    [InputStaDeptId] nvarchar(64) NULL,         -- 记录录入人所在部门的 ID。
    [InputStaDeptName] nvarchar(256) NULL,      -- 记录录入人所在部门的名称。
    [DelFlag] bit NOT NULL,                     -- 软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。
    [DeptTopTag] nvarchar(128) NULL,            -- 记录录入人所属顶级部门的标签。
    CONSTRAINT [PK_CANTEEN_SYNC_STATE] PRIMARY KEY ([Dataset])
);
GO


CREATE INDEX [IX_CANTEEN_CUSTOMER_custNum] ON [dbo].[CANTEEN_CUSTOMER] ([custNum]);
GO


CREATE INDEX [IX_CANTEEN_CUSTOMER_orgId] ON [dbo].[CANTEEN_CUSTOMER] ([orgId]);
GO


CREATE INDEX [IX_CANTEEN_ORDER_custId_orderDate] ON [dbo].[CANTEEN_ORDER] ([custId], [orderDate]);
GO


CREATE INDEX [IX_CANTEEN_ORDER_payTime] ON [dbo].[CANTEEN_ORDER] ([payTime]);
GO


CREATE INDEX [IX_CANTEEN_RECHARGE_custId_tradeTime] ON [dbo].[CANTEEN_RECHARGE] ([custId], [tradeTime]);
GO


CREATE INDEX [IX_CANTEEN_RECHARGE_tradeTime] ON [dbo].[CANTEEN_RECHARGE] ([tradeTime]);
GO


CREATE INDEX [IX_CANTEEN_REFUND_applyTime] ON [dbo].[CANTEEN_REFUND] ([applyTime]);
GO


CREATE INDEX [IX_CANTEEN_REFUND_ordId] ON [dbo].[CANTEEN_REFUND] ([ordId]);
GO

-- 字段说明（写入数据库，在 SSMS 列属性中查看）

-- CANTEEN_CUSTOMER
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员 ID（custId），是人员表主键，用于关联订单、充值和余额。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'custId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'第三方人员 ID（custThirdId），用于匹配外部系统中的同一人员。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'custThirdId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员编号，用于列表显示和搜索。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'custNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员姓名，供看板显示和按姓名搜索。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'custName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员所属组织的完整路径名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'orgFullName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员手机号码，按文本保存。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'mobile';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员身份证号码，按文本保存。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'idCard';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'所属组织的业务编号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'orgNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'所属组织的唯一编号，用于按组织筛选。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'orgId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员类别编号，用来匹配日补贴标准。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'psnType';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员类别名称，供页面显示。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'psnTypeName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员档案状态。1 表示正常，2 表示注销。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'custState';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'钱包账户状态。1 表示正常，2 表示冻结，3 表示销户。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'accStatus';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'Open 返回的实体卡号，本项目每人保存一张卡。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'serialNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'实体卡状态。1 表示正常，2 表示冻结，4 表示挂失。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'cardStatus';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'钱包账户的有效截止日期。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'endDate';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'个人钱包余额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'walletBal';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'补贴钱包余额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'subsidyBal';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'红包余额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'redEnvelope';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员档案在 B 网的更新时间。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'uptime';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_CUSTOMER',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_DEVICE
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备在 B 网中的唯一编号，作为设备表主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'deviceId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备对外显示的编号，设备列表可以按它搜索。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'deviceNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备名称，供页面显示和按名称搜索。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'deviceName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'B 网返回的设备类型。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'deviceType';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'采集到的通讯状态。1 为在线，2 为离线。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'onlineState';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备状态采集时间，用来判断这次状态是否仍有效。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'sampledAt';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备所属食堂或超市的编号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'canteenId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备所属食堂或超市的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'canteenName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备所属档口编号，设备无所属档口时为空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'stallId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'设备所属档口名称，超市设备可留空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'stallName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_DEVICE',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_ORDER
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单编号，作为订单表主键和同步去重依据。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'ordId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'消费人员 ID，用来关联人员档案。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'custId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单保存的人员姓名。没有匹配的档案时可用来展示。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'custName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单保存的人员工号。没有匹配的档案时可用来展示。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'custNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'下单人员所属组织编号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'orgId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单保存的人员组织全称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'orgFullName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单所属食堂或超市的编号，用于筛选和分组。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'canteenId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单所属食堂或超市的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'canteenName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单所属档口编号，用于按档口分组。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'shopstallId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单所属档口名称。超市订单可以留空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'shopstallName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单所属餐别名称，例如午餐。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'intervalName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'支付完成时间，消费明细和消费汇总按它筛选。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'payTime';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单的就餐日期，餐补按这个日期去重计算天数。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'orderDate';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'B 网定义的订单类型，类型 2 是超市订单。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'ordType';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'B 网定义的支付状态，值为 3 表示已支付。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'payState';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单金额，单位为分。上游未返回时为空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'totalAmount';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单实付金额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'realAmount';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'订单记录的累计退款金额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'refundTotalAmount';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'列表直接显示的菜品文本，由菜名、数量和单位组成。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'detailList';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_ORDER',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_RECHARGE
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账记录编号，作为充值表的主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'rechargeId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账人员 ID，用来关联人员档案。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'custId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'这笔入账记录保存的人员姓名。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'custName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'这笔入账记录保存的人员工号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'custNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账时记录的人员所属组织编号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'orgId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账时记录的人员所属组织全称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'orgFullName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账交易时间，页面按这个时间筛选。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'tradeTime';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账类型。1 是个人充值，2 是餐补到账。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'tradeType';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'入账处理状态，值为 2 表示成功。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'rechargeState';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'本笔入账金额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'amount';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_RECHARGE',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_REFUND
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'退款单编号，作为退款记录的主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'refundOrdId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'原消费订单编号，用来把退款关联到对应订单。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'ordId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'退款关联的人员 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'custId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'退款记录保存的人员姓名。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'custName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'退款记录保存的人员工号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'custNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'退款申请时间，消费汇总按这个时间统计退款。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'applyTime';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'本笔退款金额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'realAmount';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_REFUND',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_SUBSIDY_HISTORY
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'补贴归属月份，格式为 yyyy-MM，与人员 ID 共同组成主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'Month';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'被核对人员的 ID，与月份共同组成主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'custId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认核对时保存的人员工号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'custNum';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认核对时保存的人员姓名。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'custName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认核对时保存的所属组织编号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'orgId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认核对时保存的所属组织全称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'orgFullName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认核对时保存的人员类别编号。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'psnType';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认核对时保存的人员类别名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'psnTypeName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认时统计的就餐天数，同一天多笔订单只计一天。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'MealDays';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认时的请假天数，允许小数，暂无数据时为空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'LeaveDays';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认时采用的日补贴标准，单位为分/天。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'Rate';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'确认时计算的应上卡金额，单位为分。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'Amount';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'本次结果被确认并保存的时间。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'ConfirmedAt';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_HISTORY',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_SUBSIDY_LEAVE
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'补贴归属月份，格式为 yyyy-MM，与人员 ID 共同组成主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'Month';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'被核对人员的 ID，与月份共同组成主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'custId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人工填写的请假天数。0 表示不扣减，空值沿用考勤。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'ManualLeaveDays';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'考勤同步的请假天数，未同步时为空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'AttendanceLeaveDays';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'整条记录的软删除标记，清空人工值不会删除考勤。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_LEAVE',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_SUBSIDY_RATE
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'人员类别编号，作为日补贴标准的主键。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'psnType';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'这个人员类别当前的日补贴标准，单位为分/天。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'Rate';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SUBSIDY_RATE',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO

-- CANTEEN_SYNC_STATE
EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'同步模块编号，例如 orders。每个模块对应一条进度记录。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'Dataset';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'首次成功同步所覆盖的开始时间。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'CoveredFrom';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'最近一次成功同步的截止时间，供下次增量同步使用。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'Cutoff';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'最近一次成功入库的时间，供看板显示。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'LastSuccess';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'最近一次尝试同步的时间，成功和失败都会记录。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'LastAttempt';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'最近一次失败原因，模块同步成功后清空。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'LastError';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录补充说明。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'Remark';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的标识。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'InputStaId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人或同步程序的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'InputStaName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的 ID。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptId';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所在部门的名称。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'InputStaDeptName';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'软删除标记。true（1）表示已删除，false（0）表示未删除。软删除时记录仍存放在表里。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'DelFlag';

EXEC sys.sp_addextendedproperty
    @name = N'MS_Description', @value = N'记录录入人所属顶级部门的标签。',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE', @level1name = N'CANTEEN_SYNC_STATE',
    @level2type = N'COLUMN', @level2name = N'DeptTopTag';

GO
