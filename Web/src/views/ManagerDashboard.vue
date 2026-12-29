<template>
  <div>
    <nav class="subnav" aria-label="管理者看板分类">
      <button v-for="item in tabs" :key="item.id" :aria-pressed="tab===item.id" @click="openManagerTab(item.id)">{{item.label}}</button>
    </nav>

    <!-- 餐补使用单独的组件，负责自己的查询和确认流程。 -->
    <subsidy-panel v-if="tab==='subsidies'" :today="today" :version="version"/>
    <template v-else>
      <filters v-model="draft" dates :keyword-label="tab==='summary'?null:'人员'" :canteens="usesCanteens?canteens:null"
        :types="tab==='recharges'?rechargeTypes:null" :busy="busy" @query="applyManagerFilters" @reset="resetManagerFilters"/>
      <p v-if="error" class="notice error" role="alert">{{error}}</p>
      <p v-if="busy" class="notice snapshot" role="status">正在读取本地数据…</p>

      <!-- 消费汇总显示金额、次数和分组结果，明细和充值按列表分页。 -->
      <template v-if="tab==='summary' && summary">
        <div class="metrics">
          <dl class="metric"><dt>消费金额（元）</dt><dd>{{money(summary.totals.realAmount)}}</dd></dl>
          <dl class="metric"><dt>退款金额（元）</dt><dd>{{money(summary.totals.refundAmount)}}</dd></dl>
          <dl class="metric"><dt>消费次数</dt><dd>{{summary.totals.orderCount}}</dd></dl>
        </div>
        <div class="summary-grid">
          <section class="panel">
            <div class="panel-heading"><h2>每日消费金额</h2><span class="snapshot">元</span></div>
            <div v-if="summary.daily.length" class="chart">
              <div v-for="row in summary.daily" :key="row.payDate" class="chart-row">
                <span>{{row.payDate.slice(5, 10)}}</span>
                <meter :value="row.realAmount" :max="dailyMax" :aria-label="row.payDate.slice(0, 10)+'消费金额'"></meter>
                <span class="number">{{money(row.realAmount)}}</span>
              </div>
            </div>
            <p v-else class="empty">当前日期范围暂无消费</p>
          </section>
          <section class="panel">
            <div class="panel-heading"><h2>按食堂和档口汇总</h2></div>
            <result-table :columns="summaryColumns" :rows="summary.byStall" title="按食堂和档口汇总"/>
          </section>
        </div>
      </template>
      <results-panel v-else-if="tab!=='summary'" :title="tab==='transactions'?'交易记录':'入账记录'" :columns="tableColumns"
        :rows="rows" :total-num="totalNum" :page-index="pageIndex" :page-size="pageSize" :busy="busy" @page-index="setPageIndex" @page-size="setPageSize"/>
    </template>
  </div>
</template>

<script>
import { postQuery } from '../api'
import { columns, defaults, money, people, place, rechargeFields, rechargeTypes } from '../display'
import Filters from '../components/Filters.vue'
import ResultTable from '../components/ResultTable.vue'
import ResultsPanel from '../components/ResultsPanel.vue'
import SubsidyPanel from './SubsidyPanel.vue'

// 管理者看板标签页。id 用于切换，label 显示在导航上。
const tabs = [
  { id: 'summary', label: '消费汇总' }, { id: 'transactions', label: '消费明细' },
  { id: 'recharges', label: '充值记录' }, { id: 'subsidies', label: '餐补上卡核对' }
]
// 每个查询标签页对应一个业务接口。
const queryPaths = {
  summary: 'dashboard/query-consumption-summary',
  transactions: 'dashboard/query-consumption-records',
  recharges: 'dashboard/query-recharge-records'
}
// 按食堂和档口汇总表的表头及数据字段。
const summaryColumns = columns([['canteenName', '食堂', null, ''], ['shopstallName', '档口'], ['realAmount', '消费（元）', 'money'],
  ['refundAmount', '退款（元）', 'money'], ['orderCount', '消费次数', 'number']])
// 管理者消费明细表的表头、数据字段和显示格式。
const orderColumns = columns([['payTime', '支付时间', 'time'], ...people, ...place, ['totalAmount', '订单金额（元）', 'money'],
  ['realAmount', '实付金额（元）', 'money'], ['refundAmount', '退款金额（元）', 'money']])
// 管理者充值记录表的表头、数据字段和显示格式。
const rechargeColumns = columns([['tradeTime', '入账时间', 'time'], ...people, ...rechargeFields])
// 各标签页依赖的同步模块，供顶栏展示入库时间。
const sources = { summary: ['orders', 'refunds'], transactions: ['orders', 'refunds', 'customers'],
  recharges: ['recharges', 'customers'], subsidies: ['orders', 'customers'] }

export default {
  // 当前页面用到的筛选、结果表、分页结果和餐补核对组件。
  components: { Filters, ResultTable, ResultsPanel, SubsidyPanel },
  props: {
    // 后端提供的业务日期，用于设置页面默认日期。
    today: String,
    // 父页面刷新次数，发生变化时重新读取当前数据。
    version: Number
  },
  // 初始化管理者看板。draft 是编辑中的条件，applied 是最近提交查询时的条件。
  data() {
    return {
      // 当前标签页编号，默认是消费汇总。
      tab: 'summary',
      // 供导航切换的标签页选项。
      tabs,
      // 食堂和档口汇总表的列配置。
      summaryColumns,
      // 充值记录的入账类型下拉选项。
      rechargeTypes,
      // 表单上正在编辑的筛选条件。
      draft: defaults(this.today),
      // 最近一次提交的条件，翻页时沿用。
      applied: {},
      // 当前页的消费或充值明细。
      rows: [],
      // 符合筛选条件的明细总条数。
      totalNum: 0,
      // 当前明细页码。
      pageIndex: 1,
      // 明细每页显示的条数。
      pageSize: 20,
      // 消费汇总接口返回的总计、按地点分组和每日统计。
      summary: null,
      // 按当前日期范围从订单提取的地点选项。
      canteens: [],
      // 是否正在查询当前标签页。
      busy: false,
      // 读取列表或选项失败时显示的提示。
      error: '',
      // 列表请求编号，防止旧响应覆盖新数据。
      loadId: 0,
      // 地点选项的请求编号，防止旧日期的选项覆盖新选项。
      canteenRequest: 0
    }
  },
  computed: {
    // 只有消费汇总和消费明细显示食堂筛选项。
    usesCanteens() {
      return this.tab === 'summary' || this.tab === 'transactions'
    },
    // 根据标签页使用消费明细或充值记录的表格列。
    tableColumns() {
      return this.tab === 'transactions' ? orderColumns : rechargeColumns
    },
    // 取每日消费的最大值作为图表横条的统一上限。
    dailyMax() {
      let largest = 1
      for (const row of this.summary.daily) {
        if (row.realAmount > largest) largest = row.realAmount
      }
      return largest
    }
  },
  watch: {
    // 任一查询日期修改时，更新该时间范围内的食堂选项。
    'draft.from': 'onManagerDateChange',
    'draft.to': 'onManagerDateChange',
    // 根组件更新版本号时，用入库后的数据刷新当前标签页。
    version() {
      if (this.tab === 'subsidies') return
      this.loadOrderCanteens()
      this.loadManagerTab()
    }
  },
  // 首次进入页面时，报告数据来源并读取默认日期内的消费汇总。
  created() {
    this.$emit('sources', sources[this.tab])
    this.loadOrderCanteens()
    this.applyManagerFilters()
  },
  methods: {
    // 用同一个金额格式化函数展示各面板的金额。
    money,
    // 切换标签页，通知顶栏更换同步模块并清空旧查询。
    openManagerTab(tab) {
      if (tab === this.tab) return
      this.tab = tab
      // 递增请求编号，使上一个标签页未返回的查询结果失效。
      this.loadId++
      this.$emit('sources', sources[tab])
      if (tab !== 'subsidies') this.resetManagerFilters()
    },
    // 恢复默认日期和筛选值，并重新读取选项、列表。
    resetManagerFilters() {
      this.draft = defaults(this.today)
      this.loadOrderCanteens()
      this.applyManagerFilters()
    },
    // 日期变化后清空旧食堂选项值，再按新范围查询可选地点。
    onManagerDateChange() {
      this.draft.canteenId = ''
      this.loadOrderCanteens()
    },
    // 按当前日期范围，从消费订单提取食堂和超市下拉选项。
    async loadOrderCanteens() {
      const request = ++this.canteenRequest
      if (!this.usesCanteens || this.draft.from > this.draft.to) return
      try {
        const data = await postQuery('dashboard/query-order-canteens', { from: this.draft.from, to: this.draft.to })
        // 只接受最新请求的结果，避免慢返回的旧日期覆盖新选项。
        if (request === this.canteenRequest) this.canteens = data
      } catch (error) {
        if (request === this.canteenRequest) this.error = error.message
      }
    },
    // 确认表单内容作为查询条件，并从第一页开始。
    applyManagerFilters() {
      this.applied = { ...this.draft }
      this.setPageIndex(1)
    },
    // 更新页码，继续使用上次提交的条件查询。
    setPageIndex(pageIndex) {
      this.pageIndex = pageIndex
      this.loadManagerTab()
    },
    // 更新每页条数，从第一页重新读取。
    setPageSize(pageSize) {
      this.pageSize = pageSize
      this.setPageIndex(1)
    },
    // 根据当前标签页加载消费汇总或明细记录。
    async loadManagerTab() {
      const request = ++this.loadId
      this.busy = true
      this.error = ''
      this.summary = null
      this.rows = []
      this.totalNum = 0
      try {
        const data = await postQuery(queryPaths[this.tab], { ...this.applied, pageIndex: this.pageIndex, pageSize: this.pageSize })
        // 快速切换标签页或页码时，只让最新请求更新页面。
        if (request !== this.loadId) return
        // 消费汇总返回统计对象，其他标签页返回分页数据。
        if (this.tab === 'summary') {
          this.summary = data
        } else {
          this.rows = data.result
          this.totalNum = data.totalNum
        }
      } catch (error) {
        if (request === this.loadId) this.error = error.message
      } finally {
        if (request === this.loadId) this.busy = false
      }
    }
  }
}
</script>
