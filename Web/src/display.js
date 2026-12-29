// 生成默认筛选条件。日期范围从两个月前月初到今天，餐补归属月份默认上月。
export function defaults(today) {
  // 使用 UTC 做日历计算，避免浏览器本地时区让日期偏移。
  const first = new Date(today + 'T00:00:00Z')
  first.setUTCDate(1)
  const month = new Date(first)
  month.setUTCMonth(month.getUTCMonth() - 1)
  first.setUTCMonth(first.getUTCMonth() - 2)
  return { from: first.toISOString().slice(0, 10), to: today, month: month.toISOString().slice(0, 7),
    keyword: '', canteenId: '', orgId: '', tradeType: '', communicationStatus: '' }
}

// 将后端以分返回的金额换算为元并保留两位小数，空值显示横线。
export function money(value) {
  return value == null ? '—' : (Number(value) / 100).toFixed(2)
}

// 把接口时间字符串整理成列表统一的年月日和时分秒格式。
export function time(value) {
  return value ? value.replace('T', ' ').slice(0, 19) : '—'
}

// 将每列的字段名、标题和格式整理成通用表格组件能读取的配置。
export function columns(fields) {
  const result = []
  for (const [key, label, format, emptyText = '—'] of fields) {
    result.push({ key, label, format, emptyText, money: format === 'money', numeric: format === 'number' })
  }
  return result
}

// 多张表共用的人员字段和中文表头。
export const people = [['custName', '姓名'], ['custNum', '工号'], ['psnTypeName', '人员类别'], ['orgFullName', '组织']]
// 订单表共用的地点、餐别和菜品列。
export const place = [['canteenName', '食堂', null, ''], ['shopstallName', '档口'], ['intervalName', '餐别'], ['detailList', '菜品明细']]
// 两个看板共用充值单的类型、状态和原单金额。
export const rechargeFields = [['tradeType', '入账类型', 'tradeType'], ['rechargeState', '充值状态', 'rechargeState'], ['amount', '金额（元）', 'money']]
// 充值类型选项。id 由接口识别，name 用于页面显示。
export const rechargeTypes = [{ id: '1', name: '个人充值' }, { id: '2', name: '餐补到账' }]
