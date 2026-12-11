<template>
  <div v-if="totalNum > 0" class="page-bar">
    <!-- 将页码变更发给父组件，由父组件重新调用后端接口。 -->
    <button class="action" :disabled="busy || pageIndex===1" @click="$emit('page-index', pageIndex-1)">上一页</button>
    <span class="snapshot">第 {{pageIndex}} / {{lastPage}} 页</span>
    <button class="action" :disabled="busy || pageIndex>=lastPage" @click="$emit('page-index', pageIndex+1)">下一页</button>
    <label class="snapshot">每页 <select :value="pageSize" :disabled="busy" @change="$emit('page-size', Number($event.target.value))">
      <option :value="20">20</option><option :value="50">50</option><option :value="100">100</option>
    </select></label>
  </div>
</template>

<script>
export default {
  props: {
    // 符合条件的记录总数，用来计算总页数。
    totalNum: Number,
    // 当前页码，从 1 开始。
    pageIndex: Number,
    // 每页显示的条数。
    pageSize: Number,
    // 是否正在查询，用来控制分页按钮。
    busy: Boolean
  },
  computed: {
    // 根据结果总条数和每页条数计算总页数，向上取整。
    lastPage() {
      return Math.max(1, Math.ceil(this.totalNum / this.pageSize))
    }
  }
}
</script>
