<div align="center">

# 工资管理信息系统

**Salary Management System** · 桌面端薪酬核算与发放管理

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![WinForms](https://img.shields.io/badge/UI-WinForms-5C2D91)
![MySQL](https://img.shields.io/badge/MySQL-8.0-4479A1)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6)
![License](https://img.shields.io/badge/License-MIT-green)

</div>

---

## 项目简介

一套面向中小企业的薪酬管理桌面程序，把「员工档案 → 考勤录入 → 工资核算 → 批次发放 → 工资条查询 → 统计报表」串成一条完整链路：一个月的薪酬业务从头走到尾，都在同一套数据、同一套核算口径里完成，不需要在 Excel 与纸质台账之间来回搬运。

系统采用两层 C/S 结构：客户端为 C# / .NET 8 WinForms，数据层为 MySQL 8.0，代码按 **数据访问（Data）/ 业务服务（Services）/ 界面（Forms）** 三层组织。核算规则、税率、社保与考勤扣款参数全部外置为数据表配置，业务人员改参数即可，不必改代码。

## 功能特性

**基础数据维护**
- 员工档案：增删改查、按部门与在职状态筛选、CSV 导出
- 组织与职级：部门树、职级薪资标准（基本工资 / 岗位工资 / 绩效基数 / 餐补 / 交通补）
- 工资参数与税率表：社保比例、公积金比例、起征点、加班系数、迟到扣款、事假系数、月计薪天数、七级累进税率

**考勤管理**
- 按月录入出勤、请假、旷工、加班、迟到与绩效系数
- 保存时校验「出勤 + 请假 + 旷工 ≤ 当月应出勤」，一键生成全勤默认值

**工资核算**
- 按月批量核算全体在职员工，先出预览再落库，预览与落库同一套计算逻辑
- 逐项展开应发（基本 + 岗位 + 绩效 + 加班 + 补贴）、代扣（社保、公积金、个税、考勤扣款）与实发
- 未录入考勤的员工按全勤默认值计算并给出提示，避免漏算

**工资发放**
- 生成发放批次（`PB` + 年月），批次内工资单唯一
- 导出银行代发文件（序号 | 卡号 | 姓名 | 实发金额）
- 确认发放后批次状态置为「已发放」并锁定，禁止再次核算或修改

**工资条与统计报表**
- 按员工与月份生成工资条，支持打印样式预览
- 部门汇总（人数 / 应发 / 实发 / 人均）、部门实发柱状图、月度实发趋势折线

**系统维护**
- 三类角色（系统管理员 / 薪酬专员 / 普通员工）菜单与数据范围隔离，普通员工只能查本人工资条
- 账号口令以 SHA-256 摘要存储；操作日志记录登录、档案变更、核算与发放
- 一键导出整库 SQL 备份

## 界面预览

| 系统主界面 | 员工档案管理 |
| :---: | :---: |
| ![主界面](docs/screenshots/02-dashboard.png) | ![员工档案](docs/screenshots/03-employees.png) |

| 工资核算（逐项预览） | 考勤管理 |
| :---: | :---: |
| ![工资核算](docs/screenshots/08-payroll-calc.png) | ![考勤](docs/screenshots/06-attendance.png) |

| 统计报表 | 操作日志 |
| :---: | :---: |
| ![报表](docs/screenshots/11-reports.png) | ![日志](docs/screenshots/13-logs.png) |

其余界面见 [`docs/screenshots`](docs/screenshots)：登录、部门管理、薪资标准、工资发放、工资条、账号管理。

## 技术栈

| 层次 | 选型 |
| --- | --- |
| 客户端 | C# 12 / .NET 8 / WinForms（自绘主题 `UiTheme`、`ChartPanel` 手绘图表） |
| 数据访问 | MySqlConnector + 手写 Repository，参数化 SQL |
| 数据库 | MySQL 8.0（InnoDB、外键、唯一约束、事务） |
| 架构 | 两层 C/S；Data / Services / Forms 三层分包 |
| 报表与导出 | DataTable + CSV / 银行代发文本 / SQL 备份脚本 |

## 核算模型

```
日工资     = (基本工资 + 岗位工资) / 月计薪天数(21.75)
应发工资   = 基本工资 + 岗位工资 + 绩效基数×绩效系数 + 时薪×加班系数×加班时长 + 餐补 + 交通补
社保个人   = 社保基数 × 社保比例(10.5%)
公积金     = 社保基数 × 个人公积金比例(默认 7%)
应纳税所得 = max(应发 − 社保 − 公积金 − 起征点(5000) − 专项附加扣除, 0)
个人所得税 = 应纳税所得 × 适用税率 − 速算扣除数      （七级超额累进）
考勤扣款   = 旷工天数×日工资 + 请假天数×日工资×0.5 + 迟到次数×20
实发工资   = 应发 − 社保 − 公积金 − 个税 − 考勤扣款
```

七级税率区间、速算扣除数与上述全部系数都存于 `tax_rate` / `salary_param` 两张表，改表即改口径，计算代码无需改动。

## 数据库设计

十张表，覆盖组织、人员、考勤、核算、发放与系统管理：

| 表 | 说明 | 关键约束 |
| --- | --- | --- |
| `dept` | 部门（自关联树） | 主键 `dept_id`，父部门外键 |
| `salary_std` | 职级薪资标准 | 主键 `level_code` |
| `employee` | 员工档案 | 身份证唯一；部门、职级外键 |
| `attendance` | 月度考勤 | `(emp_id, att_month)` 唯一 |
| `salary_param` | 工资参数（键值对） | 主键 `param_key` |
| `tax_rate` | 七级累进税率 | 主键 `level_no` |
| `pay_batch` | 发放批次 | `pay_month` 唯一 |
| `payroll` | 工资单明细 | `(batch_id, emp_id)` 唯一，防重复核算 |
| `sys_user` | 系统账号 | 主键 `user_name`，员工唯一绑定 |
| `op_log` | 操作日志 | 自增主键 |

![E-R 图](docs/er-diagram.png)

## 项目结构

```
.
├── SalaryMS.sln                  解决方案（Visual Studio 2022 打开）
├── build.bat                     一键编译（需 .NET 8 SDK）
├── run.bat                       一键启动（检查服务后启动客户端）
├── SalaryMS/
│   ├── App.config.example        数据库连接配置模板
│   ├── Program.cs                入口（含 --seed 造数、--snap 界面截图）
│   ├── Session.cs / UiTheme.cs   登录会话、界面主题
│   ├── Controls/ChartPanel.cs    柱状图与折线图绘制
│   ├── Data/                     十个 Repository + DbHelper（参数化查询、事务）
│   ├── Forms/                    15 个窗体：登录、主界面、档案、考勤、核算、发放、工资条、报表、账号、日志、备份
│   ├── Models/                   工资核算结果等数据模型
│   └── Services/                 PayrollService 核算、BackupService 备份与导出
├── database/init.sql             建库建表 + 种子数据（十张表、两个月业务数据）
└── docs/                         E-R 图与界面截图
```

## 快速开始

**1. 环境准备**

- Windows 10 / 11（64 位）
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（重新编译需 SDK）
- MySQL 8.0，默认监听 `3306`

**2. 导入数据库**

```bash
mysql -uroot -p < database/init.sql
```

脚本会创建 `salary_ms` 库与十张表，并写入种子数据：5 个部门、6 个职级、18 名员工、7 项工资参数、7 级税率、两个月（2026-10 / 2026-11）的考勤与工资记录。

> `init.sql` 首行是 `DROP DATABASE IF EXISTS salary_ms`，重复执行会清空重建，请勿在生产库上运行。
> 若 `mysql` 客户端不支持含中文的路径，可先把脚本复制到临时目录再 `source`。

**3. 配置连接**

```bash
copy SalaryMS\App.config.example SalaryMS\App.config
```

打开 `SalaryMS\App.config`，把 `YOUR_PASSWORD` 换成本机 MySQL 密码。该文件已被 `.gitignore` 排除，不会进入版本库。

**4. 编译与运行**

```bash
build.bat     :: 或直接用 Visual Studio 2022 打开 SalaryMS.sln 生成
run.bat       :: 检查 MySQL80 服务后启动客户端
```

**5. 演示账号**（初始密码均为 `123456`）

| 账号 | 角色 | 可见范围 |
| --- | --- | --- |
| `admin` | 系统管理员 | 全部菜单：基础数据、核算、发放、报表、账号、日志、备份 |
| `hr01` | 薪酬专员 | 档案、考勤、核算、发放、报表（不可进入账号与日志） |
| `E009` | 普通员工 | 仅「工资查询」，只能查看本人工资条 |

## 运行表现

以种子数据为例：

- 2026-11 批次：应发合计 **224,873.43**，扣款合计 **35,046.37**，实发合计 **189,827.06**
- 抽样校验：员工 `E009` 2026-11 应发 **11,706.90**、实发 **10,182.79**，与手工逐项核算偏差 **0.00**
- 全量核算 18 人、落库 36 条工资单，单次核算在本地 MySQL 上耗时低于 1 秒

## 设计要点

- **核算口径统一**：预览与落库共用 `PayrollService.Calculate`，不存在「预览一套、入库另一套」的偏差
- **参数外置**：比例、系数、税率、起征点全部落表，政策调整只改数据
- **防重复核算**：`payroll(batch_id, emp_id)` 唯一约束 + 保存前状态检查，同一人同批次只会有一条工资单
- **批次锁定**：`pay_batch.status` 标记已发放后拒绝重算，历史数据不可回改
- **事务保护**：批次落库、员工档案连带更新、考勤月度写入均在事务内完成
- **权限到数据**：菜单裁剪 + 查询条件限定 emp_id，普通员工拿不到他人工资数据
- **可追溯**：登录、档案变更、核算、发放写操作日志

## 后续规划

- [ ] 工资单导出 Excel / PDF，工资条邮件推送
- [ ] 多地区社保与个税规则并行（按参保地选择参数组）
- [ ] 核算规则单元测试与 GitHub Actions 构建流水线
- [ ] Web 端员工自助查询，桌面端保留核算与发放
- [ ] 与考勤机 / 打卡数据对接，替代手工录入

## 许可证

[MIT](LICENSE) © 2026 Chen Yeying
