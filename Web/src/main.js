import Vue from 'vue'
import App from './App.vue'
// 在前端入口加载看板共用的样式。
import './dashboard.css'

// 关闭 Vue 启动时输出的生产模式提示。
Vue.config.productionTip = false
// Vue 用这个方法创建 App 根组件。
function renderApp(createElement) {
  return createElement(App)
}

// 把 App 挂载到 index.html 中的 #app 节点。
new Vue({ render: renderApp }).$mount('#app')
