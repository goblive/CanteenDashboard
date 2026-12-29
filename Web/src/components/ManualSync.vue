<template>
  <div>
    <button type="button" class="action" @click="openSyncDialog">同步数据</button>
    <dialog ref="dialog" class="sync-dialog" aria-labelledby="sync-title" @cancel="onSyncDialogCancel">
      <form @submit.prevent="runSelectedSyncModules">
        <h2 id="sync-title">同步数据</h2>
        <!-- 复选框的值是模块 ID，选中的 ID 收集到 selected 数组。 -->
        <fieldset class="sync-modules" :disabled="busy">
          <legend>勾选要同步的模块</legend>
          <label v-for="module in modules" :key="module.dataset">
            <input type="checkbox" v-model="selected" :value="module.dataset">{{module.name}}
          </label>
        </fieldset>
        <p v-if="busy" role="status" class="snapshot">正在同步所选模块…</p>
        <p v-if="error" class="error" role="alert">{{error}}</p>
        <ul v-if="results.length" class="sync-results" aria-label="同步结果" aria-live="polite">
          <li v-for="result in results" :key="result.dataset" :class="result.success?'success':'error'">
            {{result.name}} · {{result.success?'已同步':result.message}}
          </li>
        </ul>
        <div class="actions sync-actions">
          <button type="button" class="action" :disabled="busy" @click="$refs.dialog.close()">{{results.length?'关闭':'取消'}}</button>
          <button class="action primary" :disabled="busy || !selected.length">开始同步</button>
        </div>
      </form>
    </dialog>
  </div>
</template>

<script>
import { post } from '../api'

export default {
  // 保存弹窗的可选模块、勾选结果、执行状态和错误提示。
  data() {
    return {
      // 后端提供的可同步模块选项。
      modules: [],
      // 当前勾选的模块编号，提交时会直接发送这组值。
      selected: [],
      // 本轮同步结果，每个模块一条。
      results: [],
      // 同步是否进行中，用于控制弹窗和按钮。
      busy: false,
      // 读取模块或提交同步失败时显示的提示。
      error: ''
    }
  },
  methods: {
    // 打开同步弹窗并从后端读取本项目支持的同步模块。
    async openSyncDialog() {
      this.selected = []
      this.results = []
      this.error = ''
      this.$refs.dialog.showModal()
      try {
        this.modules = await post('dashboard/sync/query-available-modules')
      } catch (error) {
        this.error = error.message
      }
    },
    // 处理中按 Esc 时保留弹窗，便于继续等待结果。
    onSyncDialogCancel(event) {
      if (this.busy) event.preventDefault()
    },
    // 提交本次勾选的模块并展示各模块结果。
    async runSelectedSyncModules() {
      // busy 用于阻止重复提交。后端返回前，页面禁用同步操作。
      if (!this.selected.length || this.busy) return
      this.busy = true
      this.results = []
      this.error = ''
      try {
        this.results = await post('dashboard/sync/run-selected-modules', this.selected)
        // 通知根组件刷新本地查询结果和同步时间。
        this.$emit('synced')
      } catch (error) {
        this.error = error.message
      } finally {
        this.busy = false
      }
    }
  }
}
</script>
