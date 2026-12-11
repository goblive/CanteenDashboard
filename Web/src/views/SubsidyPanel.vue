<template>
  <div>
    <p v-if="error" class="notice error" role="alert">{{error}}</p>
    <p v-if="feedback" class="notice success" role="status">{{feedback}}</p>
    <section v-if="editing" class="panel settings">
      <div class="panel-heading">
        <div><h2>餐补标准设置</h2><p class="snapshot">按人员类别设置日补贴</p></div>
        <button class="action" @click="editing=false">返回核对</button>
      </div>
      <form @submit.prevent="saveRates">
        <div class="table-wrap">
          <table>
            <thead><tr><th>人员类别</th><th>日补贴标准（元/天）</th></tr></thead>
            <tbody><tr v-for="rate in rates" :key="rate.psnType">
              <td>{{rate.psnTypeName || rate.psnType}}</td>
              <td><input v-model="rate.rateInYuan" type="number" min="0" max="1000000" step="0.01"
                :aria-label="(rate.psnTypeName || rate.psnType)+'日标准'" placeholder="未设置"></td>
            </tr></tbody>
          </table>
        </div>
        <div class="settings-actions"><button class="action primary" :disabled="busy || !rates.length">保存标准</button></div>
      </form>
    </section>

    <!-- 上月核对展示实时预览，历史餐补读取已确认保存的月份。 -->
    <template v-else>
      <nav class="subnav" aria-label="餐补查询方式">
        <button :aria-pressed="!history" :disabled="busy" @click="showHistory(false)">上月核对</button>
        <button :aria-pressed="history" :disabled="busy" @click="showHistory(true)">历史餐补</button>
      </nav>
      <filters v-model="draft" :month="history" keyword-label="人员" :organizations="organizations" :busy="busy" @query="query" @reset="reset"/>
      <results-panel :title="history?'历史餐补记录':'核对结果'" :subtitle="month?'就餐月份 '+month:''"
        :note="note" :columns="tableColumns" :rows="rows" :total-num="totalNum" unit="人" :page-index="pageIndex" :page-size="pageSize"
        :busy="busy" @page-index="setPageIndex" @page-size="setPageSize">
        <!-- 确认核对和标准设置只在上月核对页提供。 -->
        <template v-if="!history" #actions>
          <button class="action primary" :disabled="busy || !covered" title="保存上月的全部核对结果" @click="confirm">确认核对</button>
          <button class="action" :disabled="busy" @click="openRates">餐补标准设置</button>
        </template>
      </results-panel>
    </template>
  </div>
</template>

<script>
import { post, postQuery } from '../api'
import { columns, defaults, money, people, time } from '../display'
import Filters from '../components/Filters.vue'
import ResultsPanel from '../components/ResultsPanel.vue'

// 核对表格显示的人员信息、就餐天数、请假天数、日标准和应上卡金额。
const tableColumns = columns([...people, ['mealDays', '就餐天数', 'number'], ['leaveDays', '请假（天）', 'number'],
  ['rate', '日标准（元/天）', 'money'], ['amount', '暂算应上卡（元）', 'money']])

export default {
  // 餐补页注册的筛选和分页结果组件。
  components: { Filters, ResultsPanel },
  props: {
    // 后端提供的业务日期，用于设置页面默认日期。
    today: String,
    // 父页面刷新次数，发生变化时重新读取当前数据。
    version: Number
  },
  // 初始化餐补筛选、分页、月度入库情况和标准设置界面。
  data() {
    return {
      // 正在编辑的月份、人员和组织筛选条件。
      draft: defaults(this.today),
      // 最近一次提交的条件，翻页时沿用。
      applied: {},
      // 是否查看历史餐补。为 false 时预览上月核对。
      history: false,
      // 餐补预览与历史共用的表格列配置。
      tableColumns,
      // 当前查询模式可用的组织选项。
      organizations: [],
      // 当前页的餐补结果。
      rows: [],
      // 筛选后匹配的人员总数。
      totalNum: 0,
      // 当前餐补页码。
      pageIndex: 1,
      // 每页显示的人数。
      pageSize: 20,
      // 是否正在读取或保存餐补数据。
      busy: false,
      // 查询或保存失败时显示的错误提示。
      error: '',
      // 确认核对或保存餐补标准后的反馈文字。
      feedback: '',
      // 后端返回的就餐月份，作为确认核对的提交值。
      month: '',
      // 订单是否同步覆盖整个月，用来控制确认按钮。
      covered: false,
      // 所选历史月份的最近一次确认时间。
      confirmedAt: null,
      // 是否显示餐补标准设置页面。
      editing: false,
      // 类别日补贴标准列表，rateInYuan 是表单中的元金额。
      rates: []
    }
  },
  computed: {
    // 根据读取状态和查询方式，展示缺少数据、确认时间等说明。
    note() {
      if (this.busy) return '正在读取本地数据…'
      if (this.history) return this.confirmedAt ? '确认时间 ' + time(this.confirmedAt) : '所选月份暂无已保存的核对结果。'
      if (!this.covered) return '上月就餐记录尚未完整入库。'
      return this.totalNum ? '' : '当前筛选条件下暂无可核对人员。'
    }
  },
  watch: {
    // 历史查询更换月份后，清空组织筛选并读取该月的组织列表。
    'draft.month'() {
      if (!this.history) return
      this.draft.orgId = ''
      this.loadOrganizations()
    },
    // 有新同步数据时刷新核对页。标准设置正在编辑时保留输入。
    version() {
      if (!this.editing) {
        this.loadOrganizations()
        this.load()
      }
    }
  },
  // 首次进入餐补页，获取组织选项并查询上月预览。
  created() {
    this.loadOrganizations()
    this.query()
  },
  methods: {
    // 切换上月核对和历史餐补，更新组织选项和列表。
    showHistory(history) {
      if (history === this.history) return
      this.history = history
      this.feedback = ''
      this.draft.orgId = ''
      this.loadOrganizations()
      this.query()
    },
    // 按当前人员资料或所选月的核对记录读取组织选项。
    async loadOrganizations() {
      const history = this.history
      const month = this.draft.month
      if (history && !month) return
      try {
        const data = history
          ? await post('dashboard/subsidy/query-history-organization-options', { month })
          : await post('dashboard/query-organization-options')
        // 只在查询方式和所选月份仍匹配时接收返回结果。
        if (history === this.history && (!history || month === this.draft.month)) this.organizations = data
      } catch (error) {
        this.error = error.message
      }
    },
    // 恢复默认筛选值并重新查询第一页。
    reset() {
      this.draft = defaults(this.today)
      this.query()
    },
    // 保存本次提交的筛选条件，回到第一页查询。
    query() {
      this.applied = { ...this.draft }
      this.setPageIndex(1)
    },
    // 设置页码，按已确认的条件加载数据。
    setPageIndex(pageIndex) {
      this.pageIndex = pageIndex
      this.load()
    },
    // 设置每页人数后从第一页重新加载。
    setPageSize(pageSize) {
      this.pageSize = pageSize
      this.setPageIndex(1)
    },
    // 根据 history 参数读取上月核对预览或历史确认结果。
    async load() {
      this.busy = true
      this.error = ''
      this.rows = []
      this.totalNum = 0
      this.covered = false
      this.confirmedAt = null
      try {
        const data = await postQuery('dashboard/subsidy/query-reconciliation-records', { ...this.applied, history: this.history, pageIndex: this.pageIndex, pageSize: this.pageSize })
        // 取列表、总数和统计月份。covered 控制能否确认，confirmedAt 用于显示确认时间。
        this.rows = data.page.result
        this.totalNum = data.page.totalNum
        this.month = data.month
        this.covered = data.covered
        this.confirmedAt = data.confirmedAt
      } catch (error) {
        this.error = error.message
      } finally {
        this.busy = false
      }
    },
    // 提交确认核对，保存整个月的结果。
    async confirm() {
      this.busy = true
      this.error = ''
      this.feedback = ''
      try {
        // 请求只传月份，当前人员和组织筛选只影响页面查看。
        await post('dashboard/subsidy/confirm-reconciliation', { month: this.month })
        this.feedback = '上月核对结果已保存，可在历史餐补中查询。'
        await this.load()
      } catch (error) {
        this.error = error.message
      } finally {
        this.busy = false
      }
    },
    // 取得当前各类别日标准，转换为以元为单位的输入值并打开设置页。
    async openRates() {
      this.error = ''
      this.feedback = ''
      try {
        const rates = await post('dashboard/subsidy/query-rates')
        this.rates = []
        for (const rate of rates) {
          const rateInYuan = rate.rate == null ? '' : money(rate.rate)
          this.rates.push({ psnType: rate.psnType, psnTypeName: rate.psnTypeName, rateInYuan })
        }
        this.editing = true
      } catch (error) {
        this.error = error.message
      }
    },
    // 保存各类别当前日标准，再刷新上月核对预览。
    async saveRates() {
      this.busy = true
      this.error = ''
      try {
        const rates = []
        for (const row of this.rates) {
          // 空值表示清除该类别的标准。有金额时从元转换成整数分。
          const rate = row.rateInYuan === '' ? null : Math.round(Number(row.rateInYuan) * 100)
          rates.push({ psnType: row.psnType, rate })
        }
        await post('dashboard/subsidy/save-rates', { rates })
        this.feedback = '餐补标准已保存。'
        this.editing = false
        await this.load()
      } catch (error) {
        this.error = error.message
      } finally {
        this.busy = false
      }
    }
  }
}
</script>
