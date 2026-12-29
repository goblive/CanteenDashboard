<template>
  <div>
    <nav class="subnav" aria-label="个人看板分类">
      <button :aria-pressed="tab==='orders'" @click="openPersonalTab('orders')">消费明细</button>
      <button :aria-pressed="tab==='recharges'" @click="openPersonalTab('recharges')">充值明细</button>
    </nav>
    <!-- 查找人员后用人员 ID 查询，姓名相同的人可通过工号区分。 -->
    <form class="filters identity" @submit.prevent="queryPersonnel">
      <label class="field">查看人员<input v-model.trim="keyword" type="search" placeholder="姓名或工号"></label>
      <button class="action">查找人员</button>
      <label class="field">人员列表<select v-model="selectedCustId" @change="onCustomerChange">
        <option value="">请选择人员</option><option v-for="person in people" :key="person.custId" :value="person.custId">
          {{person.custName || '—'}} · {{person.custNum || '—'}} · {{person.orgFullName || '—'}}
        </option>
      </select></label>
    </form>
    <!-- 钱包余额取当前人员的余额快照，日期筛选作用在消费和充值列表上。 -->
    <div class="metrics two">
      <dl class="metric"><dt>个人钱包余额（元）</dt><dd>{{money(wallet.walletBal)}}</dd></dl>
      <dl class="metric"><dt>补贴钱包余额（元）</dt><dd>{{money(wallet.subsidyBal)}}</dd></dl>
    </div>
    <filters v-model="draft" dates :canteens="tab==='orders'?canteens:null" :types="tab==='recharges'?rechargeTypes:null"
      :busy="busy" @query="applyPersonalFilters" @reset="resetPersonalFilters"/>
    <p v-if="error" class="notice error" role="alert">{{error}}</p>
    <p v-if="!selectedCustId" class="notice snapshot">请选择要查看的人员。</p>
    <results-panel v-else :title="tab==='orders'?'消费订单':'入账记录'" :columns="tableColumns" :rows="rows"
      :total-num="totalNum" :page-index="pageIndex" :page-size="pageSize" :busy="busy" @page-index="setPageIndex" @page-size="setPageSize"/>
  </div>
</template>

<script>
import { postQuery } from '../api'
import { columns, defaults, money, place, rechargeFields, rechargeTypes } from '../display'
import Filters from '../components/Filters.vue'
import ResultsPanel from '../components/ResultsPanel.vue'

// 个人消费和充值标签页各有一个明细接口。
const queryPaths = {
  orders: 'dashboard/personal/query-consumption-records',
  recharges: 'dashboard/personal/query-recharge-records'
}

// 个人消费明细表的表头、数据字段和显示格式。
const orderColumns = columns([['payTime', '消费时间', 'time'], ...place, ['realAmount', '消费（元）', 'money'],
  ['refundAmount', '退款（元）', 'money']])
// 个人充值明细表的表头、数据字段和显示格式。
const rechargeColumns = columns([['tradeTime', '入账时间', 'time'], ...rechargeFields])

export default {
  // 当前页面注册的筛选和分页结果组件。
  components: { Filters, ResultsPanel },
  props: {
    // 后端提供的业务日期，用于设置页面默认日期。
    today: String
  },
  // 初始化个人看板的人员选择、两个钱包和分页状态。
  data() {
    return {
      // 当前标签页编号，默认是消费明细。
      tab: 'orders',
      // 个人充值明细的入账类型下拉。
      rechargeTypes,
      // 表单上正在编辑的条件。
      draft: defaults(this.today),
      // 最近一次提交的条件，翻页时沿用。
      applied: {},
      // 用于查找人员的姓名或工号。
      keyword: '',
      // 选中的人员 ID，用来查这个人的数据。
      selectedCustId: '',
      // 搜索得到的候选人员列表。
      people: [],
      // 当前人员的个人钱包和补贴钱包余额。
      wallet: {},
      // 本人在所选时间范围内的订单地点。
      canteens: [],
      // 当前页的个人消费或充值明细。
      rows: [],
      // 符合条件的个人明细总条数。
      totalNum: 0,
      // 当前页码。
      pageIndex: 1,
      // 个人明细每页显示的条数。
      pageSize: 20,
      // 查询人员、余额或明细失败时的提示。
      error: '',
      // 是否正在查询个人明细和余额。
      busy: false,
      // 列表和余额的请求编号，确保只展示最新一次查询结果。
      requestId: 0,
      // 地点选项的请求编号，用来忽略切换人员或日期前的响应。
      canteenRequest: 0
    }
  },
  computed: {
    // 根据标签页选择消费或充值明细需要展示的列。
    tableColumns() {
      return this.tab === 'orders' ? orderColumns : rechargeColumns
    }
  },
  watch: {
    // 开始或结束日期变化时，刷新本人订单中的地点选项。
    'draft.from': 'onPersonalDateChange',
    'draft.to': 'onPersonalDateChange'
  },
  // 进入个人看板时，读取首批候选人员，并报告当前标签页的数据来源。
  created() {
    this.queryPersonnel()
    this.reportPersonalSources()
  },
  methods: {
    // 把共用金额格式化方法提供给模板中的两个钱包。
    money,
    // 告知根组件，当前页面的入库时间依赖哪些模块。
    reportPersonalSources() {
      this.$emit('sources', this.tab === 'orders' ? ['orders', 'refunds', 'balances'] : ['recharges', 'balances'])
    },
    // 切换到消费或充值标签，从默认条件开始查询。
    openPersonalTab(tab) {
      if (tab === this.tab) return
      this.tab = tab
      this.reportPersonalSources()
      this.resetPersonalFilters()
    },
    // 按姓名或工号查询人员。只返回一人时自动选中。
    async queryPersonnel() {
      this.error = ''
      try {
        this.people = await postQuery('dashboard/query-personnel', { keyword: this.keyword })
        this.selectedCustId = this.people.length === 1 ? this.people[0].custId : ''
        this.onCustomerChange()
      } catch (error) {
        this.error = error.message
      }
    },
    // 切换人员后，清空上一人的余额和食堂选择，再读取新人员数据。
    onCustomerChange() {
      this.wallet = {}
      this.draft.canteenId = ''
      this.loadPersonalCanteens()
      this.applyPersonalFilters()
    },
    // 日期变化后，清空原来的食堂选择并刷新选项。
    onPersonalDateChange() {
      this.draft.canteenId = ''
      this.loadPersonalCanteens()
    },
    // 从当前人员在选定日期范围内的消费订单提取食堂和超市。
    async loadPersonalCanteens() {
      const request = ++this.canteenRequest
      if (this.tab !== 'orders' || !this.selectedCustId || this.draft.from > this.draft.to) {
        this.canteens = []
        return
      }
      try {
        const result = await postQuery('dashboard/personal/query-order-canteens',
          { from: this.draft.from, to: this.draft.to, custId: this.selectedCustId })
        // 只接收最新请求的选项，避免旧人员或旧日期的结果晚到后覆盖当前选项。
        if (request === this.canteenRequest) this.canteens = result
      } catch (error) {
        if (request === this.canteenRequest) this.error = error.message
      }
    },
    // 恢复默认筛选条件，再请求新选项和当前列表。
    resetPersonalFilters() {
      this.draft = defaults(this.today)
      this.loadPersonalCanteens()
      this.applyPersonalFilters()
    },
    // 将编辑中的筛选条件记录为本次查询条件，从第一页开始。
    applyPersonalFilters() {
      this.applied = { ...this.draft }
      this.setPageIndex(1)
    },
    // 设置页码并按已确认的条件读取数据。
    setPageIndex(pageIndex) {
      this.pageIndex = pageIndex
      this.pageQueryPersonalRecords()
    },
    // 更新每页条数后回到第一页。
    setPageSize(pageSize) {
      this.pageSize = pageSize
      this.setPageIndex(1)
    },
    // 读取当前人员的明细列表和两个钱包余额。
    async pageQueryPersonalRecords() {
      const request = ++this.requestId
      this.rows = []
      this.totalNum = 0
      this.error = ''
      this.busy = !!this.selectedCustId
      // 未选择人员时不查询个人记录。
      if (!this.selectedCustId) return

      const custId = this.selectedCustId
      try {
        // Promise.all 同时发出列表和余额请求，两个结果都返回后再展示。
        const [data, wallet] = await Promise.all([
          postQuery(queryPaths[this.tab], { ...this.applied, custId, pageIndex: this.pageIndex, pageSize: this.pageSize }),
          postQuery('dashboard/personal/query-wallet-balances', { custId })
        ])
        // 快速切换人员或条件时，忽略已经失效的请求。
        if (request !== this.requestId) return
        this.wallet = wallet
        this.rows = data.result
        this.totalNum = data.totalNum
      } catch (error) {
        if (request === this.requestId) this.error = error.message
      } finally {
        if (request === this.requestId) this.busy = false
      }
    }
  }
}
</script>
