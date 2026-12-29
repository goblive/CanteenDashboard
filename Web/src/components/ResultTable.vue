<template>
  <div class="table-wrap" tabindex="0" :aria-label="title">
    <table>
      <thead><tr><th v-for="c in columns" :key="c.key" :class="{number:c.money || c.numeric}" scope="col">{{ c.label }}</th></tr></thead>
      <tbody>
        <!-- 按行和列依次读取数据。根据列的 key 取值，通讯状态用单独的颜色标签展示。 -->
        <tr v-for="(row,i) in rows" :key="i">
          <td v-for="c in columns" :key="c.key" :class="{number:c.money || c.numeric, dishes:c.key==='detailList', organization:c.key==='orgFullName'}">
            <span v-if="c.key==='communicationStatus'" :class="['status',row.communicationStatus==='在线'?'online':row.communicationStatus==='离线'?'offline':'unknown']">{{row.communicationStatus}}</span>
            <slot v-else :name="c.key" :row="row">{{format(row[c.key],c)}}</slot>
          </td>
        </tr>
        <tr v-if="!rows.length"><td class="empty" :colspan="columns.length">当前筛选条件下暂无记录</td></tr>
      </tbody>
    </table>
  </div>
</template>
<script>
import { money, time } from '../display'

export default {
  props: {
    // 表格列配置，包含字段、表头和显示格式。
    columns:Array,
    // 当前页要展示的记录。
    rows:Array,
    // 供辅助技术识别表格的标题。
    title:String
  },
  methods: {
    // 按列配置格式化金额、时间和空值，其余字段直接显示。
    format(value, column) {
      if (column.money) return money(value)
      if (column.format === 'time') return time(value)
      if (column.format === 'tradeType') {
        if (value === 1) return '个人充值'
        if (value === 2) return '餐补到账'
        return column.emptyText
      }
      // B 网用同一个状态码表示充值退款和撤销。
      if (column.format === 'rechargeState') {
        if (value === 2) return '成功'
        if (value === 3) return '已撤销'
        return column.emptyText
      }
      if (value == null || value === '') return column.emptyText
      return value
    }
  }
}
</script>
