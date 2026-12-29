<template>
  <div id="app">
    <header class="topbar">
      <div class="brand"><span class="mark" aria-hidden="true"><i/><i/><i/><i/></span>智慧食堂数据看板</div>
    </header>
    <div class="layout">
      <aside class="sidebar">
        <nav aria-label="看板导航">
          <button v-for="page in pages" :key="page.id" :aria-current="area===page.id?'page':null" @click="openDashboard(page.id)">{{page.label}}</button>
        </nav>
      </aside>
      <main>
        <div class="page-heading">
          <h1>{{pageTitle}}</h1>
          <div class="heading-actions">
            <!-- 手动同步返回后触发刷新，本地入库时间也跟着更新。 -->
            <manual-sync v-if="area==='manager'" @synced="refreshDashboardStatus"/>
            <span class="snapshot">本地入库 {{lastSync}}</span>
          </div>
        </div>
        <p v-if="error" class="error notice" role="alert">{{error}}</p>
        <p v-if="sourceFailed" class="notice" role="status">部分数据最近同步失败，页面展示已入库记录。</p>
        <!-- 先取得后端提供的业务日期，再挂载当前看板。 -->
        <template v-if="meta.today">
          <manager-dashboard v-if="area==='manager'" :today="meta.today" :version="version" @sources="sources=$event"/>
          <personal-dashboard v-else-if="area==='personal'" :today="meta.today" @sources="sources=$event"/>
          <device-dashboard v-else :today="meta.today" @sources="sources=$event"/>
        </template>
        <p v-else-if="!error" class="snapshot" role="status">正在读取看板…</p>
      </main>
    </div>
  </div>
</template>

<script>
import { post } from './api'
import { time } from './display'
import ManualSync from './components/ManualSync.vue'
import ManagerDashboard from './views/ManagerDashboard.vue'
import PersonalDashboard from './views/PersonalDashboard.vue'
import DeviceDashboard from './views/DeviceDashboard.vue'

// 左侧导航选项。id 是页面编号，label 是显示标题。
const pages = [
  { id: 'manager', label: '管理者看板' },
  { id: 'personal', label: '个人看板' },
  { id: 'devices', label: '设备状态' }
]

export default {
  // 页面注册的三个看板组件和手动同步弹窗。
  components: { ManagerDashboard, PersonalDashboard, DeviceDashboard, ManualSync },
  // 初始化根页面状态，进入时直接显示管理者看板。
  data() {
    return {
      // 左侧导航页列表。
      pages,
      // 当前打开的看板编号。
      area: 'manager',
      // 后端返回的公共信息。today 是业务日期，sync 是各模块同步摘要。
      meta: { today: '', sync: [] },
      // 当前页面依赖的同步模块编号。
      sources: [],
      // 公共信息刷新次数，用于通知子页面重新查询。
      version: 0,
      // 读取公共信息失败时的提示。
      error: ''
    }
  },
  computed: {
    // 根据当前导航项取得页面标题。
    pageTitle() {
      for (const page of this.pages) {
        if (page.id === this.area) return page.label
      }
      return ''
    },
    // 从所有同步记录中，只找当前看板依赖的模块。
    relevantSync() {
      const modules = []
      for (const row of this.meta.sync) {
        if (this.sources.includes(row.dataset)) modules.push(row)
      }
      return modules
    },
    // 显示依赖模块中最早的成功入库时间。任一模块没有成功记录时显示等待同步。
    lastSync() {
      const dates = []
      for (const row of this.relevantSync) {
        if (row.lastSuccess) dates.push(row.lastSuccess)
      }
      if (!dates.length || dates.length !== this.sources.length) return '等待同步'
      dates.sort()
      return time(dates[0])
    },
    // 当前看板依赖的模块中，只要有一个最近同步失败就显示提示。
    sourceFailed() {
      for (const row of this.relevantSync) {
        if (row.failed) return true
      }
      return false
    }
  },
  // Vue 创建根组件后，先读取当前日期和同步进度。
  created() {
    this.refreshDashboardStatus()
  },
  methods: {
    // 切换左侧导航，并重新读取新页面所需的公共信息。
    async openDashboard(area) {
      if (this.area === area) return
      this.area = area
      await this.refreshDashboardStatus()
    },
    // 请求后端公共信息，并增加版本号通知已打开的管理者看板重新加载。
    async refreshDashboardStatus() {
      this.error = ''
      try {
        this.meta = await post('dashboard/query-dashboard-status')
        // 子组件的 watch 监听 version 变化，在手动同步完成后刷新当前数据。
        this.version++
      } catch (error) {
        this.error = error.message
      }
    }
  }
}
</script>
