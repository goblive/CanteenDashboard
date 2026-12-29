<template>
  <div>
    <filters v-model="draft" keyword-label="设备" :canteens="canteens" :types="states"
      type-field="communicationStatus" type-label="状态" :busy="busy" @query="applyDeviceFilters" @reset="resetDeviceFilters"/>
    <p v-if="error" class="notice error" role="alert">{{error}}</p>
    <results-panel title="消费终端" :columns="tableColumns" :rows="rows" :total-num="totalNum" :page-index="pageIndex" :page-size="pageSize"
      unit="台" :busy="busy" @page-index="setPageIndex" @page-size="setPageSize"/>
  </div>
</template>

<script>
import { post, postQuery } from '../api'
import { columns, defaults } from '../display'
import Filters from '../components/Filters.vue'
import ResultsPanel from '../components/ResultsPanel.vue'

// 表格列和 API 字段一一对应，食堂与档口各占一列。
const tableColumns = columns([['deviceName', '设备名称'], ['deviceNum', '设备编号'], ['canteenName', '所属食堂', null, ''],
  ['shopstallName', '档口', null, ''], ['communicationStatus', '通讯状态'], ['sampledAt', '状态采集时间', 'time']])

export default {
  // 设备页注册的筛选和分页结果组件。
  components: { Filters, ResultsPanel },
  props: {
    // 后端提供的业务日期，用于设置页面默认日期。
    today: String
  },
  // 初始化设备筛选条件、状态下拉和分页参数。
  data() {
    const states = [
      { id: '在线', name: '在线' },
      { id: '离线', name: '离线' },
      { id: '状态未知', name: '状态未知' }
    ]
    return {
      // 设备表格的列配置。
      tableColumns,
      // 从设备资料中提取的食堂和超市选项。
      canteens: [],
      // 设备通讯状态的下拉选项。
      states,
      // 表单上正在编辑的条件。
      draft: defaults(this.today),
      // 最近一次提交的条件，翻页时继续使用。
      applied: {},
      // 当前页设备资料。
      rows: [],
      // 符合筛选条件的设备总数。
      totalNum: 0,
      // 当前页码。
      pageIndex: 1,
      // 每页显示的设备条数。
      pageSize: 20,
      // 设备查询失败时的错误提示。
      error: '',
      // 是否正在查询设备。
      busy: false
    }
  },
  // 进入设备页后，先提取设备列表中的地点选项，再加载第一页。
  async created() {
    // 告诉根页面，当前入库时间只依赖设备同步模块。
    this.$emit('sources', ['devices'])
    try {
      this.canteens = await post('dashboard/query-device-canteens')
      this.applyDeviceFilters()
    } catch (error) {
      this.error = error.message
    }
  },
  methods: {
    // 恢复默认筛选值并重新查询。
    resetDeviceFilters() {
      this.draft = defaults(this.today)
      this.applyDeviceFilters()
    },
    // 将表单当前值保存为正式查询条件，回到第一页。
    applyDeviceFilters() {
      this.applied = { ...this.draft }
      this.setPageIndex(1)
    },
    // 切换页码并按已确认的条件重新请求列表。
    setPageIndex(pageIndex) {
      this.pageIndex = pageIndex
      this.pageQueryDeviceStatus()
    },
    // 更新每页条数。从第一页重新加载。
    setPageSize(pageSize) {
      this.pageSize = pageSize
      this.setPageIndex(1)
    },
    // 从本地看板接口读取当前页的设备状态和总台数。
    async pageQueryDeviceStatus() {
      this.busy = true
      this.error = ''
      try {
        const data = await postQuery('dashboard/query-device-status', { ...this.applied, pageIndex: this.pageIndex, pageSize: this.pageSize })
        // result 是当前页的记录，totalNum 是筛选后的总记录数。
        this.rows = data.result
        this.totalNum = data.totalNum
      } catch (error) {
        this.error = error.message
      } finally {
        this.busy = false
      }
    }
  }
}
</script>
