const fs = require('fs')
const path = require('path')

// 直接读取模板，避免项目路径里的 # 被当成模板路径的片段标记。
function setHtmlTemplate(optionsList) {
  const options = optionsList[0]
  options.templateContent = fs.readFileSync(path.join(__dirname, 'public/index.html'), 'utf8')
  return optionsList
}

module.exports = {
  // 正式构建的静态页面和脚本交由 ASP.NET Core 的 wwwroot 提供。
  outputDir: path.join(__dirname, '../CanteenDashboard.WebApi/wwwroot'),
  // 生产构建使用压缩后的文件，不输出对应的源码映射。
  productionSourceMap: false,
  // 独立运行 Vue 开发服务时，把 /api 请求转发到本地后端。
  devServer: { proxy: { '/api': 'http://127.0.0.1:5088' } },
  // 配置 HTML 插件如何读取 Vue 的入口页面。
  chainWebpack(config) {
    config.plugin('html').tap(setHtmlTemplate)
  }
}
