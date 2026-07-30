# Admin.NET 后端配置手册：如何修改数据库与中间件地址（新手版）

> 本手册面向第一次接触 Admin.NET 的开发者，说明如何修改数据库、Redis、OSS、事件总线等中间件地址，以及当前环境状态。
>
> 适用范围：`Admin.NET-v2` 项目。

---

## 0. 先懂这一句话

Admin.NET 后端的入口配置只告诉 Furion 去哪里扫描配置文件，**真正的数据库连接、Redis 地址、OSS 地址**都在 `Configuration/` 目录下的 JSON 文件里。

配置文件改完，后端启动时就会自动连接新的数据库和中间件。

---

## 1. 配置文件在哪里

### 1.1 入口项目里的“扫描声明”

打开文件：

```text
Admin.NET-v2/Admin.NET/Admin.NET.Web.Entry/appsettings.json
Admin.NET-v2/Admin.NET/Admin.NET.Web.Entry/appsettings.Development.json
```

内容只有一行关键配置：

```json
{
  "ConfigurationScanDirectories": [ "Configuration", "" ]
}
```

含义：Furion 启动时，会自动合并以下位置的 `.json` 配置文件：

- 与 DLL 同级的 `Configuration/` 目录
- 当前运行目录

### 1.2 仓库中提供的参考配置

真正的运行配置示例在：

```text
Admin.NET-v2/docker/app/Configuration/
├── App.json        # 端口、CORS、Swagger/SnowId/密码加密
├── Database.json   # 数据库类型和连接字符串
├── Cache.json      # Redis / 内存缓存 / SignalR Redis 后端
├── EventBus.json   # 事件总线：Memory / Redis / RabbitMQ / Kafka
├── Logging.json    # 日志、审计
├── OAuth.json      # 第三方登录
└── Upload.json     # 本地上传 / OSS / MinIO
```

### 1.3 本地开发时 Configuration 目录放哪里

| 运行方式 | Configuration 目录位置 |
| --- | --- |
| `dotnet run` 本地启动 | 复制到 `Admin.NET.Web.Entry/Configuration/` |
| `dotnet publish` 发布后 | 复制到发布输出目录的 `Configuration/` |
| Docker 运行 | 挂载到容器内的 `/app/Configuration/` |
| IIS 部署 | 复制到站点根目录的 `Configuration/` |

---

## 2. 如何修改数据库地址

### 2.1 打开 Database.json

```text
Admin.NET-v2/docker/app/Configuration/Database.json
```

### 2.2 看懂默认配置

```json
{
  "DbConnection": {
    "ConnectionConfigs": [
      {
        "DbType": "Sqlite",
        "ConnectionString": "DataSource=./Admin.NET.db",
        "DbSettings": {
          "EnableInitDb": true,      // 自动创建数据库
          "EnableDiffLog": false,
          "EnableUnderLine": false
        },
        "TableSettings": {
          "EnableInitTable": true,   // 自动创建表
          "EnableIncreTable": false
        },
        "SeedSettings": {
          "EnableInitSeed": true,    // 自动写入种子数据
          "EnableIncreSeed": false
        }
      }
    ]
  }
}
```

### 2.3 改成 MySQL

```json
{
  "DbConnection": {
    "ConnectionConfigs": [
      {
        "DbType": "MySql",
        "ConnectionString": "Server=localhost;Port=3306;Database=admin;Uid=root;Pwd=root;Charset=utf8mb4;",
        "DbSettings": {
          "EnableInitDb": true,
          "EnableDiffLog": false,
          "EnableUnderLine": false
        },
        "TableSettings": {
          "EnableInitTable": true,
          "EnableIncreTable": false
        },
        "SeedSettings": {
          "EnableInitSeed": true,
          "EnableIncreSeed": false
        }
      }
    ]
  }
}
```

### 2.4 改成 PostgreSQL

```json
{
  "DbConnection": {
    "ConnectionConfigs": [
      {
        "DbType": "PostgreSQL",
        "ConnectionString": "Host=localhost;Port=5432;Database=admin;Username=postgres;Password=postgres;",
        "DbSettings": {
          "EnableInitDb": true,
          "EnableDiffLog": false,
          "EnableUnderLine": false
        },
        "TableSettings": {
          "EnableInitTable": true,
          "EnableIncreTable": false
        },
        "SeedSettings": {
          "EnableInitSeed": true,
          "EnableIncreSeed": false
        }
      }
    ]
  }
}
```

### 2.5 心忆轻训模块特别注意

心忆轻训的 DDL 脚本位于：

```text
Admin.NET-v2/docs/xinyi/sql/xinyi_postgresql_schema.sql
```

也就是说，心忆轻训模块**默认按 PostgreSQL 设计**。如果你用 MySQL，需要把 DDL 对应改成 MySQL 语法，或者直接用 PostgreSQL。

### 2.6 生产环境建议

- 关闭 `EnableInitTable` 和 `EnableInitSeed`，改用手动执行迁移脚本。
- 不要把数据库密码写成 `root`/`123456`。
- 不要把生产连接字符串提交到 Git。

---

## 3. 如何修改 Redis 地址

### 3.1 打开 Cache.json

```text
Admin.NET-v2/docker/app/Configuration/Cache.json
```

### 3.2 默认 Redis 配置

```json
{
  "Cache": {
    "Prefix": "adminnet_",
    "CacheType": "Redis",
    "Redis": {
      "Configuration": "server=redis:6379;password=123456;db=5;",
      "Prefix": "adminnet_",
      "MaxMessageSize": "1048576"
    }
  }
}
```

### 3.3 改成本地 Redis

```json
{
  "Cache": {
    "Prefix": "adminnet_",
    "CacheType": "Redis",
    "Redis": {
      "Configuration": "server=localhost;password=123456;db=5;",
      "Prefix": "adminnet_",
      "MaxMessageSize": "1048576"
    }
  }
}
```

### 3.4 关闭 Redis 使用内存缓存（仅本地临时开发）

```json
{
  "Cache": {
    "Prefix": "adminnet_",
    "CacheType": "Memory"
  }
}
```

> 注意：多实例部署、SignalR 集群、分布式锁等场景必须使用 Redis，内存缓存不能替代。

### 3.5 SignalR 集群后端

如果启用了集群（`Cluster.Enabled = true`），还要改：

```json
{
  "Cluster": {
    "Enabled": true,
    "SignalR": {
      "RedisConfiguration": "localhost:6379,ssl=false,password=123456,defaultDatabase=5"
    }
  }
}
```

---

## 4. 如何修改事件总线地址

### 4.1 打开 EventBus.json

```text
Admin.NET-v2/docker/app/Configuration/EventBus.json
```

### 4.2 默认使用内存

```json
{
  "EventBus": {
    "EventSourceType": "Memory"
  }
}
```

### 4.3 改成 RabbitMQ

```json
{
  "EventBus": {
    "EventSourceType": "RabbitMQ",
    "RabbitMQ": {
      "UserName": "adminnet",
      "Password": "adminnet++123456",
      "HostName": "localhost",
      "Port": 5672
    }
  }
}
```

---

## 5. 如何修改 OSS / 文件存储地址

### 5.1 打开 Upload.json

```text
Admin.NET-v2/docker/app/Configuration/Upload.json
```

### 5.2 默认本地上传

```json
{
  "Upload": {
    "Path": "upload/{yyyy}/{MM}/{dd}",
    "MaxSize": 51200
  }
}
```

### 5.3 改成 MinIO

```json
{
  "OSSProvider": {
    "Enabled": true,
    "Provider": "Minio",
    "Endpoint": "localhost:9000",
    "AccessKey": "admin",
    "SecretKey": "admin123456",
    "IsEnableHttps": false,
    "Bucket": "admin.net"
  }
}
```

---

## 6. 如何修改后端监听地址

### 6.1 打开 App.json

```text
Admin.NET-v2/docker/app/Configuration/App.json
```

### 6.2 修改端口

```json
{
  "Urls": "http://*:5005"
}
```

或开发环境只监听本地：

```json
{
  "Urls": "http://localhost:5005"
}
```

也可以改 `launchSettings.json`：

```text
Admin.NET-v2/Admin.NET/Admin.NET.Web.Entry/Properties/launchSettings.json
```

---

## 7. 前端如何连到后端

### 7.1 开发环境

```text
Admin.NET-v2/Web/.env.development
```

```text
VITE_API_URL = http://localhost:5005
```

### 7.2 生产环境

```text
Admin.NET-v2/Web/.env.production
```

填写真实后端地址：

```text
VITE_API_URL = https://your-api-domain.com
```

---

## 8. 修改后怎么验证

### 8.1 确认 SDK 版本

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' --version
```

必须输出根目录 `global.json` 锁定的 `10.0.302`，否则不能作为验收依据。

### 8.2 复制 Configuration 到入口项目

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET\Admin.NET.Web.Entry
New-Item -ItemType Directory -Force -Path .\Configuration
Copy-Item ..\..\docker\app\Configuration\*.json .\Configuration\
```

### 8.3 编辑连接字符串

修改 `Configuration/Database.json`、`Configuration/Cache.json` 等。

### 8.4 构建

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' build .\Admin.NET.sln -f net10.0
```

### 8.5 启动

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' run --project .\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj -f net10.0
```

启动后观察控制台：

- 数据库初始化成功
- Redis 连接成功
- 监听 `http://localhost:5005`

然后打开浏览器访问：

```text
http://localhost:5005
```

---

## 9. 常见问题

### Q1：改了 Database.json，启动还是报错“找不到数据库”

A：确认 `Configuration` 目录是否复制到了正确的运行目录。`dotnet run` 时，应放在 `Admin.NET.Web.Entry/Configuration/` 下。

### Q2：Redis 连接不上

A：检查 `Cache.json` 中的 `server=` 地址、端口、密码、DB 号；确认 Redis 服务已启动；检查防火墙。

### Q3：用 Docker 启动时连不上 mysql/redis

A：Docker 内部服务名和宿主机不同。`docker-compose.yml` 中 Redis 服务名是 `redis`，MySQL 服务名是 `mysql`，所以 `Cache.json` 用 `server=redis:6379`，`Database.json` 用 `mysql:3306`。本地 `dotnet run` 时要改回 `localhost`。

### Q4：启动后数据库表没创建

A：确认 `Database.json` 中 `EnableInitDb`、`EnableInitTable` 都为 `true`，且数据库账号有建表权限。

### Q5：为什么不要改 `appsettings.json` 里的数据库连接

A：`appsettings.json` 只声明扫描目录，没有写数据库连接。Furion 会把 `Configuration/` 下的所有 JSON 合并，真正的数据库连接在 `Database.json` 里。

---

## 10. 当前环境状态：⚠️ 测试服务器已提供

> 🚨 **当前环境状态**
>
> 测试服务器已配置：
> - PostgreSQL：`10.11.186.154:5432`（账号 `postgres` / `postgres`）
> - Redis：`10.11.186.154:6379`（密码 `haiwei@123`）
> - Kafka：`10.11.186.152:9092`
> - MinIO：`10.11.186.152:9000`（账号 `miniodamin` / `haiwei@123`）
>
> 本地开发环境（`Admin.NET.Web.Entry/Configuration/`）已完成配置，可直接 `dotnet run` 连接测试服务器。前端 `.env.development` 保持 `http://localhost:5005` 即可。

---

## 11. 实际本地测试环境配置（已生效）

项目已配置本地测试环境，不使用 Docker，后端直接 `dotnet run` 连接远程测试服务器。

### 11.1 测试服务器信息

| 服务 | 地址 | 账号 | 密码 |
| --- | --- | --- | --- |
| PostgreSQL | `10.11.186.154:5432` | `postgres` | `postgres` |
| Redis | `10.11.186.154:6379` | — | `haiwei@123` |
| Kafka | `10.11.186.152:9092` | — | — |
| MinIO | `10.11.186.152:9000` | `miniodamin` | `haiwei@123` |

### 11.2 本地运行配置位置

```text
Admin.NET-v2/Admin.NET/Admin.NET.Web.Entry/Configuration/
├── App.json
├── Database.json      # PostgreSQL
├── Cache.json         # Redis
├── EventBus.json      # Memory（Kafka 已记录地址，但当前框架仅实现 RabbitMQ）
├── Logging.json
├── OAuth.json
└── Upload.json        # MinIO
```

### 11.3 关键配置值

**Database.json**

```json
{
  "DbConnection": {
    "ConnectionConfigs": [
      {
        "DbType": "PostgreSQL",
        "ConnectionString": "Host=10.11.186.154;Port=5432;Database=admin;Username=postgres;Password=postgres;"
      }
    ]
  }
}
```

**Cache.json**

```json
{
  "Cache": {
    "CacheType": "Redis",
    "Redis": {
      "Configuration": "server=10.11.186.154;password=haiwei@123;db=5;"
    }
  },
  "Cluster": {
    "Enabled": true,
    "SignalR": {
      "RedisConfiguration": "10.11.186.154:6379,ssl=false,password=haiwei@123,defaultDatabase=5"
    }
  }
}
```

**Upload.json**

```json
{
  "OSSProvider": {
    "Enabled": true,
    "Provider": "Minio",
    "Endpoint": "10.11.186.152:9000",
    "AccessKey": "miniodamin",
    "SecretKey": "haiwei@123",
    "IsEnableHttps": false,
    "Bucket": "admin.net"
  }
}
```

### 11.4 启动命令

```powershell
cd C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Admin.NET
& 'C:\Program Files\dotnet\dotnet.exe' build .\Admin.NET.sln -f net10.0
& 'C:\Program Files\dotnet\dotnet.exe' run --project .\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj -f net10.0
```

前端保持 `.env.development` 中的 `VITE_API_URL = http://localhost:5005` 即可，因为后端在本地运行。

### 11.5 注意事项

- 首次启动前确认测试服务器可访问。
- 确认 `admin` 数据库在 PostgreSQL 中已存在，或 `EnableInitDb=true` 能自动创建。
- 若启动时报 Redis 相关错误，请确认 `10.11.186.154:6379` 可访问且密码正确。
- 当前 EventBus 使用 `Memory`，Kafka 地址已预留；若需启用 Kafka，需确认 Admin.NET 版本是否支持 Kafka 事件源。

## 12. 延伸学习

- ASP.NET Core 配置系统
- Furion 配置扫描
- SqlSugar 多数据库支持
- Redis 连接字符串格式
- Docker Compose 网络与服务名
- Secret / 环境变量管理（不要把密码提交到 Git）
