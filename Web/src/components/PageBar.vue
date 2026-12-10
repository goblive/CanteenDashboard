<template>
  <div v-if="total > 0" class="page-bar">
    <!-- 将页码变更发给父组件，由父组件重新调用后端接口。 -->
    <button class="action" :disabled="busy || page===1" @click="$emit('page', page-1)">上一页</button>
    <span class="snapshot">第 {{page}} / {{lastPage}} 页</span>
    <button class="action" :disabled="busy || page>=lastPage" @click="$emit('page', page+1)">下一页</button>
    <label class="snapshot">每页 <select :value="size" :disabled="busy" @change="$emit('size', Number($event.target.value))">
      <option :value="20">20</option><option :value="50">50</option><option :value="100">100</option>
    </select></label>
  </div>
</template>

<script>
export default {
  props: {
    // 符合条件的记录总数，用来计算总页数。
    total: Number,
    // 当前页码，从 1 开始。
    page: Number,
    // 每页显示的条数。
    size: Number,
    // 是否正在查询，用来控制分页按钮。
    busy: Boolean
  },
  computed: {
    // 根据结果总条数和每页条数计算总页数，向上取整。
    lastPage() {
      return Math.max(1, Math.ceil(this.total / this.size))
    }
  }
}
</script>
