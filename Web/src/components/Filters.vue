<template>
  <!-- 提交时向父组件发出查询事件，prevent 取消浏览器原本的表单跳转。 -->
  <form class="filters" @submit.prevent="$emit('query')">
    <!-- 父组件决定哪些筛选项显示，当前组件统一传递输入变化。 -->
    <template v-if="dates">
      <label class="field">开始日期<input type="date" :value="value.from" :max="value.to" @input="change('from', $event)"></label>
      <label class="field">结束日期<input type="date" :value="value.to" :min="value.from" @input="change('to', $event)"></label>
    </template>
    <label v-if="month" class="field">补贴归属月份<input type="month" required :value="value.month" @input="change('month', $event)"></label>
    <label v-if="keywordLabel" class="field">{{keywordLabel}}<input type="search" :value="value.keyword" :placeholder="keywordLabel==='设备'?'设备名称或编号':'姓名或工号'" @input="change('keyword', $event)"></label>
    <label v-if="canteens" class="field">食堂<select :value="value.canteenId" @change="change('canteenId', $event)">
      <option value="">全部食堂</option><option v-for="item in canteens" :key="item.canteenId" :value="item.canteenId">{{item.canteenName}}</option>
    </select></label>
    <label v-if="organizations" class="field">组织<select :value="value.orgId" @change="change('orgId', $event)">
      <option value="">全部组织</option><option v-for="item in organizations" :key="item.orgId" :value="item.orgId">{{item.orgFullName}}</option>
    </select></label>
    <label v-if="types" class="field">{{typeLabel}}<select :value="value[typeField]" @change="change(typeField, $event)">
      <option value="">全部</option><option v-for="item in types" :key="item.id" :value="item.id">{{item.name}}</option>
    </select></label>
    <div class="actions"><button class="action primary" :disabled="busy">查询</button><button type="button" class="action" :disabled="busy" @click="$emit('reset')">重置</button></div>
  </form>
</template>

<script>
export default {
  props: {
    // 父页面通过 v-model 传入的筛选条件。
    value: { type: Object, required: true },
    // 是否显示开始和结束日期。
    dates: Boolean,
    // 是否显示补贴归属月份。
    month: Boolean,
    // 关键字输入框的标题，有值时显示输入框。
    keywordLabel: String,
    // 食堂和超市下拉选项。
    canteens: Array,
    // 组织下拉选项。
    organizations: Array,
    // 入账类型或通讯状态的下拉选项。
    types: Array,
    // 类型选择写入的筛选字段，默认为 tradeType。
    typeField: { type: String, default: 'tradeType' },
    // 类型下拉的显示标题，默认「入账类型」。
    typeLabel: { type: String, default: '入账类型' },
    // 是否正在请求，用于控制查询和重置按钮。
    busy: Boolean
  },
  methods: {
    // 将更新后的筛选对象通过 input 事件交回父组件的 v-model。
    change(field, event) {
      // 先复制 value 再修改当前字段，父组件仍负责保存筛选对象。
      this.$emit('input', { ...this.value, [field]: event.target.value })
    }
  }
}
</script>
