# Admin.NET 前端手册：从零理解 Vue 后台管理系统

## 本文依据

### 已读取的本地文件

- `C:\D\WORK\NewP\LIUYUXIN\AGENTS.md`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\CLAUDE.md`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\README.md`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\package.json`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\vite.config.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\tsconfig.json`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\.env`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\.env.development`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\.env.production`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\main.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\router\index.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\router\backEnd.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\router\frontEnd.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\router\route.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\stores\themeConfig.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\stores\userInfo.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\stores\routesList.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\stores\tagsViewRoutes.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\utils\request.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\utils\axios-utils.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\utils\authFunction.ts`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\views\login\component\account.vue`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\views\system\user\index.vue`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\views\system\menu\component\editMenu.vue`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\docker\nginx\conf\nginx.conf`
- `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\docker\docker-compose.yml`

### 已通过源码确认

- 前端项目目录是 `C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`。
- `package.json` 声明项目版本 `2.4.33`、`packageManager` 为 `pnpm@11.5.0`、Node 要求 `>=22.0.0`。
- 实际依赖包含 Vue `^3.5.35`、Vite `^8.0.16`、TypeScript `^6.0.3`、Element Plus `^2.14.1`、Pinia `^3.0.4`、Axios `^1.17.0`、vue-i18n `^11.4.4`、`@microsoft/signalr` `^10.0.0`。
- `README.md` 写“Vite5”，但实际 `package.json` 是 Vite 8，本文以 `package.json` 为准。
- 默认开发端口来自 `.env` 的 `VITE_PORT = 8888`。
- 默认后端地址来自 `.env.development` 的 `VITE_API_URL = http://localhost:5005`。
- `vite.config.ts` 会把当前环境变量写入 `public/config.js`，运行 dev/build 可能改变该文件。
- `vite.config.ts` 只代理 `^/[Uu]pload` 到后端，普通接口请求依赖 `window.__env__.VITE_API_URL`。
- `src/main.ts` 创建 Vue 应用并注册 Pinia、Router、Element Plus、全局指令、全局字典组件 `GSysDict`、全局多语言组件 `GMultiLangInput`。
- 默认 `themeConfig.ts` 中 `isRequestRoutes: true`，即后端控制菜单和动态路由。
- 后端菜单接口在 `src/router/backEnd.ts` 中通过 `getAPI(SysMenuApi).apiSysMenuLoginMenuTreeGet()` 调用。
- 登录页在 `src/views/login/component/account.vue`，使用 `SysAuthApi.apiSysAuthLoginPost` 登录，前端用 `sm-crypto-v2` 的 SM2 公钥加密密码。
- Token 键名为 `access-token`，刷新 Token 键名为 `x-access-token`，封装在 `src/utils/axios-utils.ts` 和 `src/utils/request.ts`。
- 用户信息、按钮权限、字典、常量加载在 `src/stores/userInfo.ts`。
- 用户管理页面 `src/views/system/user/index.vue` 已使用 `ElTable`、`ElForm`、`ElPagination`、`v-auth`、`SysUserApi.apiSysUserPagePost`。
- 菜单编辑页面 `src/views/system/menu/component/editMenu.vue` 已确认菜单字段包含 `pid`、`type`、`title`、`name`、`path`、`component`、`permission`、`icon`、`isHide`、`isKeepAlive`、`isIframe` 等。
- 生成式 API 客户端在 `src/api-services`，插件 API 客户端在 `src/api-plugins`。

### 待确认

- 当前扫描未发现 `pnpm-lock.yaml`，依赖安装不是完全锁定复现。
- 当前未执行 `pnpm install`、`pnpm run dev`、`pnpm run build`，本文命令是基于源码脚本推导的操作指南。
- `api-services` 是生成代码，后端变更后是否必须提交生成结果，需结合团队流程确认。
- Docker 中端口、后端运行目标框架存在不一致，本文只分析，不修复。
- 官方在线文档中需要解锁的内容本文没有访问、绕过、抓取或复刻。

## 0. 给编程新手的阅读说明

### 1. 新手先懂这一句话

前端就是运行在浏览器里的界面工程，它负责把用户点击、表单输入和菜单权限转换成后端 API 请求，再把后端返回的数据展示成后台管理页面。

### 2. 这个东西是什么

Admin.NET 前端是一个单页应用，英文常叫 SPA。你打开 `http://localhost:8888` 后，浏览器先加载 HTML、JavaScript、CSS，然后 Vue 在浏览器里接管页面。用户点击“登录”“新增”“删除”时，前端通过 Axios 请求后端 `http://localhost:5005`，后端再访问数据库。

```mermaid
flowchart LR
    U["用户"] --> B["浏览器"]
    B --> F["Admin.NET 前端 Web"]
    F --> A["后端 API http://localhost:5005"]
    A --> D["数据库/缓存/文件服务"]
    D --> A --> F --> B
```

### 3. 它在 Admin.NET 项目里的位置

- 前端根目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`
- 页面源码：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\views`
- 路由源码：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\router`
- 请求封装：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\utils\axios-utils.ts`
- 生成 API：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web\src\api-services`

### 4. 源码导读

`src/main.ts` 是入口。可以把它理解成“前端程序的开机按钮”：

```ts
const app = createApp(App);
directive(app);
other.elSvg(app);
app.component('GSysDict', sysDict);
app.component('GMultiLangInput', multiLangInput);
app.use(pinia).use(router).use(ElementPlus).mount('#app');
```

关键意思：创建 Vue 应用、注册指令、注册全局组件、启用状态管理、启用路由、启用 Element Plus，然后挂载到页面上的 `#app`。

### 5. 实操步骤

1. 先把项目跑起来。
2. 登录。
3. 打开浏览器开发者工具。
4. 点一个菜单，比如“系统管理/用户管理”。
5. 在 Network 里看请求，在 Sources 里定位 Vue 文件。

### 6. 如何验证

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run dev
```

看到 Vite 输出本地访问地址，浏览器能打开登录页，就说明前端启动成功。后端没启动时，登录请求会失败，这是正常现象。

### 7. 常见错误

- 页面能打开但登录失败：通常是后端没启动、`VITE_API_URL` 配错、数据库配置没准备好。
- 页面空白：先看 Console 是否有 JavaScript 报错，再看 Network 是否有资源 404。
- 菜单不显示：先看 `SysMenuApi.apiSysMenuLoginMenuTreeGet()` 是否返回菜单，再看用户角色是否绑定菜单权限。

### 8. 延伸学习

学习关键词：HTML、CSS、JavaScript、TypeScript、Vue 3、Vite、Vue Router、Pinia、Axios、Element Plus。

## 1. 前端技术栈总览

### 1. 新手先懂这一句话

技术栈就是这个前端项目使用的一组工具：Vue 管页面，Vite 负责启动和打包，TypeScript 帮你提前发现类型错误，Element Plus 提供现成后台组件，Pinia 存全局状态，Axios 请求后端。

### 2. 这个东西是什么

- Vue 3：用于把数据变成页面的前端框架。
- Vite：开发服务器和打包工具，`pnpm run dev` 时由它启动热更新。
- TypeScript：给 JavaScript 加类型，减少“字段写错但运行时才报错”的问题。
- Element Plus：Vue 3 的 UI 组件库，项目大量使用 `el-table`、`el-form`、`el-dialog`。
- Pinia：Vue 官方推荐的状态管理库，用来存用户信息、路由列表、标签页、主题配置。
- Vue Router：前端路由库，让 `/system/user` 这种地址映射到某个 Vue 页面。
- Axios：HTTP 请求库，负责调用后端接口。
- SCSS：增强版 CSS，用变量、嵌套等方式组织样式。
- pnpm：包管理工具，负责安装 `node_modules`。

### 3. 它在 Admin.NET 项目里的位置

- 技术版本：`Web\package.json`
- Vite 配置：`Web\vite.config.ts`
- TypeScript 配置：`Web\tsconfig.json`
- 样式入口：`Web\src\theme\index.scss`
- Pinia 入口：`Web\src\stores\index.ts`

### 4. 源码导读

`package.json` 中真实版本如下：

```json
{
  "packageManager": "pnpm@11.5.0",
  "engines": { "node": ">=22.0.0" },
  "dependencies": {
    "vue": "^3.5.35",
    "vite": "^8.0.16",
    "element-plus": "^2.14.1",
    "pinia": "^3.0.4",
    "axios": "^1.17.0"
  }
}
```

注意：README 里写 Vue3 + Element-plus + Vite5，但源码配置为 Vite 8，所以开发、排错、依赖安装都以 `package.json` 为准。

### 5. 实操步骤

1. 看 `package.json` 的 `scripts`，知道能运行什么命令。
2. 看 `dependencies`，知道项目用了哪些库。
3. 看 `devDependencies`，知道构建、检查、编译依赖哪些工具。

### 6. 如何验证

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\node.exe --version
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd --version
```

Node 主版本应大于等于 22，pnpm 应接近 `11.5.0`。

### 7. 常见错误

- `pnpm` 命令不存在：使用本机绝对路径 `C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd`。
- Node 版本太低：Vite 8、TypeScript 6 等依赖可能无法正常运行。
- 依赖版本和 README 不一致：以 `package.json` 为准。

### 8. 延伸学习

官方学习入口：Vue Guide、Vite Guide、TypeScript Handbook、Element Plus 文档、Pinia 文档、Vue Router 文档。

## 2. 前端项目目录结构

### 1. 新手先懂这一句话

目录结构就是前端代码的“城市地图”，你先知道页面、请求、路由、状态分别住在哪里，改代码才不会迷路。

### 2. 这个东西是什么

`Web` 是一个完整前端工程。`src` 放主要源码，`public` 放静态资源和运行时配置，`.env*` 放环境变量。

### 3. 它在 Admin.NET 项目里的位置

| 目录 | 作用 | 新手什么时候会改 | 典型文件 | 常见错误 |
| --- | --- | --- | --- | --- |
| `Web` | 前端根目录 | 运行命令、安装依赖 | `package.json` | 在错误目录执行命令 |
| `src` | 源码根目录 | 写页面、路由、组件 | `main.ts` | 路径别名写错 |
| `src/api` | 手写 API | 少量非生成接口 | `api/login/index.ts` | 和生成 API 混用时找错文件 |
| `src/api-services` | 生成式 API 客户端 | 后端接口变更后重新生成 | `apis/sys-user-api.ts` | 直接手改生成文件后被覆盖 |
| `src/api-plugins` | 插件 API 客户端 | 插件页面调用接口 | `approvalFlow/api.ts` | 主系统 API 与插件 API 混淆 |
| `src/assets` | 图片、字体等资源 | 换 logo、静态图 | `logo.png` | 引用路径大小写错误 |
| `src/components` | 通用组件 | 多页面复用组件 | `sysDict/sysDict.vue` | 把业务强绑定写进通用组件 |
| `src/directive` | 自定义指令 | 权限、防抖、水波纹等 | `authDirective.ts` | 指令名写错 |
| `src/layout` | 后台整体布局 | 改菜单、顶部栏、标签页 | `layout/index.vue` | 布局组件和业务页面混改 |
| `src/router` | 路由 | 新增页面、排查菜单 | `backEnd.ts` | component 路径和真实文件不匹配 |
| `src/stores` | Pinia 全局状态 | 用户信息、主题、路由 | `userInfo.ts` | 把页面临时状态放全局 |
| `src/theme` | 全局样式 | 改主题色、暗黑模式 | `index.scss` | 全局样式污染组件 |
| `src/utils` | 工具函数 | 请求、下载、时间、存储 | `axios-utils.ts` | 工具函数隐式改全局状态 |
| `src/views` | 业务页面 | 新增/修改页面 | `system/user/index.vue` | 文件名和菜单 component 不一致 |
| `public` | 静态公开目录 | 运行时配置、favicon | `config.js` | 手改后被 Vite 覆盖 |
| `.env*` | 环境变量 | 改端口/API 地址 | `.env.development` | 把生产密钥提交到仓库 |

### 4. 源码导读

本项目配置了路径别名：

```ts
const alias = {
  '/@': pathResolve('./src/')
};
```

所以 `import { getAPI } from '/@/utils/axios-utils'` 等价于从 `Web/src/utils/axios-utils.ts` 导入。

### 5. 实操步骤

新增一个系统页面时，一般会碰这些位置：

1. `src/views/system/xxx/index.vue`：页面。
2. 后台菜单管理：配置菜单 `component` 为 `/system/xxx/index`。
3. `src/api-services`：使用生成 API。
4. `src/components`：如果有可复用弹窗或选择器，再抽组件。

### 6. 如何验证

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build
```

构建能通过，且打开页面时没有组件路径 404，说明目录引用基本正确。

### 7. 常见错误

- 菜单 component 写成 `system/user/index` 但实际文件在 `views/system/users/index.vue`：动态导入匹配失败。
- 在 `src/api-services` 手改生成代码：下次生成会丢失。
- `public/config.js` 手工改了但运行 dev 后又变：`vite.config.ts` 每次会写入。

### 8. 延伸学习

学习关键词：前端工程目录、路径别名、组件复用、单页应用路由。

## 3. 本地启动、构建、环境变量

### 1. 新手先懂这一句话

启动是给开发时看效果，构建是生成可部署的静态文件；环境变量决定端口、后端 API 地址和生产路径。

### 2. 这个东西是什么

- `pnpm install`：读取 `package.json`，下载依赖到 `node_modules`。
- `pnpm run dev`：启动 Vite 开发服务器，默认端口 `8888`。
- `pnpm run build`：打包生产文件到 `dist`。
- `VITE_API_URL`：前端请求后端的基础地址。
- `VITE_PUBLIC_PATH`：生产部署在二级路径时使用。

### 3. 它在 Admin.NET 项目里的位置

- 脚本：`Web\package.json`
- 环境变量：`Web\.env`、`Web\.env.development`、`Web\.env.production`
- Vite 使用环境变量：`Web\vite.config.ts`

### 4. 源码导读

`vite.config.ts` 中：

```ts
const env = loadEnv(mode.mode, process.cwd());
fs.writeFileSync('./public/config.js', `window.__env__ = ${JSON.stringify(env, null, 2)} `);
```

这意味着运行 dev/build 时，环境变量会被写入 `public/config.js`，运行时再通过 `window.__env__` 读取。

### 5. 实操步骤

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd install
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run dev
```

生产构建：

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build
```

macOS/Linux 示例：

```bash
cd /path/to/Admin.NET-v2/Web
pnpm install
pnpm run dev
pnpm run build
```

### 6. 如何验证

- `pnpm run dev`：浏览器打开 `http://localhost:8888`。
- `pnpm run build`：生成 `Web/dist`。
- Network 里接口请求应打到 `.env.development` 配置的 `http://localhost:5005`。

### 7. 常见错误

- 端口占用：改 `.env` 的 `VITE_PORT`，或关闭占用 8888 的进程。
- 接口 404：确认 `VITE_API_URL` 是后端地址，不是前端地址。
- CORS：后端 CORS 配置、前端后端域名端口不一致时会出现。
- 登录失败：先确认后端 `http://localhost:5005` 可访问，再看账号、验证码、数据库种子数据。
- 代理未生效：源码只代理 `/Upload`，普通 API 不走 Vite proxy。

### 8. 延伸学习

学习关键词：Vite mode、环境变量、SPA 部署、CORS。

## 4. 前端启动流程源码导读

### 1. 新手先懂这一句话

浏览器先加载 `index.html`，再加载 `src/main.ts` 打包后的 JavaScript，Vue 从 `App.vue` 开始渲染整个后台。

### 2. 这个东西是什么

前端启动流程不是从某个页面开始，而是从应用入口开始。Vue 的 `createApp` 会创建应用实例，`app.use` 会安装插件，`mount('#app')` 会把应用挂到 HTML 中。

### 3. 它在 Admin.NET 项目里的位置

- 入口 HTML：`Web\index.html`
- 应用入口：`Web\src\main.ts`
- 根组件：`Web\src\App.vue`
- 路由入口：`Web\src\router\index.ts`
- 状态入口：`Web\src\stores\index.ts`

### 4. 源码导读

```ts
import { createApp } from 'vue';
import pinia from '/@/stores/index';
import router from '/@/router';
import ElementPlus from 'element-plus';

const app = createApp(App);
app.use(pinia).use(router).use(ElementPlus).mount('#app');
```

逐行理解：

- `createApp(App)`：以 `App.vue` 为根组件创建应用。
- `use(pinia)`：让所有组件能使用全局状态。
- `use(router)`：让页面地址和组件对应起来。
- `use(ElementPlus)`：让 `el-button`、`el-table` 等组件可用。
- `mount('#app')`：把 Vue 放进 HTML 的 `id="app"` 容器。

### 5. 实操步骤

1. 打开 `src/main.ts`。
2. 找到全局注册组件 `GSysDict`、`GMultiLangInput`。
3. 在 `src/views/system/user/index.vue` 中找到 `<g-sys-dict>`，理解为什么不用局部导入也能使用。

### 6. 如何验证

浏览器打开用户管理页面，看到账号类型列使用字典展示，说明全局组件和字典数据链路有效。

### 7. 常见错误

- 全局组件名大小写误解：Vue 模板中 `GSysDict` 可以写成 `<g-sys-dict>`。
- 插件注册顺序不当：路由守卫里使用 Pinia，必须确保 Pinia 实例可用。
- 忘记导入全局样式：Element Plus 组件样式可能异常。

### 8. 延伸学习

学习关键词：Vue 应用实例、插件、根组件、全局组件。

## 5. 路由与菜单配置

### 1. 新手先懂这一句话

路由决定“地址显示哪个页面”，菜单决定“用户能从左侧看到哪些入口”；本项目默认由后端菜单生成前端动态路由。

### 2. 这个东西是什么

Vue Router 是前端路由系统。静态路由写死在前端，例如 `/login`。动态路由登录后再加载，例如系统菜单返回 `/system/user` 后，前端把它转换成 Vue 组件。

### 3. 它在 Admin.NET 项目里的位置

- 路由总入口：`Web\src\router\index.ts`
- 后端控制路由：`Web\src\router\backEnd.ts`
- 前端控制路由：`Web\src\router\frontEnd.ts`
- 静态和动态路由定义：`Web\src\router\route.ts`
- 后端开关：`Web\src\stores\themeConfig.ts` 的 `isRequestRoutes`
- 菜单页面：`Web\src\views\system\menu`

### 4. 源码导读

`themeConfig.ts` 默认：

```ts
isRequestRoutes: true
```

`backEnd.ts` 请求菜单：

```ts
var res = await getAPI(SysMenuApi).apiSysMenuLoginMenuTreeGet();
return res.data.result;
```

动态导入页面：

```ts
const viewsModules = import.meta.glob('../views/**/*.{vue,tsx}');
if (item.component) item.component = dynamicImport(dynamicViewsModules, item.component as string);
```

这说明后端菜单的 `component` 必须能匹配 `src/views` 下真实文件。

### 5. 实操步骤

新增一个页面的前端动作：

1. 新建页面文件：`Web\src\views\system\book\index.vue`。
2. 启动后端和前端，登录系统。
3. 在菜单管理中新增菜单：
   - 菜单类型：菜单。
   - 路由路径：例如 `/system/book`。
   - 组件路径：例如 `/system/book/index`。
   - 权限标识：按钮才需要，页面菜单可按团队规则填写。
4. 给角色授权菜单。
5. 退出重新登录，或刷新后看菜单。

### 6. 如何验证

- Network 中 `apiSysMenuLoginMenuTreeGet` 返回包含新菜单。
- 左侧菜单显示新菜单。
- 点击菜单后地址变化，页面不报 404。
- Console 没有 `No match found for location` 或动态导入失败。

### 7. 常见错误

- 页面空白：`component` 路径不匹配真实文件。
- 菜单不显示：角色没有授权菜单，或菜单状态未启用。
- 刷新丢失：动态路由初始化失败，先看是否有 Token，再看菜单接口。
- 401 页面全屏：`notFoundAndNoPower` 动态添加异常。
- 标签页不显示标题：菜单 `title` 或 route meta 异常。

### 8. 延伸学习

学习关键词：Vue Router、动态路由、路由守卫、`import.meta.glob`、后台权限菜单。

## 6. 登录、Token、权限和按钮控制

### 1. 新手先懂这一句话

登录成功后，前端保存 Token；以后每个接口请求都带上 Token，后端据此识别用户，前端再根据按钮权限码决定按钮是否显示。

### 2. 这个东西是什么

Token 可以理解成“登录凭证”。JWT 是一种常见 Token 格式，里面带过期时间等信息。401 表示未登录或 Token 无效，403 表示已登录但没有权限。

### 3. 它在 Admin.NET 项目里的位置

- 登录组件：`Web\src\views\login\component\account.vue`
- 请求拦截：`Web\src\utils\axios-utils.ts`
- Token 存储：`Web\src\utils\storage.ts`
- 用户状态：`Web\src\stores\userInfo.ts`
- 权限函数：`Web\src\utils\authFunction.ts`
- 权限指令：`Web\src\directive\authDirective.ts`

### 4. 源码导读

登录时：

```ts
const password = sm2.doEncrypt(state.ruleForm.password, publicKey, 1);
const [err, res] = await feature(getAPI(SysAuthApi).apiSysAuthLoginPost({ ...state.ruleForm, password }));
Local.set(accessTokenKey, accessToken);
Session.set('token', accessToken);
await initBackEndControlRoutes();
```

请求时：

```ts
const accessToken = Local.get(accessTokenKey) ? Local.get(accessTokenKey) : Session.get('token');
conf.headers!['Authorization'] = `Bearer ${accessToken}`;
```

按钮权限：

```ts
export function auth(value: string): boolean {
  const stores = useUserInfo();
  return stores.userInfos.authBtnList.some((v: string) => v === value);
}
```

页面里：

```vue
<el-button v-auth="'sysUser:add'">新增</el-button>
```

### 5. 实操步骤

1. 登录后打开 DevTools 的 Application。
2. 查看 Local Storage 是否有 `access-token`。
3. 打开 Network，点“查询”，查看请求头是否有 `Authorization: Bearer ...`。
4. 在用户管理页面找 `v-auth="'sysUser:add'"`，再到菜单/角色权限里确认按钮权限标识。

### 6. 如何验证

- 有 Token：接口返回 200。
- 删除 Token 后刷新：跳转登录页。
- 去掉某角色按钮权限后重新登录：对应按钮不显示。

### 7. 常见错误

- 登录成功但菜单为空：用户没有菜单权限，或 `apiSysMenuLoginMenuTreeGet` 返回空。
- 按钮不显示：按钮权限标识和前端 `v-auth` 字符串不一致。
- Token 过期：响应拦截器会清理并刷新页面。
- 刷新后状态丢失：Pinia 是内存状态，刷新后要通过 Token 重新请求用户信息和菜单。

### 8. 延伸学习

学习关键词：JWT、Bearer Token、LocalStorage、SessionStorage、前端权限、后端鉴权。

## 7. 服务端交互：API 调用完整流程

### 1. 新手先懂这一句话

前端调用后端不是“直接读数据库”，而是页面调用 API 文件，API 文件发 HTTP 请求，后端 Controller/动态 API 处理后再返回 JSON。

### 2. 这个东西是什么

Axios 是浏览器里的 HTTP 客户端。`api-services` 是根据后端 OpenAPI 生成的 TypeScript 客户端，能让你用方法名调用接口。

### 3. 它在 Admin.NET 项目里的位置

- Axios 封装：`Web\src\utils\axios-utils.ts`
- 生成 API 总入口：`Web\src\api-services\api.ts`
- 用户 API：`Web\src\api-services\apis\sys-user-api.ts`
- 手写 API：`Web\src\api`
- 下载工具：`Web\src\utils\download.ts`
- Excel 工具：`Web\src\utils\exportExcel.ts`

### 4. 源码导读

用户管理查询：

```ts
import { getAPI } from '/@/utils/axios-utils';
import { SysUserApi } from '/@/api-services/api';

let res = await getAPI(SysUserApi).apiSysUserPagePost(params);
state.userData = res.data.result?.items ?? [];
```

### 5. 实操步骤

定位某按钮对应接口：

1. 在浏览器页面右键检查按钮文字。
2. 在 `src/views` 搜索按钮文字或权限码，例如 `sysUser:add`。
3. 找到点击事件，例如 `openAddUser`、`handleQuery`。
4. 继续找 `getAPI(XXXApi).api...`。
5. 在 `src/api-services/apis` 找生成方法。
6. 到后端找对应 Service/Controller。

### 6. 如何验证

```mermaid
sequenceDiagram
    participant P as 页面按钮
    participant V as Vue 页面
    participant A as api-services
    participant H as HTTP/Axios
    participant C as 后端 Controller/动态 API
    participant D as 数据库
    P->>V: 点击查询/新增
    V->>A: getAPI(SysUserApi).apiSysUserPagePost(params)
    A->>H: POST /api/sysUser/page
    H->>C: 携带 Authorization
    C->>D: SqlSugar 查询
    D-->>C: 数据
    C-->>H: AdminResult JSON
    H-->>V: res.data.result
    V-->>P: 更新表格
```

### 7. 常见错误

- `baseURL` 错：检查 `window.__env__.VITE_API_URL`。
- 请求没带 Token：检查 `Local` 里是否有 `access-token`。
- `serve.code !== 200`：后端业务错误会被响应拦截器弹出。
- 下载乱码：检查后端 `Content-Disposition`、前端 blob 处理和文件名编码。
- 上传文件为空：源码注释说明强设 JSON `Content-Type` 会导致生成代码上传文件为空，所以不要随意改请求头。

### 8. 延伸学习

学习关键词：HTTP、REST、JSON、Axios interceptors、OpenAPI、TypeScript SDK。

## 8. 页面开发入门：从零新增一个 CRUD 页面

### 1. 新手先懂这一句话

CRUD 就是增删改查；新手做第一个页面时，先照着用户管理页做一个“图书管理”，后端接口没有之前先用后端手册创建接口。

### 2. 这个东西是什么

一个典型后台 CRUD 页面包含查询表单、表格、分页、新增/编辑弹窗、删除确认、加载状态、表单校验、权限按钮。

### 3. 它在 Admin.NET 项目里的位置

参考页面：`Web\src\views\system\user\index.vue`

建议新文件：`Web\src\views\system\book\index.vue`

### 4. 源码导读

用户管理页真实模式：

```ts
const state = reactive({
  loading: false,
  userData: [] as Array<SysUser>,
  queryParams: { account: undefined, realName: undefined },
  tableParams: { page: 1, pageSize: 50, total: 0 as any }
});
```

### 5. 实操步骤

先假设后端已经生成 `BookApi`、模型 `BookOutput`、`AddBookInput`、`UpdateBookInput`。若没有，先看后端手册第 8 章。

```vue
<template>
  <div class="sys-book-container">
    <el-card shadow="hover" :body-style="{ padding: 5 }">
      <el-form :model="state.queryParams" :inline="true">
        <el-form-item label="书名">
          <el-input v-model="state.queryParams.name" placeholder="请输入书名" clearable />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="ele-Search" @click="handleQuery" v-auth="'book:page'">查询</el-button>
          <el-button icon="ele-Refresh" @click="resetQuery">重置</el-button>
          <el-button type="primary" icon="ele-Plus" @click="openAdd" v-auth="'book:add'">新增</el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <el-card class="full-table" shadow="hover" style="margin-top: 5px">
      <el-table :data="state.data" v-loading="state.loading" border>
        <el-table-column type="index" label="序号" width="55" align="center" />
        <el-table-column prop="name" label="书名" min-width="160" />
        <el-table-column prop="author" label="作者" width="120" />
        <el-table-column prop="publishDate" label="出版日期" width="140" />
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="scope">
            <el-button icon="ele-Edit" text type="primary" @click="openEdit(scope.row)" v-auth="'book:update'" />
            <el-button icon="ele-Delete" text type="danger" @click="remove(scope.row)" v-auth="'book:delete'" />
          </template>
        </el-table-column>
      </el-table>
      <el-pagination
        size="small"
        background
        v-model:currentPage="state.tableParams.page"
        v-model:page-size="state.tableParams.pageSize"
        :total="state.tableParams.total"
        @size-change="handleQuery"
        @current-change="handleQuery"
        layout="total, sizes, prev, pager, next, jumper"
      />
    </el-card>
  </div>
</template>

<script lang="ts" setup name="sysBook">
import { reactive, onMounted } from 'vue';
import { ElMessageBox } from 'element-plus';
import { getAPI } from '/@/utils/axios-utils';
// 教学示例：BookApi 需要后端接口生成后才会存在。
import { BookApi } from '/@/api-services/api';

const state = reactive({
  loading: false,
  data: [] as any[],
  queryParams: { name: undefined as string | undefined },
  tableParams: { page: 1, pageSize: 20, total: 0 as any }
});

onMounted(handleQuery);

const handleQuery = async () => {
  state.loading = true;
  try {
    const params = Object.assign({}, state.queryParams, state.tableParams);
    const res = await getAPI(BookApi).apiBookPagePost(params);
    state.data = res.data.result?.items ?? [];
    state.tableParams.total = res.data.result?.total ?? 0;
  } finally {
    state.loading = false;
  }
};

const resetQuery = async () => {
  state.queryParams.name = undefined;
  state.tableParams.page = 1;
  await handleQuery();
};

const openAdd = () => {
  // 建议抽成 editBook.vue 弹窗，参考 system/user/component/editUser.vue
};

const openEdit = (row: any) => {
  // 把 row 深拷贝给弹窗，避免未保存就污染表格数据
};

const remove = async (row: any) => {
  await ElMessageBox.confirm(`确认删除《${row.name}》吗？`, '提示', { type: 'warning' });
  await getAPI(BookApi).apiBookDeletePost({ id: row.id });
  await handleQuery();
};
</script>
```

### 6. 如何验证

1. 后端接口先能在 OpenAPI/Scalar 中调用。
2. 前端重新生成 API 后，`BookApi` 能被导入。
3. 菜单配置 component 为 `/system/book/index`。
4. 角色授权 `book:page`、`book:add`、`book:update`、`book:delete`。
5. 页面查询、新增、编辑、删除、分页全部能工作。

### 7. 常见错误

- `BookApi` 不存在：后端 API 没生成前端客户端。
- 表格不刷新：新增/编辑/删除成功后忘记 `handleQuery()`。
- 表单输入污染表格行：编辑弹窗应复制 row，而不是直接改 row。
- 按钮不显示：权限码没有配置或没有授权。
- 字典下拉不显示：确认字典编码、`userInfo.setDictList()`、`GSysDict` 使用方式。

### 8. 延伸学习

学习关键词：CRUD、表格分页、弹窗表单、表单校验、权限按钮、字典组件。

## 9. Element Plus 使用指南

### 1. 新手先懂这一句话

Element Plus 是后台页面的积木库，表格、表单、弹窗、按钮、上传、消息提示都可以用它快速搭出来。

### 2. 这个东西是什么

本项目在 `src/main.ts` 中全局注册了 Element Plus，所以页面里可以直接写 `<el-table>`、`<el-button>`。

### 3. 它在 Admin.NET 项目里的位置

- 全局注册：`Web\src\main.ts`
- 用户表格：`Web\src\views\system\user\index.vue`
- 菜单弹窗表单：`Web\src\views\system\menu\component\editMenu.vue`
- 文件上传页面：`Web\src\views\system\file\index.vue`

### 4. 源码导读

用户管理页真实使用：

```vue
<el-table :data="state.userData" v-loading="state.loading" border>
  <el-table-column prop="account" label="账号" />
</el-table>
<el-pagination v-model:currentPage="state.tableParams.page" />
```

菜单编辑页真实使用：

```vue
<el-dialog v-model="state.isShowDialog">
  <el-form :model="state.ruleForm" ref="ruleFormRef">
    <el-form-item label="菜单名称" prop="title" :rules="[{ required: true, message: '菜单名称不能为空' }]">
      <g-multi-lang-Input v-model="state.ruleForm.title" />
    </el-form-item>
  </el-form>
</el-dialog>
```

### 5. 实操步骤

- `ElTable`：用于列表。
- `ElForm`：用于查询条件和编辑表单。
- `ElDialog`：用于新增/编辑弹窗。
- `ElButton`：用 `icon="ele-Search"` 配合图标。
- `ElInput`：文本输入。
- `ElSelect`：下拉选择。
- `ElDatePicker`：日期选择。
- `ElPagination`：分页。
- `ElUpload`：文件上传。
- `ElMessage` / `ElMessageBox`：轻提示和确认框。

### 6. 如何验证

打开页面后，用 Vue DevTools 选中组件，查看组件 props 是否符合预期。提交表单时，必填项为空应提示校验错误。

### 7. 常见错误

- `v-model` 字段不存在：表单无法回显或提交 undefined。
- 弹窗关闭后旧数据还在：关闭时要重置表单或重新赋初值。
- 分页查询页码不对：重置查询时要把 `page` 设回 1。

### 8. 延伸学习

学习关键词：Element Plus Form rules、Table slot、Dialog lifecycle、Upload action。

## 10. Pinia 状态管理

### 1. 新手先懂这一句话

Pinia 放跨页面共享的数据；页面自己的输入框、弹窗开关、临时表格数据不要一股脑塞进全局。

### 2. 这个东西是什么

状态管理就是“多个组件都要用的数据放在哪里”。本项目把用户信息、路由列表、标签页、主题配置、keepAlive 缓存名放在 Pinia。

### 3. 它在 Admin.NET 项目里的位置

- `Web\src\stores\userInfo.ts`
- `Web\src\stores\routesList.ts`
- `Web\src\stores\tagsViewRoutes.ts`
- `Web\src\stores\themeConfig.ts`
- `Web\src\stores\keepAliveNames.ts`

### 4. 源码导读

`userInfo.ts`：

```ts
this.userInfos = Session.get('userInfo') ?? await this.getApiUserInfo();
```

`routesList.ts`：

```ts
routesList: []
setRoutesList(data: Array<string>) {
  this.routesList = data;
}
```

### 5. 实操步骤

适合放 Pinia：

- 当前登录用户。
- 用户按钮权限。
- 后端菜单路由。
- 标签页列表。
- 主题配置和语言。

不适合放 Pinia：

- 某个弹窗是否打开。
- 某个页面的查询条件。
- 某个表单输入过程中的临时值。

### 6. 如何验证

打开 Vue DevTools 的 Pinia 面板，登录后应看到 `userInfo`、`routesList`、`themeConfig` 等 store 有值。

### 7. 常见错误

- 刷新后 Pinia 丢失：Pinia 是内存，刷新要重新初始化。
- 全局 store 变脏：局部状态放全局导致页面互相影响。
- 直接改复杂对象：建议用 action 封装关键状态变更。

### 8. 延伸学习

学习关键词：Pinia state、getter、action、持久化、storeToRefs。

## 11. 布局、主题、图标和标签页

### 1. 新手先懂这一句话

布局是后台的外壳，包含左侧菜单、顶部栏、面包屑、标签页和主内容区；主题和图标决定它看起来是什么样。

### 2. 这个东西是什么

Admin.NET 支持默认、经典、横向、分栏等布局，配置在 `themeConfig.ts`。标签页由 `tagsViewRoutes` 管理，页面缓存由 `keepAliveNames` 管理。

### 3. 它在 Admin.NET 项目里的位置

- 布局入口：`Web\src\layout\index.vue`
- 布局组件：`Web\src\layout\component`
- 顶部栏：`Web\src\layout\navBars`
- 标签页：`Web\src\layout\navBars\tagsView\tagsView.vue`
- 菜单：`Web\src\layout\navMenu`
- 主题配置：`Web\src\stores\themeConfig.ts`
- 图标注册：`Web\src\utils\other.ts`、`Web\src\utils\setIconfont.ts`

### 4. 源码导读

`themeConfig.ts` 中：

```ts
layout: 'defaults',
isTagsview: true,
isCacheTagsView: true,
primary: '#0F59A4',
globalI18n: 'zh-cn'
```

菜单图标字段来自后端菜单 `SysMenu.Icon`，菜单编辑页面用 `IconSelector` 选择。

### 5. 实操步骤

改菜单图标：

1. 打开系统菜单管理。
2. 编辑菜单。
3. 在“菜单图标”选择图标。
4. 保存后刷新或重新登录。

改默认主题配置：

1. 打开 `src/stores/themeConfig.ts`。
2. 找到 `primary`、`layout`、`isTagsview`。
3. 小范围修改并构建验证。

### 6. 如何验证

菜单图标显示、标签页开关、布局模式切换符合预期；页面刷新后动态路由和标签页不会报错。

### 7. 常见错误

- 图标不显示：图标前缀不对，如 `ele-`、`iconfont`。
- keepAlive 不生效：菜单 `isKeepAlive` 或页面组件 `name` 不匹配。
- 标签页缓存异常：动态详情页需要关注 `isDynamic`、`isDynamicPath`。

### 8. 延伸学习

学习关键词：后台布局、KeepAlive、菜单图标、主题变量。

## 12. 国际化 i18n

### 1. 新手先懂这一句话

i18n 是让同一套页面根据语言显示不同文字，不要把所有文字都写死成中文。

### 2. 这个东西是什么

本项目使用 `vue-i18n`，并有 `Web\lang` 目录和系统语言页面。

### 3. 它在 Admin.NET 项目里的位置

- 入口导入：`Web\src\main.ts` 的 `import '../lang/index'`
- 语言文件：`Web\lang\index.js`、`Web\lang\index.json`
- 语言页面：`Web\src\views\system\lang`
- 语言文本页面：`Web\src\views\system\langText`
- 全局多语言输入：`Web\src\components\multiLangInput\index.vue`

### 4. 源码导读

菜单编辑页使用：

```vue
<g-multi-lang-Input entityName="SysMenu" fieldName="Title" v-model="state.ruleForm.title" />
```

这说明菜单标题支持多语言维护。

### 5. 实操步骤

新增页面文字时：

1. 简单业务可先按项目现有风格写中文。
2. 若该字段要多语言维护，优先使用 `GMultiLangInput` 或语言文本功能。
3. 新增语言 key 后运行/检查语言资源。

### 6. 如何验证

切换语言后，页面文字、菜单文字、字典文字按预期变化；没有出现 key 原文。

### 7. 常见错误

- key 不存在：页面显示原始 key。
- 切换语言不生效：检查 `themeConfig.globalI18n` 和请求头 `Accept-Language`。
- 硬编码中文：多语言场景后期维护成本高。

### 8. 延伸学习

学习关键词：vue-i18n、语言包、Accept-Language。

## 13. 内置指令和工具函数

### 1. 新手先懂这一句话

指令和工具函数是项目里的“快捷能力”，比如权限控制、水波纹、复制、下载、时间格式化、缓存存取。

### 2. 这个东西是什么

Vue 指令用于给元素附加行为，工具函数用于复用常见逻辑。

### 3. 它在 Admin.NET 项目里的位置

- 指令入口：`Web\src\directive\index.ts`
- 权限指令：`Web\src\directive\authDirective.ts`
- 自定义指令：`Web\src\directive\customDirective.ts`
- 权限函数：`Web\src\utils\authFunction.ts`
- 下载：`Web\src\utils\download.ts`
- 时间：`Web\src\utils\formatTime.ts`
- 缓存：`Web\src\utils\storage.ts`
- 事件总线：`Web\src\utils\mitt.ts`
- 水印：`Web\src\utils\watermark.ts`
- 请求：`Web\src\utils\axios-utils.ts`

### 4. 源码导读

权限按钮：

```vue
<el-button v-auth="'sysUser:add'">新增</el-button>
```

权限函数：

```ts
return stores.userInfos.authBtnList.some((v: string) => v === value);
```

### 5. 实操步骤

1. 按钮权限：优先用 `v-auth`。
2. 复杂渲染函数：可用 `hAuth`、`hAuths`。
3. 下载文件：优先找 `download.ts`，不要每个页面重新写 blob 逻辑。
4. 跨组件通知：少量事件可用 `mitt`，复杂业务优先用 Pinia 或父子组件通信。

### 6. 如何验证

换一个没有权限的角色登录，按钮应自动隐藏；下载文件时浏览器应出现文件保存行为。

### 7. 常见错误

- 权限码拼错：按钮永远不显示。
- 滥用 mitt：事件来源难追踪。
- 直接操作 LocalStorage：建议用 `storage.ts` 封装。

### 8. 延伸学习

学习关键词：Vue directive、utility function、event bus。

## 14. 前端调试方法

### 1. 新手先懂这一句话

调试就是把问题拆成三段：页面有没有报错、请求有没有发出去、后端有没有正确返回。

### 2. 这个东西是什么

Chrome DevTools 是前端排错主工具：Console 看错误，Network 看请求，Elements 看样式，Sources 看源码。

### 3. 它在 Admin.NET 项目里的位置

常用定位文件：

- 页面：`Web\src\views`
- 请求：`Web\src\utils\axios-utils.ts`
- 路由：`Web\src\router`
- 状态：`Web\src\stores`

### 4. 源码导读

响应拦截器里会统一处理业务错误：

```ts
if (serve.code !== 200) {
  ElMessage.error(message);
  throw new Error(message);
}
```

所以页面弹出错误时，不一定是页面逻辑错，也可能是后端返回了业务错误。

### 5. 实操步骤

点击按钮没反应：

1. Console 看是否报错。
2. Elements 确认按钮是否存在、是否 disabled。
3. 搜索按钮文字，找到 `@click`。
4. 在函数第一行加断点或临时 `console.log`。
5. Network 看是否发请求。

接口请求失败：

1. Network 选中请求。
2. 看 Request URL 是否正确。
3. 看 Request Headers 是否有 Authorization。
4. 看 Response 是 401、403、404、500 还是业务 code。

页面样式错乱：

1. Elements 选中元素。
2. 看 Computed 样式来源。
3. 检查全局样式是否影响组件。

### 6. 如何验证

能从报错堆栈定位到具体 `.vue` 或 `.ts` 文件，能从 Network 找到对应后端接口，就算掌握了基本调试链路。

### 7. 常见错误

- 只看页面不看 Network：容易误判。
- 只看前端不看后端日志：500 错误必须看后端。
- 看到 CORS 就改前端：多数 CORS 需要后端允许跨域。

### 8. 延伸学习

学习关键词：Chrome DevTools、Vue DevTools、Network、Source Map。

## 15. 前端构建与部署

### 1. 新手先懂这一句话

开发环境跑的是 Vite 服务，生产环境部署的是 `dist` 静态文件，后端 API 地址和 Nginx 代理必须配对。

### 2. 这个东西是什么

`pnpm run build` 会把 Vue、TS、SCSS 打包成 HTML/CSS/JS。Nginx 可以托管 `dist`，同时把 `/prod-api/` 转发给后端。

### 3. 它在 Admin.NET 项目里的位置

- 构建脚本：`Web\package.json`
- 输出目录：`Web\dist`
- 生产环境变量：`Web\.env.production`
- Nginx 配置：`docker\nginx\conf\nginx.conf`
- Docker compose：`docker\docker-compose.yml`

### 4. 源码导读

Nginx 里：

```nginx
location / {
  root /usr/share/nginx/html;
  try_files $uri $uri/ /index.html;
}

location /prod-api/ {
  proxy_pass http://adminNet:5005/;
}
```

这表示前端静态文件在 Nginx，API 通过 `/prod-api/` 转到后端容器。

### 5. 实操步骤

运行目录：`C:\D\WORK\NewP\LIUYUXIN\Admin.NET-v2\Web`

```powershell
C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd run build
```

部署前确认：

1. `.env.production` 的 `VITE_API_URL` 当前为空，生产地址待确认。
2. `VITE_PUBLIC_PATH` 如果部署到二级目录才需要配置。
3. Docker 端口和后端运行端口要核对。

### 6. 如何验证

- `dist/index.html` 存在。
- 用 Nginx 或静态服务打开页面。
- 刷新深层路由不 404。
- Network API 地址指向生产后端或代理地址。

### 7. 常见错误

- 生产 API 地址为空：请求发到错误地址。
- 刷新 404：Nginx 没有 `try_files ... /index.html`。
- Docker 配置不一致：当前发现 compose 中后端镜像/挂载为 net9.0，项目实际 csproj 为 `net8.0;net10.0`，待确认。
- 5005/5050 混乱：compose 映射 `9102:5050`，Nginx 代理 `adminNet:5005`，待确认。

### 8. 延伸学习

学习关键词：SPA 部署、Nginx reverse proxy、public path、Docker compose。

## 16. 前端常见问题 FAQ

1. 依赖装不上怎么办？确认 Node >= 22，使用 `C:\D\WORK\environment\nvm\nvm\v24.14.1\pnpm.cmd install`。
2. `pnpm` 命令不存在怎么办？使用本机绝对路径，不依赖 PATH。
3. Node 版本不对怎么办？切换到 `v24.14.1` 或安装满足要求的 Node。
4. 没有 lock 文件会怎样？依赖解析可能随时间变化，待团队确认是否补锁文件。
5. 页面空白怎么办？先看 Console，再看 Network 静态资源。
6. 登录失败怎么办？确认后端 `http://localhost:5005` 已启动。
7. 验证码不显示怎么办？检查 `apiSysAuthCaptchaGet` 请求和 `themeConfig.captcha`。
8. 菜单不显示怎么办？检查菜单接口、角色授权、菜单状态。
9. 按钮没权限怎么办？检查 `v-auth` 权限码和后端按钮菜单权限。
10. 404 怎么办？检查路由 path 和菜单 component。
11. 401 怎么办？Token 无效或过期，重新登录。
12. 403 怎么办？已登录但没有接口权限。
13. 500 怎么办？看后端日志和响应错误。
14. CORS 怎么办？检查后端 CORS 和请求地址。
15. 接口地址错怎么办？看 `window.__env__.VITE_API_URL`。
16. Token 失效怎么办？清理 Local Storage 后重新登录。
17. tabs 缓存异常怎么办？检查 `isKeepAlive`、组件 name、`keepAliveNames`。
18. 字典不显示怎么办？检查 `setDictList()`、字典编码、`GSysDict`。
19. 表格分页异常怎么办？重置查询时设置 `page = 1`。
20. 上传失败怎么办？不要强制 JSON Content-Type，检查文件大小和后端 Upload 配置。
21. 下载乱码怎么办？检查文件名编码和 `Content-Disposition`。
22. 打包失败怎么办？看第一条 TypeScript/Vite 错误，不要只看最后摘要。
23. 类型报错怎么办？检查生成模型字段名和真实接口返回。
24. 菜单图标不显示怎么办？确认图标前缀和图标库。
25. 国际化 key 显示原文怎么办？语言包缺 key。
26. 页面刷新跳登录怎么办？Token 没保存或被拦截器清理。
27. 页面刷新跳 404 怎么办？动态路由未初始化或 component 匹配失败。
28. `BookApi` 导入失败怎么办？教学示例接口不存在，需要后端生成 API。
29. `public/config.js` 为什么变化？Vite 配置会自动写入环境变量。
30. `README` 和 `package.json` 版本不一致怎么办？以源码配置 `package.json` 为准。
31. 代理为什么没转发 API？当前 Vite 只代理 `/Upload`。
32. 登录默认账号密码能不能生产用？不能，只能当本地/演示提示，生产必须改配置并保护敏感信息。

## 17. 前端学习路线

### 第 1 周：HTML/CSS/JS/TS 基础

- Day 1：学 HTML 标签、表单、按钮。验收：能写登录表单静态页。
- Day 2：学 CSS 选择器、盒模型、flex。验收：能左右布局。
- Day 3：学 JavaScript 变量、函数、数组、对象。验收：能过滤数组。
- Day 4：学 Promise、async/await。验收：能模拟请求。
- Day 5：学 TypeScript 类型、interface。验收：能给用户对象定义类型。
- Day 6：读 `src/views/system/user/index.vue` 模板部分。验收：能指出表格、分页、按钮在哪里。
- Day 7：复盘并写一页笔记。

### 第 2 周：Vue / Element Plus

- Day 8：学 Vue `ref`、`reactive`、`computed`。验收：做计数器。
- Day 9：学组件 props、emit。验收：做父子弹窗。
- Day 10：学 `v-model`。验收：做表单双向绑定。
- Day 11：学 Element Plus 表格。验收：渲染本地数组。
- Day 12：学 Element Plus 表单校验。验收：必填项能提示。
- Day 13：读 `editMenu.vue`。验收：能解释弹窗提交。
- Day 14：复盘并改一个小文案。

### 第 3 周：路由、Pinia、API

- Day 15：学 Vue Router。验收：新增一个静态测试路由。
- Day 16：读 `router/index.ts`。验收：能解释无 Token 跳登录。
- Day 17：读 `backEnd.ts`。验收：能解释后端菜单变路由。
- Day 18：学 Pinia。验收：写一个简单 store。
- Day 19：读 `userInfo.ts`。验收：能说出按钮权限来源。
- Day 20：学 Axios。验收：能看懂请求拦截器。
- Day 21：用 Network 找一个按钮对应接口。

### 第 4 周：完成一个 CRUD 页面

- Day 22：设计“图书管理”字段。验收：字段表完成。
- Day 23：等后端接口准备好，生成或确认 `BookApi`。
- Day 24：写查询表单和表格。验收：能显示分页数据。
- Day 25：写新增/编辑弹窗。验收：表单校验通过。
- Day 26：写删除确认。验收：删除后刷新列表。
- Day 27：接入菜单和按钮权限。验收：不同角色按钮显示不同。
- Day 28：完整自测并记录常见问题。

## 下一步建议

1. 先读 `Web\src\main.ts`、`Web\src\router\index.ts`、`Web\src\router\backEnd.ts`。
2. 再读 `Web\src\views\login\component\account.vue`，理解登录和 Token。
3. 然后读 `Web\src\views\system\user\index.vue`，照着画出查询、分页、按钮权限流程。
4. 最后跟着第 8 章做一个最小 CRUD 页面，不要一开始就改布局、主题和生成器。
