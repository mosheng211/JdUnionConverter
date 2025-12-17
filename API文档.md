# 京东联盟转链工具 API 文档

## 基本信息

- **服务地址**: `http://127.0.0.1:7777`
- **数据格式**: JSON
- **字符编码**: UTF-8

---

## 接口列表

### 1. 转换商品链接 (POST)

将京东商品链接转换为联盟推广链接。

**请求地址**: `POST /convert`

**请求头**:
```
Content-Type: application/json
```

**请求参数**:
| 参数名 | 类型 | 必填 | 说明 |
|--------|------|------|------|
| url | string | 是 | 京东商品链接 |

**请求示例**:
```json
{
    "url": "https://item.jd.com/100012043978.html"
}
```

**cURL 示例**:
```bash
curl -X POST http://127.0.0.1:7777/convert \
  -H "Content-Type: application/json" \
  -d '{"url": "https://item.jd.com/100012043978.html"}'
```

**成功响应**:
```json
{
    "success": true,
    "data": {
        "code": 200,
        "data": {
            "clickURL": "https://u.jd.com/xxxxxxxx",
            "shortURL": "https://u.jd.com/xxxxxxxx"
        }
    }
}
```

**失败响应**:
```json
{
    "success": false,
    "message": "错误信息"
}
```

---

### 2. 转换商品链接 (GET)

使用GET方式转换链接，适合简单调用场景。

**请求地址**: `GET /convert?url={商品链接}`

**请求参数**:
| 参数名 | 类型 | 必填 | 说明 |
|--------|------|------|------|
| url | string | 是 | 京东商品链接（需URL编码） |

**请求示例**:
```
GET http://127.0.0.1:7777/convert?url=https%3A%2F%2Fitem.jd.com%2F100012043978.html
```

**cURL 示例**:
```bash
curl "http://127.0.0.1:7777/convert?url=https%3A%2F%2Fitem.jd.com%2F100012043978.html"
```

---

### 3. 服务状态查询

查询服务运行状态和浏览器就绪状态。

**请求地址**: `GET /status`

**cURL 示例**:
```bash
curl http://127.0.0.1:7777/status
```

**响应示例**:
```json
{
    "success": true,
    "browserReady": true,
    "serverPort": 7777
}
```

**字段说明**:
| 字段 | 类型 | 说明 |
|------|------|------|
| success | boolean | 请求是否成功 |
| browserReady | boolean | 浏览器是否就绪（需登录京东联盟后为true） |
| serverPort | number | 服务端口号 |

---

### 4. 服务信息

获取服务基本信息和可用接口列表。

**请求地址**: `GET /`

**cURL 示例**:
```bash
curl http://127.0.0.1:7777/
```

**响应示例**:
```json
{
    "success": true,
    "message": "京东联盟转链服务",
    "endpoints": [
        "POST /convert - body: {\"url\": \"商品链接\"}",
        "GET /convert?url=商品链接",
        "GET /status"
    ]
}
```

---

## 代码调用示例

### Python
```python
import requests

# POST 方式
response = requests.post(
    'http://127.0.0.1:7777/convert',
    json={'url': 'https://item.jd.com/100012043978.html'}
)
result = response.json()
print(result)

# GET 方式
response = requests.get(
    'http://127.0.0.1:7777/convert',
    params={'url': 'https://item.jd.com/100012043978.html'}
)
result = response.json()
print(result)
```

### JavaScript (Node.js)
```javascript
const axios = require('axios');

// POST 方式
axios.post('http://127.0.0.1:7777/convert', {
    url: 'https://item.jd.com/100012043978.html'
}).then(res => {
    console.log(res.data);
});

// GET 方式
axios.get('http://127.0.0.1:7777/convert', {
    params: { url: 'https://item.jd.com/100012043978.html' }
}).then(res => {
    console.log(res.data);
});
```

### JavaScript (浏览器 Fetch)
```javascript
// POST 方式
fetch('http://127.0.0.1:7777/convert', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ url: 'https://item.jd.com/100012043978.html' })
})
.then(res => res.json())
.then(data => console.log(data));
```

### C#
```csharp
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;

var client = new HttpClient();
var content = new StringContent(
    JsonConvert.SerializeObject(new { url = "https://item.jd.com/100012043978.html" }),
    Encoding.UTF8,
    "application/json"
);

var response = await client.PostAsync("http://127.0.0.1:7777/convert", content);
var result = await response.Content.ReadAsStringAsync();
Console.WriteLine(result);
```

### PHP
```php
<?php
$data = json_encode(['url' => 'https://item.jd.com/100012043978.html']);

$ch = curl_init('http://127.0.0.1:7777/convert');
curl_setopt($ch, CURLOPT_POST, true);
curl_setopt($ch, CURLOPT_POSTFIELDS, $data);
curl_setopt($ch, CURLOPT_HTTPHEADER, ['Content-Type: application/json']);
curl_setopt($ch, CURLOPT_RETURNTRANSFER, true);

$result = curl_exec($ch);
curl_close($ch);

print_r(json_decode($result, true));
```

---

## 注意事项

1. **登录要求**: 使用转链功能前，需要先在工具界面登录京东联盟账号
2. **Cookie管理**: 可通过菜单 `Cookie → 设置Cookie` 手动导入Cookie
3. **超时时间**: 转链请求最长等待30秒
4. **CORS支持**: 服务已启用跨域支持，可从浏览器直接调用

---

## 错误码说明

| 错误信息 | 说明 |
|----------|------|
| 缺少url参数 | 请求中未提供url参数 |
| 浏览器未就绪，请先登录京东联盟 | 需要先登录京东联盟账号 |
| 无法获取浏览器Frame | 浏览器内部错误 |
| 请求超时或未获取到结果 | 京东API响应超时 |

## 截图

### GET

![image-20251217173609056](https://img.msblog.cc/img/image-20251217173609056.png)

### POST

![image-20251217173900671](https://img.msblog.cc/img/image-20251217173900671.png)
