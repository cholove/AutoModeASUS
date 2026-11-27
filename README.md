# AutoModeASUS — 华硕笔记本性能模式自动切换（C# 版）

适配机型：**华硕灵耀X双屏 (Zenbook Duo UX8406, 2024)**，已在实机验证。

> C# 移植版（2026-08-10 交付）。单 exe、零依赖、Win11 原生运行，直接替换原 Python 版。
> 2026-09-07 新增**文件对话框快速跳转（Ctrl+G）**，Python 旧版及迁移期诊断脚本已清理。
> 2026-10-26 新增**对话框自动跳转**（对话框出现即跳转，无需按 Ctrl+G，可在托盘关闭）。
> 2026-11-27 修复托盘图标不变色/无法切换模式：补管理员权限（启动自提权 + 最高权限计划任务自启），详见「权限与开机自启」。

## 功能

| 场景 | 动作 |
|---|---|
| 无人操作 ≥ 5 分钟（无鼠标/键盘输入） | 自动切换到**标准模式**（默认档位，风扇降速） |
| 检测到人工操作（鼠标/键盘） | 自动切回**活动偏好模式**（默认性能，托盘可改） |
| 托盘菜单手动切换 | 三模式一键切换：**性能 / 标准 / 安静**，选择立即生效并设为活动偏好 |
| 托盘「自动切换」开关 | 可暂停/恢复自动规则（勾选=自动开启，取消=纯手动） |
| 手动按 Fn+F 切换 | 程序以实际模式为新偏好，继续运行 |
| **打开/保存对话框中按 Ctrl+G** | **弹出候选浮层，选择任一资源管理器窗口/标签页的文件夹并跳转**（Listary 风格，详见下节） |
| **打开/保存对话框出现时** | **自动跳转到当前资源管理器打开的文件夹**（免快捷键，可托盘关闭） |
| 托盘「文件对话框快速跳转」开关 | 启用/停用 Ctrl+G，状态写入 config.json |
| 托盘「对话框自动跳转」开关 | 启用/停用自动跳转（与 Ctrl+G 相互独立），状态写入 config.json |
| 托盘图标 | **五叶风扇形状**，整体颜色实时反映当前模式（绿=安静 橙=标准 红=性能）；**灰=状态未知**（未获管理员权限，读不到 WMI 状态） |

## 文件对话框快速跳转（Ctrl+G）

在任意"打开/另存为"对话框里按 **Ctrl+G**，会弹出候选浮层列出所有资源管理器窗口/标签页的文件夹，选中后回车即可让对话框导航过去，省去逐级点选。

### 使用步骤

1. 用资源管理器打开目标文件夹（如 `D:\Temp`）。
2. 在任意程序中按 `Ctrl+O` 或"另存为"呼出文件对话框。
3. 按 `Ctrl+G` → 文件名框下方弹出候选浮层（默认选中最近活动的标签页）。
4. `↑` `↓` 选择目标文件夹，`Enter` 注入路径并回车，对话框跳转到该目录；`Esc` 只关闭浮层，对话框保持打开。

- 再次按 `Ctrl+G` 会按最新窗口状态刷新列表。
- 候选行前缀含义：`[当前]` 最近活动窗口的当前标签、`[最近]` 最近活动窗口的其他标签、`[标签]` 其他窗口的当前标签、`[窗口]` 其他窗口的其他标签。

### 支持范围

| 对话框类型 | 支持 | 识别方式 |
|---|---|---|
| Windows 经典/通用打开保存对话框 | ✅ 开箱即用 | 窗口类 `#32770` |
| WPS 文字 / 表格 / 演示 / PDF 的自绘浏览框 | ✅ 开箱即用 | Qt 窗口 + UIA 元素 `KcfdFileDialog` |
| 其他程序的自定义对话框 | ⚙️ 需添加规则 | config.json 的 `QuickJumpRules`，见下文 |

- 路径来源：**Windows 资源管理器**。Win11 每个标签页是独立的 `IShellWindows` COM 条目；程序按帧窗口 Z 序取最近活动帧，再用**帧标题中的活动标签名**与各标签路径末级文件夹名匹配，精确锁定当前活动标签。日志标注判定结果（活动标签[名称] / 首标签回退）。
- 非文件对话框状态下按 Ctrl+G **完全无副作用**，不影响其他程序使用该快捷键。

### 为其他程序添加跳转规则（QuickJumpRules）

对未内置支持的对话框（如 Notepad++、各类 Electron 程序），可在 `config.json` 的 `QuickJumpRules` 数组中添加规则，**重启程序生效**：

```json
"QuickJumpRules": [
  { "Name": "Notepad++", "Exe": "notepad++.exe", "WindowClass": "", "Mode": "win32" },
  { "Name": "某Electron软件", "Exe": "foo.exe", "WindowClass": "Chrome_WidgetWin_", "Mode": "uia" }
]
```

> 键名不区分大小写（`exe` / `Exe` 均可）；托盘开关写回配置时会统一为上述 PascalCase。

| 字段 | 必填 | 说明 |
|---|---|---|
| Name | 否 | 备注名，仅日志显示 |
| WindowClass | 二选一 | 窗口类名**子串**匹配（不区分大小写） |
| Exe | 二选一 | 进程名**精确**匹配，需含扩展名（如 `chrome.exe`），不区分大小写 |
| Mode | 否 | `win32`（默认）=WM_SETTEXT 写编辑框+回车；`uia`=UIA ValuePattern 写入+回车，适合自绘控件 |
| AutomationId | 否 | Mode=uia 时指定目标编辑框的 AutomationId（默认取第一个 Edit） |

**如何获取窗口类名/进程名**：在不支持的对话框中按一次 Ctrl+G，日志（`log\auto-mode.log`）会输出：

```
快速跳转: 窗口未匹配 (class=Chrome_WidgetWin_1 exe=foo.exe), 如需支持请在 config.json 的 QuickJumpRules 中添加规则
```

照抄这两个值写规则即可。

**规则调试建议**：先试 `mode=win32`；若日志提示"未找到可见编辑框"或写入后不跳转，改 `mode=uia`；若 uia 提示"未找到 Edit 元素/可填 automationId"，用 [Accessibility Insights](https://accessibilityinsights.io/) 查看目标输入框的 AutomationId 填入。

**注意**：规则匹配的是前台顶层窗口。回车行为由目标程序解释——若其"文件名框+回车"语义是"打开文件"而非"进入目录"，该程序不适合此方案（日志会看到写入成功但对话框报错）。

### 开关与配置

- 托盘菜单 → **「文件对话框快速跳转 (Ctrl+G)」** 勾选/取消，即时生效并持久化。
- `config.json` 中 `QuickJumpEnabled`：`1`=开启（默认），`0`=关闭。

### 自动跳转（免 Ctrl+G）

对话框**出现时自动跳转**到最近活动的资源管理器文件夹，无需任何按键。适用于标准打开/另存为对话框、WPS 自绘浏览框，以及 `QuickJumpRules` 匹配的窗口。

- 托盘菜单 → **「对话框自动跳转 (免 Ctrl+G)」** 勾选/取消，即时生效并持久化；`config.json` 中为 `AutoJumpEnabled`（默认 `1`）。
- 实现方式：每 250ms 扫描新出现的顶层窗口，命中文件对话框后等待约 400ms（让对话框完成初始化）再注入路径；失败自动重试最多 3 次。
- 自动跳转与 Ctrl+G 热键**相互独立**：即使 Ctrl+G 被其他程序占用而注册失败，自动跳转仍可用。
- **另存为保护**：注入前暂存"文件名"框原有内容（如建议文件名），跳转后轮询等待导航完成（检测到文件名框清空，最长约 4 秒），再自动写回原名称；若用户已自行输入则不干预。
- 程序启动时已经打开的对话框不会被自动跳转（视为基线），只有之后新出现的对话框才触发。

> 自动跳转只在检测到**文件对话框特征**时触发（文件名组合框 / `ComboBoxEx32` / ShellView+编辑框、WPS `KcfdFileDialog`、或 `QuickJumpRules` 且含可见编辑框）。普通消息框、选项框不会误触发。

### 已知限制

| 情况 | 表现与处理 |
|---|---|
| 目标程序以**管理员权限**运行 | UIPI 拦截注入，跳转失败并在日志提示。本程序启动时会自动提权到管理员（见「权限与开机自启」），正常情况下不受影响 |
| Win11 资源管理器**多标签** | ✅ 已支持：帧标题活动标签名 + 标签路径末级文件夹名匹配（2026-10-18 修复）。若标签显示名与文件夹名不一致（盘符根"本地磁盘 (D:)"、库等），退化为取该帧第一个标签路径 |
| 资源管理器停在**主页/快速访问/此电脑** | 地址栏不是文件系统路径，回退逻辑也取不到有效路径，日志提示"未获取到资源管理器当前文件夹" |
| Ctrl+G 已被其他程序占用 | 启动时注册失败，日志提示并自动禁用该功能（如同时运行 Listary / XiaoYao 需先退出其一） |
| 后台无资源管理器窗口 | 日志提示"未获取到资源管理器当前文件夹"，不做任何操作 |

> 实现思路移植自 [XiaoYao_QuickJump](https://github.com/lch319/XiaoYao_QuickJump)（AutoHotkey），本仓库为纯 C# 重写，不依赖 AHK 运行时。

## 快速开始

```bat
:: 后台运行（托盘 + 日志），双击 exe 亦可
:: 若当前不是管理员，程序会自动弹出一次 UAC 并以管理员身份重启自身
D:\Software\AutoModeASUS\AutoModeASUS.exe

:: 安装开机自启（计划任务，登录时以最高权限启动，不弹 UAC；需管理员权限执行）
AutoModeASUS.exe --install

:: 卸载开机自启（删除计划任务并清理旧的 HKCU Run 项）
AutoModeASUS.exe --uninstall
```

开机自启已默认安装完毕，重启后自动生效，无需其他操作。

## 权限与开机自启

切换性能模式走华硕 WMI 通道（`root\WMI` → `AsusAtkWmi_WMNB`），**普通权限访问会被系统拒绝（拒绝访问）**，表现为托盘图标一直是灰色、菜单点击无反应。因此：

- **运行权限**：程序启动时检测自身是否管理员；不是则用 `runas` 重新拉起自身（弹一次 UAC），原实例退出。若用户取消 UAC，则以受限模式继续运行：图标显示灰色（状态未知），模式切换不可用，日志按 60s 限频记录“读取模式失败”。
- **开机自启**：`--install` 注册的是**计划任务** `AutoModeASUS`（`ONLOGON` + `RunLevel=HighestAvailable`），登录后直接以管理员身份运行，不再弹 UAC。旧版本写在 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的自启项会在管理员启动时**自动迁移**为计划任务并删除，避免同一程序被启动两次。

```bat
:: 查看自启任务
schtasks /Query /TN AutoModeASUS
:: 立即启动（不弹 UAC）
schtasks /Run   /TN AutoModeASUS
```

## 命令行

```
AutoModeASUS.exe                后台运行(托盘+日志, 单实例, 无控制台窗口)
AutoModeASUS.exe get            读取当前性能模式（需管理员权限）
AutoModeASUS.exe set balanced   切标准模式   (同 0)
AutoModeASUS.exe set silent     切安静模式   (同 1)
AutoModeASUS.exe set turbo      切性能模式   (同 2)
AutoModeASUS.exe diag           诊断: 枚举 WMI 实例/参数名/返回值（排障用）
AutoModeASUS.exe --install      安装开机自启（计划任务，最高权限）
AutoModeASUS.exe --uninstall    移除开机自启
```

> `set` / `--install` / `--uninstall` 在非管理员控制台下会直接提示“该操作需要管理员权限”，请右键 exe →「以管理员身份运行」后重试。

停止后台进程：托盘菜单「退出」，或双击 `stop.bat`（写 stop.flag，下个轮询周期退出）。

## 配置 (config.json, 首次运行自动生成)

| 键 | 默认 | 说明 |
|---|---|---|
| IdleSeconds | 300 | 无人操作多少秒后自动切标准模式（300=5分钟） |
| PollSeconds | 10 | 轮询间隔（秒） |
| ActivitySeconds | 15 | 空闲低于该秒数视为"有人在操作" |
| IdleModeValue | 0 | 空闲时自动切换到的模式（0=标准/平衡） |
| DefaultActiveValue | 2 | 活动偏好模式（用户操作时切回；2=性能） |
| QuickJumpEnabled | 1 | 文件对话框 Ctrl+G 快速跳转：1=开启，0=关闭（托盘开关会自动写回） |
| AutoJumpEnabled | 1 | 对话框出现即自动跳转（免 Ctrl+G）：1=开启，0=关闭（托盘开关会自动写回） |
| QuickJumpRules | [] | 自定义对话框跳转规则，见「为其他程序添加跳转规则」，修改后重启生效 |
| LogMaxKB | 1024 | 日志轮转大小 |

修改后重启进程生效。

## 技术背景（为什么这样实现）

**UX8406 是 2024 新架构，性能模式通道与普通华硕机型完全不同：**

1. **ATKACPI 设备通道不可用** — `\\.\ATKACPI`（G-Helper 常用）在本机无句柄持有者。
2. **普通 WMI 通道不可用** — `DeviceID 0x00120075`（普通机型性能档）在本机返回 `-2 (ENODEV)`。
3. **真实通道 = "lite thermal policy" WMI 通道** — `DeviceID 0x00110019`。
   - 依据：Linux 内核补丁 `asus-wmi: Add lite thermal policy support`（作者 Joshua Leivenzon，2024-07-31，UX8406 用户本人提交），说明 UX8406 使用不同的 WMI 设备 ID，且模式值映射与普通机型**颠倒**。
4. **模式值映射（lite，与普通机型相反！）**：

   | 值 | UX8406 (lite) | 普通机型 |
   |---|---|---|
   | 0 | 平衡/标准 (Balanced) | 平衡/标准 |
   | 1 | **安静 (Silent)** | Turbo |
   | 2 | **性能 (Turbo)** | 安静 |

   已实机确认：切值 1 后风扇明显安静（用户验证）。

5. **WMI 调用必须带实例路径** — `AsusAtkWmi_WMNB.InstanceName="ACPI\\PNP0C14\\ATK_0"`。用类路径调用会报「无效的方法参数」。
6. **DSTS 输出参数名是 `device_status`（全小写）** — 不是 PowerShell 里常见的 `Status`。读取时若按 `Status` 取值会抛「找不到属性」，返回值 `196610 = 0x00030002`（低字节=模式值）。C# 版 `AsusWmi.cs` 已按此实现，DEVS 返回值兼容 `ReturnValue / Result / device_status` 三种属性名。

## 编译（源码变更后）

源码：`AsusWmi.cs`（WMI 通道层）+ `Program.cs`（主程序/托盘）+ `QuickJump.cs`（Ctrl+G 快速跳转）。需要已装 .NET SDK（本机 10.0.302 等 5 个版本齐备）：

```bat
cd /d D:\Software\AutoModeASUS
dotnet build AutoModeASUS.csproj -c Release
:: 产物在 bin\Release\AutoModeASUS.exe，复制到根目录部署
copy /Y bin\Release\AutoModeASUS.exe AutoModeASUS.exe
```

- 目标框架 **net48**（.NET Framework 4.8，Win11 自带），引用 System.Management / System.Windows.Forms / System.Drawing / System.Web.Extensions / Microsoft.CSharp / UIAutomationClient / UIAutomationTypes / WindowsBase，均为系统程序集，产出约 50KB 单 exe（含图标资源），零第三方依赖。
- 图标：`fan.ico`（五叶风扇，多尺寸 16~256px，由 `make_fan_icon.py` 生成，可改后重跑）；csproj 的 `<ApplicationIcon>fan.ico</ApplicationIcon>` 负责嵌入 exe；托盘图标由 `Program.cs` 的 `MakeIcon()` 运行时绘制（同款风扇几何，整体按模式变色：安静=绿 / 标准=橙 / 性能=红）。改 exe 图标后需重新编译才会生效。
- 注意：本机安全策略禁止直接调 `csc.exe` 编译任意代码，请一律走 `dotnet build` + csproj 标准通道。

## 依赖

- 无。exe 为 .NET Framework 4.8 目标，Windows 10/11 原生运行，不需要安装任何运行时。

## 日志与排障

- 日志：`log\auto-mode.log`（超 1MB 自动轮转为 .old，UTF-8 编码）
- 常见问题：
  - **读取模式失败 / 无效的方法参数**：确认华硕 System Control Interface 驱动正常（设备管理器里能看到 ATK 设备）。可用 `AutoModeASUS.exe diag` 逐层打印 WMI 枚举、实例路径、inParams/outParams 属性名及返回值。
  - **托盘图标一直是灰色 / 点菜单切不了模式**：日志里是 `读取模式失败` 或 `托盘切换失败: 拒绝访问` → 进程没有管理员权限。确认任务管理器里 `AutoModeASUS.exe` 的“以管理员身份运行”列为“是”；若不是，退出后重新启动（会弹 UAC）或用 `schtasks /Run /TN AutoModeASUS` 启动。
  - **提示"已有实例在运行"但找不到进程**：单实例互斥锁名为 `AutoModeASUS_Singleton`（**与旧 Python 版同名，两版天然互斥**）。有残留进程时用 `Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -match "AutoMode" }` 找到后杀之。
  - **开机自启不生效**：`--install` 注册的是计划任务，用 `schtasks /Query /TN AutoModeASUS` 确认存在且 `RunLevel=HighestAvailable`、`Command` 指向 `D:\Software\AutoModeASUS\AutoModeASUS.exe`；重新执行一次 `AutoModeASUS.exe --install`（需管理员）可重建。若仍有旧的 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AutoModeASUS` 条目，管理员启动程序时会自动迁移删除。
  - **想改空闲时长**：编辑 config.json 的 `IdleSeconds`，改完重启进程。
  - **托盘图标颜色与模式不符**：状态每 PollSeconds（10s）刷新一次，属正常轮询延迟。
  - **Ctrl+G 无反应**：查日志。① 热键被占用会提示"注册失败"，退出 Listary/XiaoYao 等同类工具后重启本程序；② 只有前台是文件对话框时才生效；③ 日志"未找到文件名编辑框/未识别到 WPS 文件浏览框"说明该对话框形态未覆盖。
  - **WPS 浏览框跳转失败**：确认 WPS 版本较新（自绘框 UIA 类名为 `KcfdFileDialog`）；旧版 WPS 走的是系统标准对话框，按 `#32770` 路径处理。
  - **自动跳转不生效**：确认托盘「对话框自动跳转 (免 Ctrl+G)」已勾选；日志中应有 `自动跳转: 已开启` 与 `自动跳转: 检测到对话框`。若对话框出现但未被识别，说明其结构不满足文件对话框特征，可加 `QuickJumpRules` 规则。
  - **不想自动跳转**：托盘菜单取消勾选，或把 `config.json` 的 `AutoJumpEnabled` 改为 `0`。

## 更新记录

| 日期 | 内容 |
|---|---|
| 2026-11-27 | 修复"托盘图标不变色 / 鼠标点菜单切不了模式"：根因是 WMI 通道需要管理员权限，重启后由 `HKCU Run` 以普通权限启动导致 `拒绝访问`。新增启动自提权（`runas` 重启自身，取消 UAC 则降级为只读运行）、开机自启改为 `ONLOGON + HighestAvailable` 计划任务并自动迁移旧 Run 项、读失败时图标显示灰色（状态未知）且按 60s 限频记日志、CLI 写操作在非管理员下给出明确提示 |
| 2026-10-26 | 新增对话框**自动跳转**（免 Ctrl+G）：每 250ms 扫描新出现的文件对话框（标准 `#32770`、WPS `KcfdFileDialog`、`QuickJumpRules` 窗口），延时 400ms 注入并最多重试 3 次；另存为对话框跳转后自动恢复原建议文件名；新增托盘开关与配置项 `AutoJumpEnabled`（与热键独立） |
| 2026-10-18 | Ctrl+G 修复 Win11 多标签取错路径：按帧分组 `IShellWindows` 标签条目，用帧标题中的活动标签名匹配末级文件夹名，精确取当前活动标签（原逻辑因标签 HWND 非顶层窗口而恒取首个标签；曾试验 UIA 地址栏方案，新版资源管理器不暴露路径已弃用）；删除历史中的 `CSharp_迁移方案.md` |
| 2026-09-07 | 新增 `QuickJump.cs`：文件对话框 Ctrl+G 跳转到资源管理器当前文件夹；支持 WPS 自绘浏览框（Qt + UIA）；新增 `QuickJumpRules` 自定义窗口规则，扩展其他程序对话框支持；托盘新增开关项并持久化到 config.json；清理 Python 旧版（`AutoMode.py`）、8 个 `diag_atk*.py` 诊断脚本、`system_test.py` 及测试输出文件；新增 `.gitignore` |
| 2026-08-10 | C# 移植版交付（托盘三模式切换、空闲自动切标准、手动干预检测、开机自启、日志轮转） |
| 2026-08-09 | Python 原型与 UX8406 WMI 通道探测（lite thermal policy，`DeviceID 0x00110019`） |

## 停止脚本 (stop.bat)

```bat
@echo off
echo. > "%~dp0stop.flag"
echo 已发送停止信号，AutoMode 将在下一个轮询周期退出。
```
