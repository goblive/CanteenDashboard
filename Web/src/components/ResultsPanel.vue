<template>
  <section class="panel">
    <div class="panel-heading">
      <div><h2>{{title}}</h2><p v-if="subtitle" class="snapshot">{{subtitle}}</p></div>
      <div class="actions">
        <span class="snapshot count">{{totalNum}} {{unit}}</span>
        <!-- 给各页面留出放操作按钮的位置，例如确认核对和标准设置。 -->
        <slot name="actions"/>
      </div>
    </div>
    <p v-if="note" class="subsidy-note">{{note}}</p>
    <!-- 没有数据且已经显示说明时，隐藏空表格。分页事件继续传回页面组件。 -->
    <result-table v-if="rows.length || !note" :columns="columns" :rows="rows" :title="title">
      <!-- 页面可以按列名自定义单元格，其他列继续用表格的默认格式。 -->
      <template v-for="(_, name) in $scopedSlots" v-slot:[name]="cell">
        <slot :name="name" v-bind="cell"/>
      </template>
    </result-table>
    <page-bar :total-num="totalNum" :page-index="pageIndex" :page-size="pageSize" :busy="busy" @page-index="$emit('page-index', $event)" @page-size="$emit('page-size', $event)"/>
  </section>
</template>

<script>
import ResultTable from './ResultTable.vue'
import PageBar from './PageBar.vue'

export default {
  // 结果区注册的表格和分页组件。
  components: { ResultTable, PageBar },
  props: {
    // 结果卡片标题。
    title: String,
    // 标题下方的小字，例如归属月份。
    subtitle: String,
    // 暂无数据或加载时的提示。
    note: String,
    // 传给表格的列配置。
    columns: Array,
    // 传给表格的当前页数据。
    rows: Array,
    // 筛选后的总条数。
    totalNum: Number,
    // 当前页码。
    pageIndex: Number,
    // 每页显示的条数。
    pageSize: Number,
    // 总条数旁的单位，默认「笔」。
    unit: { type: String, default: '笔' },
    // 是否正在请求数据，用来控制分页按钮。
    busy: Boolean
  }
}
</script>
