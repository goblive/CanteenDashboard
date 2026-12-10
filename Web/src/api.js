// 统一以 POST 调用后端业务接口，返回数据或抛出错误。
export async function post(path, body = {}) {
  const response = await fetch('/api/' + path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  })
  // HTTP 请求失败时，优先把后端给出的说明显示在页面上。
  if (!response.ok) {
    let message = '请求失败，请检查查询条件。'
    try {
      const data = await response.json()
      if (data && data.message) message = data.message
    } catch {
      // 返回内容无法读取时，沿用通用提示。
    }
    throw new Error(message)
  }
  // 204 表示操作成功且没有响应内容，可以直接返回空值。
  return response.status === 204 ? null : response.json()
}

// 查询时省略空筛选项，同时保留分页数字和布尔值。
export function postQuery(path, filter) {
  const criteria = {}
  for (const [key, value] of Object.entries(filter)) {
    if (value !== '' && value != null) criteria[key] = value
  }
  return post(path, criteria)
}
