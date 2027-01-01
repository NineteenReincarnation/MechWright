# RimWorld 1.7 单位 XML 字段覆盖追踪

> 基线：2026-11-13；此表记录可审计的证据级别，不是完成率声明。

## 证据等级

- **已确认可写入 XML**：有对应游戏版本的原版 XML 实例，且编辑后通过往返测试；实际游戏加载仍须单独验证。
- **仅在样本出现**：从本机 Core / DLC Def XML 观察到；样本不代表所有合法字段，也不代表任意 Def 可插入。
- **仅在 DLL 中观察到**：Assembly-CSharp.dll 的公开字段或枚举候选；尚未确认 XML 装载规则。
- **未验证**：无足够样本、元数据或测试，不向用户宣称已支持。

## 当前实现与缺口

| 范围 | 现有实现依据 | 状态与下一步 |
| --- | --- | --- |
| ThingDef / PawnKindDef 基础标量 | InspectorFieldCatalog、NativeFieldCatalog、GameAssemblyFieldCatalog | 部分可编辑；逐字段补充原版 XML + 游戏加载证据 |
| RaceProperties / graphicData | 内置字段目录、DLL 元数据一层嵌套 | 部分可编辑；复杂子类和覆盖规则未验证 |
| statBases | 已观察到的原版 XML 字段与内置常用字段 | 部分可编辑；StatDef 引用合法性未全面验证 |
| comps / verbs / tools / lifeStages | 原生列表编辑器及原始 XML 保留路径 | 列表成员不得当作独立标量插入；需 Class、li、顺序往返测试 |
| BodyDef / BodyPartDef | BodyStructureEditor 及其测试 | 部分支持；实际 DLC 全量字段和树约束待核对 |
| Hediff / Ability / Recipe / 武器 / 弹丸 | 通用 Def 与专项编辑器 | 未完成全字段验证；需分类型构建样本矩阵 |
| Royalty / Ideology / Biotech / Anomaly / Odyssey | DefCatalog 按安装目录分别扫描 | 扫描能力不等于覆盖；每个 DLC 的实测字段数量待记录 |
| 继承 / Class / MayRequire / PatchOperation | DefDocument 原始 XML 模型 | 无损往返与变更最小化仍需系统性回归 |
| 未知 Mod 扩展 | XML 原始节点可保留 | 不应自动作为已验证可插入字段 |

## 本轮改进

- NativeFieldCatalog 对 `li`、`comps`、`verbs`、`tools` 等集合/多态路径禁止直接标量插入；仍保留样本字段供参考。
- 新增针对集合路径、正常 race 标量及拒绝插入后 XML 不变性的回归测试。
- 未获取本机 RimWorld 1.7 全 DLC 的真实 XML 和 DLL，不能生成可信的全量字段数量或覆盖百分比。

## 2026-12-28 增量：CLR 集合候选独立报告

- `FieldCoverageReport` 的 Markdown 报告新增“仅从程序集元数据推导的 CLR 集合成员”章节，分别展示 List / Dictionary 候选的泛型定义、元数、元素/键/值类型、Field/Property 来源、声明类型与继承状态。
- JSON 新增独立 `DllCollectionCandidates` 数组；不并入 XML 样本 `Rows`、普通 `DllCandidates` 或 `DllPropertyCandidates`，状态固定为“仅在 DLL 中观察到”。
- 新增报告测试断言，使用测试程序集中的 `RaceProperties.tools : List<string>` 合成元数据验证 JSON/Markdown 输出及不污染 XML 样本行。
- 此实现只让既有集合目录可审计，不识别 XML `li` 映射、不生成编辑器模板、不升级 XML 可写状态。未扫描官方 RimWorld 安装，未增加已确认可写字段。

## 下一轮优先级

1. 从合法安装的 Core + DLC 扫描结果导出字段清单，分别统计观察到的路径、DLL 候选、内置字段和缺口。
2. 对每种集合建立有来源证据的元素类型/属性/排序规则，不用单纯路径猜测替代 schema。
3. 增加 ParentName、Class、Inherit、MayRequire、注释与未知节点的多文件往返及撤销测试。
4. 在 UI 中显式展示四种证据状态，并为不可信字段阻止静默写入。

## 2026-11-14 增量：多态父节点保护

- NativeFieldCatalog 现在检查样本字段的祖先是否含 `Class` 属性：位于多态对象内部的叶子字段仍作为样本展示，但不提供直接标量插入。避免把 `race Class="..."` 下观察到的字段误当作可安全新建的普通 `race` 子项。
- Apply 再次执行路径安全检查，防止调用方构造 `CanInsert=true` 的集合路径绕过扫描阶段的限制。
- 新增两项回归测试：多态父节点与普通 statBases 字段对照；伪造集合路径被拒绝且 XML 和 dirty 状态保持不变。
- 证据等级：这些是**编辑器安全约束及合成 XML 测试**，不是 RimWorld 1.7 原版 / DLC 实测字段，也不是游戏加载验证。覆盖百分比仍未知。
- 待办：实际安装的 Core + 全 DLC 样本统计、程序集候选和游戏加载验证；另需核对所有合法多态节点的 XML 装载规则，避免把安全阻止误写成字段本身不合法。

## 2026-11-15 增量：目标文档结构校验

- 原生样本目录中的安全标量路径，不能自动证明当前目标文档同一路径可直接修改。Apply 现额外检查**目标 XML** 的每一级父节点是否带 `Class`，以及目标路径是否存在重复同名元素；不明确的情况拒绝写入，交由带类型的专用编辑器处理。
- 新增两项合成 XML 回归测试：目标父节点有 `Class`；目标标量路径重复。两种情况均要求拒绝后原 XML 与 dirty 状态不变。
- 此项属于目标文档防误写保护，**不是** RimWorld 1.7 DLC 字段合法性验证；真实游戏数据覆盖率仍未知。
- 下一步优先实现对重复列表成员的明确定位编辑（保留顺序、属性和撤销），而非放宽标量路径限制。

## 2026-11-16 增量：精确定位列表标量

- NativeListEditor 新增 SetItemField：先用完整 XML 路径定位现有 li，再用相对路径定位唯一现有叶节点。只修改已存在的文本叶子，不猜测重复子项，也不自动创建未知结构；通过 DefDocument.Transform 进入撤销/重做历史。
- 同名列表容器重复出现时拒绝隐式选取首个容器，避免错误修改。
- 新增合成 XML 测试：修改 verbs/li/defaultProjectile 后导出重载、保留 Class/Inherit/注释、撤销与重做；缺失叶子、非法路径、重复容器均拒绝。
- 证据等级：**编辑器结构操作的合成测试**，并非已确认可写入 RimWorld 1.7 的具体字段；该 API 目前是底层能力，尚未宣称已接入全部可视化控件。
- 后续优先级：将精确叶子编辑接入现有列表 UI；为重复子节点提供显式索引定位和专用控件；从合法游戏安装获取 Core/全 DLC 的 XML 与 DLL，建立按包/Def 类型/字段路径的可审计覆盖矩阵。

## 2026-11-17 增量：嵌套重复子节点的显式索引

- NativeListEditor.SetItemField 支持相对路径中用从 1 开始的索引指定重复子元素，例如 `parts/li[2]/coverage`；未写索引时仍必须唯一匹配，避免静默修改第一个 `li`。
- 拒绝不存在的索引、零索引、非法路径和歧义节点，操作失败不应产生脏状态；继续只编辑已存在的文本叶节点，不自动生成未验证字段。
- 新增合成 XML 回归用例：选择第二个重复子节点、导出重载、保留 ParentName / Class / 未知属性及节点、撤销重做；真实 RimWorld 1.7 游戏加载验证尚未完成。
- **现阶段仅完成底层精确定位能力**，未声称已接入直列式 UI；下一步应在实际使用的 DocumentWorksheetView 中提供嵌套列表节点的直观选择和输入控件。
- 本轮没有 Core/全 DLC 的完整 XML 与程序集扫描结果；字段覆盖率仍未知，证据等级属于编辑器合成测试而非游戏字段合法性确认。

## 2026-11-18 增量：现有嵌套字段的直列式 UI

- DocumentWorksheetView 的复杂结构区域新增现有 XML 节点的逐行可视化编辑，使用 DocumentNodes / DocumentNodeRow 的已有类型控件（文本、数值、布尔、枚举）和逐项保存按钮；通过 SaveDocumentNode → DocumentWorksheetEditor.UpdateValue → FreeformDefinitionEditor.SetValue 复用原有可撤销编辑链路。
- 列表内部已存在的叶节点可直接按可见标签填写，不要求用户输入 XML 路径或原始 li 片段。分组只显示结构提示，不作为普通标量写入；未修改的行不触发保存。
- 本次没有新增字段合法性判定或自动创建列表元素的能力。尚需验证 Avalonia UI 运行行为、重复列表项路径、含 Class 的子节点以及真实 Core/全 DLC 数据；不将 UI 接线视为游戏 XML 字段已确认支持。
- 下一步：在现有列表 UI 中提供明确的 li 成员选择、添加/删除/排序与字段证据标识；增加 UI 自动化及真实游戏样本往返测试。

## 2026-11-19 增量：快速添加路径的目标父节点保护

- DocumentWorksheetEditor.AppendFieldPath 在已有父路径出现多个同名分组时拒绝隐式选取第一个；若目标路径经过带 `Class` 属性的父节点，也拒绝无类型信息的快速插入。此限制针对“快速添加标量”入口，**不禁止**高级编辑器对合法多态或重复列表进行明确定位操作。
- 保留唯一普通分组的快速添加能力；使用 DefDocument.Transform 的事务回滚与撤销/重做机制。
- 新增合成 XML 回归用例：多态 race、重复 race、嵌套多态 stats 均应拒绝且不改变原 XML、revision 和 dirty 状态；唯一普通 race 分组仍可添加字段并撤销重做，保留 ParentName、未知节点和注释。
- 证据等级：仅验证编辑器结构安全性；**没有**新增任何已确认的 RimWorld 1.7 Core/DLC XML 字段。真实游戏扫描、全量字段覆盖率和游戏加载验证仍待完成。
- 下一步：优先在直列式 UI 中为重复 `li` 成员提供明确选择、添加、删除和重排操作，并将字段证据状态直接呈现在行内。

## 2026-11-20 增量：列表叶节点 CDATA 保留与无操作保护

- NativeListEditor.SetItemField 在编辑单一 CDATA 文本叶节点时直接修改已有 XText/XCData 节点，避免 XElement.Value 替换节点而把 CDATA 转成普通转义文本。
- 若新值与现有文本相同，直接返回，不产生 Transform、revision 或 dirty 状态变化。
- 若叶节点包含多个文本/CDATA 节点，拒绝普通单值编辑并提示使用高级 XML 编辑器，避免意外合并混合文本结构。
- 新增合成 XML 回归测试，覆盖 CDATA 往返、撤销重做、未知属性保留、无操作不变脏以及混合文本拒绝修改。
- 证据等级：编辑器 XML 无损性合成测试；**未新增原版或 DLC 字段合法性证据**。实际游戏字段扫描与游戏加载验证仍未完成。
- 下一步仍应优先推进直列式 UI 的列表成员选择、新增/删除/重排与 Core + 全 DLC 字段覆盖矩阵，避免将此类 XML 安全改进误计入字段覆盖率。

## 2026-11-21 增量：逐行保存与批量保存使用相同的字段校验

- DocumentWorksheetViewModel.SaveDocumentNode 现在先调用 StandardFieldRules.Validate，再执行 DocumentWorksheetEditor.UpdateValue；之前 CommitDocumentInputs 有此校验，逐行“保存”入口却没有，导致两条编辑路径行为不一致。
- 对于值未变化的行仍不执行写入；不合法输入抛出明确错误并沿用现有 DocumentMessage/ReportError 反馈，不进入 XML 修改链路。已有批量保存校验逻辑不变。
- 证据等级：**应用层校验一致性代码改进**。本轮没有获得原版/DLC XML 或 DLL，也没有新增已确认可写入 XML 的字段。该改动需要 CI 编译与 Windows UI 交互回归；不能视为全字段覆盖进度。
- 后续仍优先完成 li 列表项的零 XML 新增、删除、排序控件及游戏安装扫描生成的按 DLC 字段证据矩阵。建议为逐行保存与批量提交增加相同非法输入的 UI/ViewModel 回归测试，验证失败时 XML、revision、dirty 状态均不变。


## 2026-11-22 增量：可视化列表项管理（MW-02 首批）

- 在普通 XML 主工作站 `DocumentWorksheetView` 的“复杂结构与其他定义”区域加入直接的列表/成员选择、**新增空白 li、复制、上移、下移、删除**。无需输入原生 XML 片段，选中项仍能在下方已有的逐行结构编辑器中查看与修改。底层复用 `NativeListEditor` 和 `DefDocument.Transform`；支持定义已有的直接子列表及原先已知的常用列表名。
- 在机械体“战斗”的 `VisualModuleBuilderView` 补上已有列表项**复制/上下排序**，复制保留子字段与节点属性；边界处禁用对应移动按钮，删除后尽量保持附近的有效选中项。
- 将以上操作接入 `UiSmokeCheck` 的主工作站/战斗工作站路径，覆盖创建、复制、顺序、选中状态、撤销/重做、嵌套字段保留、删除。**CI 的最终运行结果需要单独确认**；本记录不等于测试已成功运行。
- 此增量只证明**可视化交互接线与结构编辑能力**，不证明任意 `li` 的具体 RimWorld 字段合法，也不声称完成 MW-02 的全量多态/字段类型支持。对复杂 `Class`、继承列表与未知扩展，仍应优先完整保留现有数据。
- **下一步**：根据真实 Core + DLC 字段证据，完善列表项的类型化新建和属性选择、嵌套 `li` 的直观定位、主页面的字段证据状态和实际游戏加载验证；覆盖率仍为未知。

## 2026-11-22 第二批：列表字段聚焦与本机证据报告（MW-02 / MW-01）

- 结构编辑区域根据当前选择的 `li`，只展示该成员及其子字段；取消成员选择则恢复完整定义的节点列表。源数据仍是原 `DocumentNodes`，不建立第二份可写 XML 状态。
- 新增 `FieldCoverageReport`，直接基于连接到的**本机合法 RimWorld 安装**生成 Markdown 清单：Core/各 DLC 的扫描存在性与有 defName 定义数、观察到的字段路径及类型、来源包和出现次数、编辑器可直插策略、CLR 元数据候选及其是否见于 XML 样本。
- 左侧“连接本机游戏字段”旁增加“导出字段证据清单…”按钮；只在真实游戏目录成功扫描后启用，通过用户选定的目标位置安全写入 Markdown，不向仓库复制任何游戏 XML、程序集或图片。
- 加入合成 XML 的基础 UI Smoke 断言，检查报告同时包含正常标量、受保护的列表子字段以及缺失 DLC 说明；真实运行结果仍以 CI 为准。
- **证据边界**：报告输出的是样本观察结果和候选元数据，仍然**没有**实际 RimWorld 1.7 + 全 DLC 环境的字段覆盖百分比或游戏加载认证；外部 Mod 的新增字段也不属于当前官方样本清单。


## 2026-11-22 第三批：Class / 标量 li 与跨文件诊断（MW-02 / MW-03）

- `NativeListEditor.SetItemClass` 通过选中成员的完整 XML 路径精确设置或移除 `Class` 属性；无变化不产生撤销历史，拒绝控制字符及超长输入，保留同层其他成员、未知属性、`Inherit` 和注释。普通文档配置页已提供对应的 **Class 编辑栏**，不要求手写 XML。
- `DocumentWorksheetViewModel` 针对选中 `tools/li`、`verbs/li`、`comps/li` 提供常用子字段提示。**这些仅是 UI 填写建议**：能选择字段不等于该字段与选定 CLR Class / 游戏版本相容，不把建议计入已验证字段数量。
- 调整空的 `li` 节点显示：当它没有子元素时可作为普通文本叶子编辑（例如 `abilities/li` 中的 DefName 引用）；带子元素的 `li` 仍以分组展示。新增、保存、撤销继续复用已有文档命令链。
- `MechWorkspace.Validate` 新增**保守的跨文件引用检查**：项目内存在相同 DefName 但目标 Def 类型不符时输出 `MW022` 警告；仅在用户已连接本机游戏目录并传入游戏目录时，针对工程和游戏目录都未解析到的已知引用输出 `MW021` 警告。外部 Mod 可以提供缺失的定义，因此两种情况都不视为已确证的游戏加载错误；不连接游戏目录时不把普通原版引用当作缺失。
- 根节点为 `Patch` 的 XML 现在检查标准 `xpath` 字段是否为空或语法无法解析，给出 `MW024` **非阻断警告**；不运行补丁、不假设游戏载入顺序，也不把 XPath 在当前文件里未命中视为错误。
- 补充 `NativeListEditorTests`、`MechWorkspaceTests`、`PatchValidationTests` 和 UI Smoke 场景，针对 Class 无损往返、原文不变、跨文件改名/撤销、未安装原版时的未知引用、XPath 语法、空 `li` 文本编辑进行回归。**最终编译/测试状态以当次 GitHub Actions 结果为准**。
- 后续仍需完整的多态对象字段类型来源与类型合法性检查、实际 RimWorld 1.7 原版 DLC 数据扫描、通过真实 Mod 加载的 Patch XPath 生效检查和更全面的引用路径覆盖。**本增量没有新增游戏实测覆盖率。**


## 2026-11-22 第四批：可定位诊断和 ParentName 继承检查（MW-03）

- 重构诊断行的数据绑定：`DiagnosticRow` 直接保留诊断的 `Code`、`Severity`、XML `Location` 与所属工程 `FilePath`，不再把文件路径拼入不可解析的提示文本。
- 现有“设计检查”页增加可选中的文件与引用诊断列表；普通 XML 配置页增设只在有诊断时出现的折叠列表。点击“定位”能切换到对应文件、Def 和已有的最近 XML 节点，并展开原有高级结构编辑，不新增独立向导。对缺失或 Patch XPath 等不能定位为普通 Def 字段的情况，明确保留源文件路径和无法精确定位的信息。
- `DefValidation` 的 Def 诊断位置改用 `DefDocument.GetPath`，使混排多个 Def 类型时不再误用全局定义索引形成错误的同类型序号。UI Smoke 覆盖多文件、混排类型和实际诊断定位操作。
- `DefCatalog.CatalogScan` 现在从用户本机安装 XML 的 `Name` 属性建立只读 `ParentTemplates` 索引；`TemplateInheritanceDiagnostics` 检查当前工程同类型模板重名（`MW031`）、本地可证明的 `ParentName` 循环（`MW032`），以及在本机扫描结果和工程中都未找到、又没有直接 `MayRequire` 条件的模板名（`MW030`）。均为**非阻断警告**，不模拟模组加载顺序或声称第三方模板不存在。
- 新增 `TemplateInheritanceDiagnosticsTests` 及必要 UI Smoke 验证。此轮修改的是可审计的静态检查和 UI 操作，没有获得原版/DLC 的真实加载结果，不改变全量字段覆盖率未知的结论。
- **后续**：继续验证继承/条件依赖/加载顺序，完整支持对所有引用源类型的检查；在真实游戏中核对 XML、Patch 和父模板解析行为。


## 2026-11-22 第五批：引用链扩展与 DLC 条件语义（MW-03）

- `DefinitionReferences` 仅扩展**显式、可确定类型的原生引用位置**：`ThingDef` 的 `race/body`、`projectile/damageDef`、`verbs/li/defaultProjectile`、`tools/li/linkedBodyPartsGroup` / `capacities/li`、制作配方/研究/配方使用者、`thingCategories/li` 和 `costList`；`RecipeDef` 的产品、研究、工作台、材料过滤器；`FactionDef` 的兵种/组类型；`DamageDef` 的 Hediff / 音效；`ResearchProjectDef` 的前置研究等。仅把列表的 `li` 文本或键名式资源列表识别为引用，不将 `weaponTags`、`tradeTags`、`Class` 等普通标记误判为 DefName。所列路径是实现中的保守白名单，**不代表全 DLC 的所有引用字段已经完成扫描验证**。
- 对引用节点及祖先上的 `MayRequire`、`MayRequireAnyOf` 保留条件包 ID，并在现有引用视图显示。只有非条件引用才产生 `MW021`（扫描目录未解析）与 `MW022`（同名异类型）警告，减少合法可选内容的误报。
- 新增 `MW041`：工程内**仅有条件性定义**的目标，被其他未带条件的节点引用时给出风险警告。该检查不猜测原版与第三方实际加载顺序；同名原版目标已被扫描时不直接视为断链。
- 新增 `DlcConditionDiagnostics`，根据本机扫描时各 DLC 的 Def 目录存在性输出 `MW040` *信息*：某文件包含该 DLC 的 `MayRequire` 或完全未在本机找到可满足的已知 `MayRequireAnyOf` 分支。对含第三方候选的 `AnyOf` 不推断必然缺失；**文件存在不证明 DLC 已启用**，这类信息不阻断导出。
- 增加针对武器→弹丸→伤害、研究/材料/产品、派系兵种、非 Def 标签、嵌套 MayRequire、条件目标与 DLC 目录信号的合成 XML 测试。**Windows CI 的编译/回归结论以对应运行记录为准**；尚未取得真实 RimWorld 1.7 加载、官方全 DLC 引用字段全覆盖或 DLC 加载顺序验证结果。


## 2026-11-23 增量：实机验收记录与 Player.log 安全分析（MW-04 首批）

- 现有“设计检查”视图增加**实机验收**区域，用户可注明游戏版本、实际启用的 DLC/Mod、测试者及观察；逐项人工确认加载、生成机械体、部件/贴图、战斗技能、培育、导出重导入。它不是独立向导，也不会改变当前 XML。
- 支持从本机选取 `Player.log` 或 `.txt`，内存中扫描已知工程 DefName 与疑似错误关键词**同一日志行**的交集，并展示可能问题的行号、类别和 DefName。最多读取 12 MB 日志、最多保留 100 条摘要；原始日志文本、堆栈、机器路径和完整报错**不进入应用持久状态或生成报告**。不同 Mod 引发的错误、跨行信息及未匹配的新旧别名仍可能漏检或误检，因此报告始终称为“可疑信号”，不是自动诊断实机结果。
- 新增导出 `MechWright-Game-Verification.md`，包含人工核验项、解码后的日志文本 SHA-256、当前 XML 工程指纹和日志对应的导入时工程指纹、错误行号与摘要；能发现日志导入后编辑器中的 XML 已变更，但**不能**证明实际游戏使用的是哪次导出版本。未导入日志、全部勾选、日志未找到错误，都**不能**自动显示实机通过。
- 切换到另一工程或独立 XML 时清除上一份日志与勾选结果；日志分析在后台线程执行，防止主窗口因较长日志扫描而卡住。导出使用现有原子文件保存器，游戏安装目录不被修改。
- 增加 `GameLoadEvidenceTests` 覆盖隐私、行号、边界、误匹配及工程修改后的指纹不一致；Windows UI Smoke 覆盖验收页创建与未验证状态的报告导出。以上均为程序内模拟输入和测试，**截至本记录尚无真实 RimWorld 1.7 加载/生成/战斗的实测凭证，MW-04 尚未验收完成**。本轮 GitHub Actions 的最终结果须另行确认。


## 2026-11-23 第二批：实机日志到 Def 定位、导出目录 XML 重导入核对（MW-04）

- `GameLogIssues` 将 Player.log 的每个相关 DefName 与**当前工程内唯一确定的 Def 类型和相对 XML 路径**关联；“定位日志关联的工程 Def”可从既有“设计检查”页返回主配置工作站并选中正确文件/定义。**同名定义不唯一或已删除时不跳转猜测**，仍可查看原始日志行号，人工核查。
- 新增 `GameExportAudit`，使用现有安全只读的 `WorkspaceDiskService.ImportAsync`，选取上次导出的 Mod 目录后与**当前编辑器 XML**逐文件核对。结果区分相同、当前工程中存在但导出缺失、导出额外、XML 文本不同；保留来源与导出目录两份 XML SHA-256，以及缺失/新增路径的摘要（不拷贝完整 XML 进报告）。
- 主验收页可以展示核对结果并导出 Markdown 凭证：附日志关联 Def 的工程相对位置，以及两份 XML 快照与当前工作站状态是否一致。**核对不会修改当前工作站或用户导出目录；即使 XML 文本完全一致也不表示游戏已加载成功。**核对不包含 `About.xml`、纹理/音效资源、其他 Mod 依赖、最终运行时 Patch 结果或 Mod 启用顺序。
- 切换工程清理上一个工程的日志、勾选、版本与手动记录，避免跨工程污染。普通 XML 更改后刷新验收页的快照状态；附加合成 XML 单元测试及 Windows UI Smoke 断言覆盖缺失/额外/不同 XML、同名拒绝跳转及日志到 Def 导航。
- **证据等级**：代码和合成 XML 测试；`RimWorld 1.7` 的实际加载、生成与战斗仍需使用者在游戏中确认，不能从 CI、日志零错误或 XML 对照结果推导。最终 Windows CI 状态应以对应运行记录为准。


## 2026-12-02 增量：确定性 CSV 样本证据导出

- `FieldCoverageReport.GenerateSampleCsv` 新增机器可读 CSV 导出，与既有 JSON 使用同一 `EvidenceRows` 数据源；列为 Def 类型、XML 相对字段路径、来源包、显式 Class 上下文、样本出现次数及证据状态。
- 按 Def 类型、路径、包名、Class 上下文使用序数排序；文本列采用 RFC 4180 双引号包裹及双引号转义，数字使用不变区域性格式。只输出样本证据，不将 DLL 候选混入 XML 样本行。
- 该 API 与 JSON 一样要求扫描来自合法游戏安装目录。它尚未接入 UI 导出按钮；本轮没有运行构建或回归测试，因此仅记录为已提交源码实现，不能标记为通过验收。
- 证据状态固定为“仅在样本出现”。未新增“已确认可写入 XML”记录，也未取得 RimWorld 1.7 Core / DLC 实际扫描结果或游戏加载凭证。覆盖率仍未知。
- 下一步：在现有导出入口加入 CSV / JSON 格式选择；为 CSV 引号、逗号、换行、空 Class、重复记录排序和非合法安装目录拒绝路径补充自动化测试；随后验证 CI。

## 2026-12-03 增量：跨平台确定性 CSV 换行

- 复核 `FieldCoverageReport.GenerateSampleCsv` 后发现，虽然字段排序和数字格式已固定，但 `StringBuilder.AppendLine` 仍使用宿主平台换行符，导致相同证据在 Windows 与 Linux/macOS 上可能产生不同字节输出。
- 改为显式 RFC 4180 记录分隔符 CRLF；字段仍统一双引号包裹，内部双引号仍按双写转义，数字仍使用不变区域性格式。该变更只影响 CSV 字节规范，不改变 JSON、Markdown 或字段证据等级。
- 本轮提交为源码级修正；尚未运行构建、CSV 单元测试或真实游戏扫描。需要补充跨平台字节一致性及含 CR/LF、逗号、双引号字段的测试后才能标记验收通过。
- 仍未接入 CSV/JSON UI 格式选择；当前报告只包含样本观察证据，DLL 候选、版本/源哈希、导入编辑导出重载验证和游戏加载凭证尚未形成统一台账。覆盖率仍未知。


## 2026-12-04 增量：字段证据报告格式接入现有导出入口

- 现有“导出字段证据清单”保存对话框现在提供 Markdown、JSON、CSV 三种文件类型；根据用户最终选择的扩展名调用对应报告生成器，并继续复用原子文件写入器。
- ViewModel 统一通过格式参数分派三种报告；未知格式明确拒绝，不会回退成错误扩展名内容。
- JSON/CSV 仍严格标记为“仅在样本出现”，只含非空 XML 文本叶节点及显式 Class 上下文；不混入 DLL 候选，不宣称 XML 可写或游戏加载通过。
- 本轮未获得实际游戏安装扫描数据；也未执行编译、UI Smoke 或单元测试。需要 CI 验证文件选择器在 Windows Avalonia 环境中的扩展名行为，尤其是用户手动修改扩展名的情形。

## 2026-12-05 验收：三格式证据导出 UI 与 Windows CI

- 复核当前 `main`：字段证据导出入口位于主窗口左侧，提供 Markdown、JSON、CSV 文件类型；根据最终保存路径扩展名分派到 `Generate`、`GenerateSampleJson`、`GenerateSampleCsv`，并复用 `AtomicFileWriter`。ViewModel 格式分派拒绝未知格式；没有新增向导。
- 查询提交 `1e00fe7c0c736d6af9c81866ed2157a607a44b33` 的 push 工作流：Run [47395067087](https://github.com/NineteenReincarnation/MechWright/actions/runs/47395067087) 于本次复核时已完成且结论为 **success**。build job 的 Restore、Release Build、Tests、Windows desktop publish、UI workflow smoke、bundle verification 和 app sync 步骤全部成功。随后自动生成的 `ff1342bc019ad84cc46a2bab1f1a48a59f528b39` 仅更新 `app/MechWright.App.exe`，属于该工作流发布产物，不是新的源码功能。
- 本次核对的 `NativeFieldCatalogTests` 已覆盖普通标量、列表成员、多态父容器、手工构造不安全路径、拒绝修改时文档不变等情形；但没有找到独立的 `FieldCoverageReportTests`。因此 CSV 的引号/逗号/CR/LF、CRLF 字节、JSON 反序列化及跨格式确定性仍缺少专项单元测试。CI 成功只说明现有测试通过，不代表这些未写的断言已验证。
- **发现的台账缺口**：当前 JSON/CSV 记录仍只含 Def 类型、相对路径、包、显式 Class 上下文和出现次数；缺少游戏构建号、源文件 SHA-256、DLL 成员声明类型、导入编辑导出重载状态及游戏加载状态。因此它们是样本观察导出，不符合 `FIELD-EVIDENCE-LEDGER.md` 所定义的完整逐条审计记录格式；不得将其称为完整证据台账。
- 未取得本机 RimWorld 1.7 Core / Royalty / Ideology / Biotech / Anomaly / Odyssey 安装目录扫描结果或真实游戏加载凭证。样本数量与实际覆盖率仍未知；本次没有新增“已确认可写入 XML”字段。
- **下一步**：先为 `FieldCoverageReport` 增加独立单元测试，固定 CSV RFC 4180 转义和 CRLF、JSON schema/排序及非法安装目录拒绝行为；再扩展扫描源记录，使包内每个 XML occurrence 能关联源文件相对路径与 SHA-256、游戏版本来源及显式 Class；最后按台账定义实现四级证据状态和扫描差异，而不是给现有样本行补造 DLL / roundtrip / load 值。


## 2026-12-06 复核：逐文件来源与现有验收能力的边界

本次从当前 `main` 重新核对 `DefCatalog`、`NativeFieldCatalog`、`GameAssemblyFieldCatalog`、`GameLoadEvidence`、相关测试及证据规范。记录以下实现状态，避免把不同层级的能力合并计数：

- `DefCatalog.Scan` 已按 Core / Royalty / Ideology / Biotech / Anomaly / Odyssey 发现 Def XML 文件，并把每个定义的来源包和本地文件路径传入 `SourceDef`；扫描同时读取本机 `Assembly-CSharp.dll` 的 ECMA-335 元数据。当前 `NativeFieldCatalog.Evidence` 聚合键仍是 Def 类型、路径、包和显式 Class 上下文，**没有保留逐条来源文件相对路径，也没有在字段证据行中记录源文件 SHA-256**。因此不能从现有聚合行重建证据规范要求的逐文件 occurrence。
- `GameAssemblyFieldCatalog` 已用 `PEReader` / `MetadataReader` 读取公开实例字段、有限的嵌套对象及枚举候选，不加载或执行游戏程序集。它目前只枚举有限的 Def 根类型，嵌套展开仅允许明确的 `race` 与 `graphicData` 分支，且有深度和数量上限；这是一份受限 CLR 候选目录，不是 XML loader schema，也不覆盖所有 Def、属性、集合、泛型、多态或私有成员。
- `GameLoadEvidence` 已有 Player.log 脱敏摘要、工程 XML 指纹、人工验收清单和导出目录 XML 对照能力。日志扫描只保留行号、类别和匹配 DefName，不保留原始日志/路径；安静日志不证明加载成功。工程指纹表示当前编辑器 XML 快照，**不证明游戏实际运行的是该快照**。人工勾选也必须继续标记为用户确认，不应自动升级为机器验证。
- 已存在的 `GameExportDiskRoundtripTests` 覆盖多文件导出后重导入的 XML 对照、未知节点/注释/ParentName/MayRequire/Class 保留，以及导出后文件发生变化时的差异发现。这是合成工程往返证据，不是每个原版字段的逐项可写入证明，也不覆盖真实游戏加载。
- `GameAssemblyFieldCatalogTests` 与 `GameLoadEvidenceTests` 当前使用测试程序集和合成日志；它们验证元数据读取器及日志分析器行为，不构成官方 RimWorld DLL / Player.log 的实测结果。

### 当前统计口径修正

| 维度 | 当前可报告 | 当前不可报告 |
| --- | --- | --- |
| DLC 包 | 扫描时目录存在性、含 defName 定义数 | DLC 是否在游戏中启用、实际加载顺序 |
| XML 字段 | 非空文本叶节点的聚合路径、样本出现计数 | 全部合法字段总数、属性/空容器/补丁最终结果 |
| XML 来源 | 扫描内部可定位原始文件 | 证据行级 source-relative-path 与 source SHA-256 |
| DLL | 有限 Def 根类型的公开 CLR 字段候选 | XML 序列化可写性、完整继承/多态/集合 schema |
| 往返 | 合成工程文件级导出/重导入一致性 | 每个原版字段与每个 DLC 的逐字段往返覆盖 |
| 游戏加载 | 用户提供日志的可疑错误线索、人工清单 | 自动证明某个工程快照已在目标 DLC 组合加载成功 |

### 下一项具体实现（延续 MW-01 / MW-04）

1. 给 `SourceDef` 增加包内相对源文件路径和源文件 SHA-256（同一 XML 文件只计算一次）；绝不把本机绝对路径写入导出报告。
2. 将 `NativeFieldCatalog.Evidence` 的聚合键扩展为 Def 类型、字段路径、包、相对源文件、显式 Class 上下文，并保留逐文件出现次数；不要把跨文件次数压缩后伪装成可追溯 occurrence。
3. JSON / CSV 增加版本来源、source-relative-path、source_sha256 字段；未知游戏构建号必须留空/unknown，不能从文件夹名称猜测。
4. 为字段证据报告增加专项测试：路径脱敏、源文件哈希稳定性、同一路径跨文件分组、相同文件多个 Def 的计数、CSV RFC 4180 CRLF/引号/逗号/CR/LF、JSON schema 与排序、非游戏目录拒绝。
5. 只有完成特定字段的官方样本定位、选中节点编辑、导出重载及未知节点/继承/条件属性保留测试后，才把该字段从 `sample_only` 提升为 `confirmed_xml_writable`；游戏加载仍独立记录。

本次复核没有取得用户本机 RimWorld 1.7 安装扫描结果、官方 DLC 字段逐项加载结果或可验证的实际游戏运行日志，因此**没有新增已确认可写入 XML 的字段，覆盖率仍未知**。


## 2026-12-07 增量：逐文件 XML 来源身份（MW-01）

- `VanillaMechanoidLibrary.SourceDef`NaN`NativeFieldCatalog.Evidence` 的聚合键现在包含来源相对路径与 SHA-256。相同 Def 类型/字段路径/包/Class 若来自不同 XML 文件，不再被合并成无法追溯的一条记录。
- JSON 与 CSV 样本报告新增 `SourceRelativePath` / `SourceSha256`（CSV 列为 `source_relative_path` / `source_sha256`），仍明确标注为“仅在样本出现”；此项没有提升任何字段的证据等级。
- 新增 `NativeFieldCatalogTests.EvidenceKeepsSeparateSourceFilesAndHashesForSameField`：用同包、同路径、不同源文件及不同哈希验证逐文件隔离。该测试是合成数据测试，不是实际 RimWorld 安装扫描。
- 真实 Core / DLC 的游戏构建版本目前尚未从可靠的安装元数据读取，不能将扫描时间或 DLL 版本猜作游戏 Build；该字段仍未纳入本轮导出。
- 下一步：为扫描结果增加可验证的游戏版本来源；补充 JSON/CSV 序列化回归、源文件变化后哈希变化测试，并将 XML 往返与游戏加载结果分别绑定到具体证据记录。真实全字段覆盖率仍未知。

- 新增 `FieldCoverageReportTests.ScanAndEvidenceExportsRetainPackageRelativePathAndExactFileHash`：构造临时 `Data/Core/Defs` 安装树，实际走 `DefCatalog.ScanFullAsync`，核对文件字节 SHA-256、包内相对路径及 JSON/CSV 导出字段；仍是合成安装目录测试，不代表官方游戏内容验证。


## 2026-12-08 CI correction: exclude Def identity from field evidence

- Run #405 for commit `2d05397` built successfully but its test stage failed: the scanner-to-export fixture expected one sample row and received both `defName` and `statBases/MoveSpeed`.
- `defName` identifies a Def; it is not a configurable field. The native field scanner now excludes it from observed field paths and evidence rows.
- Source XML is now read into one byte snapshot; SHA-256 and XML parsing both use those same bytes. This prevents a concurrent file change from making the recorded provenance disagree with parsed content.
- These are scanner correctness/provenance improvements. They do not add any RimWorld field to the confirmed-writable category. The synthetic fixture uses an `MP_` DefName and is not official game evidence.
- Run #405: Release build succeeded; tests failed 1 / 173, with 172 passed. Desktop publish and UI smoke were skipped after the test failure. The corrective commit requires a fresh successful push CI before acceptance.


## 2026-12-09 验收：来源快照修复通过 Windows CI

- 对修复提交 `7116a154845078ddcb91d39ce8a4c16b418c3bf1` 查询 push 工作流，Run [#406](https://github.com/NineteenReincarnation/MechWright/actions/runs/48127785452) 已完成且结论为 **success**。
- build job 的 Restore、Release Build、Tests、Windows desktop publish、Windows UI workflow smoke、app bundle verification 与自动同步发布程序步骤全部成功；job 共 10 个主要步骤成功完成。
- 该 CI 验证了 `defName` 不再污染字段证据，以及源 XML 哈希与解析使用同一字节快照的修复。它仍使用合成安装目录/测试程序集，不是官方 RimWorld Core 或 DLC 扫描。
- 工作流随后生成 `aca9b61ecc219cf6049a2c0dcd107c8eba0af1de`（`build: sync compiled MechWright app [skip ci]`），仅为自动同步构建产物；源码修复仍对应 `7116a15`。
- 本轮没有新增字段进入“已确认可写入 XML”；没有取得实际游戏 Build、全 DLC XML / DLL 扫描或游戏加载凭证。真实覆盖率仍未知。

### 下一项实现优先级（延续 MW-01）

1. 为 DLL 候选记录 Assembly-CSharp.dll 的可审计身份（至少 MVID 与文件 SHA-256），并明确这只是程序集身份，不冒充 RimWorld 游戏 Build。
2. 在获得可靠版本来源前，`game_build` 保持 unknown；不从目录名、应用版本或时间戳推断。
3. 增加字段报告 CSV / JSON 的序列化专项测试，并将 CLR declaring type 与候选字段逐行关联。
4. 再将 XML roundtrip 和 game-load 状态分别关联到证据行；两者均不得由 CI 成功自动推导。


## 2026-12-10 增量：DLL 元数据制品身份（MW-01）

- `GameAssemblyFieldCatalog` 现在在读取 PE 元数据时同时记录 `AssemblyIdentity`：文件名、程序集元数据名称与版本、Module MVID、文件 SHA-256。
- 元数据解析与 SHA-256 使用同一份内存字节快照，避免文件在两次读取之间变化造成身份与候选目录不一致。
- 新增测试断言：程序集身份字段与测试程序集自身元数据及独立 SHA-256 一致；模拟安装扫描返回的身份哈希与复制到 Managed 目录的 Assembly-CSharp.dll 字节一致。
- 这些值只标识被检查的程序集制品。AssemblyVersion/MVID/SHA-256 **均不等同于 RimWorld 游戏 Build**，也不证明该 DLL 对应当前运行游戏或 XML loader 接受某个字段。
- 本轮代码已推送 main；CI 尚待本次提交触发并完成。未取得真实官方 Assembly-CSharp.dll，测试使用项目测试程序集；因此没有新增官方 DLL 候选，也没有字段晋级。
- 下一步：把 AssemblyIdentity 加入确定性 JSON/CSV 报告，并为损坏 PE、重复读取确定性、DLL 内容变化身份变化补充测试；随后才考虑逐字段绑定 XML 样本与 CLR declaring type。


## 2026-12-11 增量：程序集制品身份进入证据导出

- Markdown 清单新增独立的“程序集制品身份”区块；JSON 增加 `AssemblyIdentity` 与明确为 null 的 `GameBuild`；CSV 增加 Assembly 文件名、CLR 名称、AssemblyVersion、MVID、SHA-256 五列。
- 当扫描没有成功读取 Assembly-CSharp.dll 时，身份字段留空或 null，不以应用版本、文件名或 AssemblyVersion 猜测 RimWorld Build。
- 本机 XML 样本仍标记“仅在样本出现”；程序集候选仍标记“仅在 DLL 中观察到”。加入身份字段不改变证据等级。
- 新增合成安装测试断言导出身份与扫描所得 PE 身份一致。尚未取得官方 RimWorld 1.7 安装样本；真实 Build、XML loader 行为和游戏加载仍未验证。

## 2026-12-13 增量：CLR 继承成员不再按路径吞并

- `GameAssemblyFieldCatalog.Field` 增加 `IsInherited`；字段候选保留 `DeclaringType`，并明确标识相对 Def 根 CLR 类型是直接声明还是从基类继承。
- 元数据遍历的去重键由 XML 路径改为 `(DeclaringType, Path)`。同一继承链上隐藏/同名字段不再因路径相同而静默丢失；输出按路径、声明类型稳定排序。
- Markdown 候选表新增 `DeclaringType` 与声明关系列；机器可读 JSON 增加独立 `DllCandidates` 数组。DLL 候选仍与 XML 样本 `Rows` 分离，状态固定为“仅在 DLL 中观察到”，即使路径碰巧匹配也不晋级。
- 合成测试模型增加与基类同名的隐藏字段，断言根类与基类两条声明都存在且继承标记正确。该测试使用测试程序集，不代表官方 RimWorld DLL。
- 上一提交 `a3d661d38f7bfca063d698a3c7a3aa80c5abb982` 的 Run [#419](https://github.com/NineteenReincarnation/MechWright/actions/runs/49011169070) 已完成，Restore、Build、Tests、Windows Publish、UI Smoke、Bundle Verification 与 app sync 全部成功。
- 本增量尚未完成新提交 CI；本轮无官方游戏字段晋级，游戏 Build、完整 CLR 泛型/嵌套类型、XML loader 对应关系和实际游戏加载仍未验证。


## 2026-12-16 增量：嵌套 CLR 继承验收与目录边界复核

- 上一轮 `GameAssemblyFieldCatalog` 的嵌套继承修正已由 push Run [#426](https://github.com/NineteenReincarnation/MechWright/actions/runs/49608493586) 验收：Windows Restore、Release Build、Tests、Desktop Publish、UI Smoke、Bundle Verification 与 app sync 均成功。
- 当前元数据目录只枚举**公开实例字段**；静态、字面量、特殊名称及非公开字段被过滤。它没有枚举 CLR PropertyDefinition，因此 getter/setter 属性不在候选目录中。不得把“未出现”解释为 XML 不支持。
- 当前字段分类仅接受布尔、数值、整数、字符串和可解析枚举。未知对象、集合、数组和多态引用不会被展开成猜测路径；例如 `RaceProperties.tools` 不进入简单字段目录。这是保守过滤，不是这些 XML 结构不合法的结论。
- `MetadataTypeNames.GetArrayType` 当前将数组签名格式化为 `T[]`，未保留 `ArrayShape.Rank`；SZArray 与一般数组也采用相同显示形式。由于数组当前不通过简单标量分类，这不会生成数组编辑项，但意味着签名展示器尚不能作为完整 CLR 签名审计依据。
- 泛型实例签名会格式化类型参数，但当前目录没有递归解释集合元素类型、泛型约束或多态成员。`Class` 到 CLR 类型的对应仍需在实际安装样本与 loader 行为下单独验证。
- 本轮仅更新审计记录，没有增加字段支持声明，也没有获得官方 RimWorld 1.7 安装数据。字段总量和覆盖率继续标为未知。

### 下一步（按证据缺口排序）

1. 增加独立的 CLR 成员目录记录：Field 与 Property 分开，Property 同时记录 getter/setter 可见性；两者初始状态均为 `dll_only`。
2. 修正签名格式保留数组秩，并为 SZArray、多维数组、泛型实例、嵌套类型建立纯元数据测试。
3. 为数组/集合/对象候选只记录元素或成员类型，不自动生成 XML 编辑路径；等到 XML 样本与 Class 上下文吻合后再提供专用控件。
4. 使用用户合法安装的 Core 与各 DLC 扫描，按 Package / DefType / XML Path / ClassContext 输出独立观察统计；不能把当前仓库合成测试当作官方数据。


## 2026-12-22 increment: CLR property metadata and array signature fidelity

- Added a separate CLR Property inventory. It records declaring type, inherited status, getter/setter existence, and each accessor's public-instance visibility. This is DLL metadata only; it is not merged into XML sample rows or ordinary scalar Inspector candidates.
- Added exact array-shape formatting: SZArray `T[]`, non-vector rank-one `T[*]`, rank-two `T[,]`, rank-three `T[,,]`. General MDArray formatting now retains `ArrayShape.Rank`.
- Synthetic tests cover public get/set, getter-only, private setter, inherited property, array ranks 1–3 and invalid shape arguments. These tests do not inspect official RimWorld binaries.
- No new `confirmed_xml_writable` field. Official Core/DLC installation evidence and game-load verification remain unavailable; full coverage remains unknown.

## 2026-12-23 increment: CLR Property candidates in evidence reports

- Markdown now reports CLR Property candidates separately from XML sample paths and CLR Field candidates. The table includes decoded property type, declaring type, inherited status, and Getter/Setter existence plus public-instance visibility.
- JSON now emits a separate `DllPropertyCandidates` array. It does not merge properties into `Rows` or `DllCandidates`; each property remains `仅在 DLL 中观察到`.
- Per-Def-type statistics now show XML observed paths, CLR Field candidates, and CLR Property candidates as three separate counts.
- Added a synthetic report test asserting that a public get/set property appears in `DllPropertyCandidates`, does not appear in `DllCandidates`, and is visible in Markdown. The test uses the test assembly copied into a synthetic installation layout; it is not official game evidence.
- The source commit `bb48a16` passed push workflow Run [#433](https://github.com/NineteenReincarnation/MechWright/actions/runs/51136936683). The report/test additions in this increment require their own CI run.
- No field was promoted to `confirmed_xml_writable`. No official RimWorld 1.7 Core/DLC scan or loader-backed Property write test was available. Full coverage remains unknown.


## 2026-12-24 增量：嵌套 CLR Property 证据

- CLR Property 扫描现在沿明确允许的 ThingDef.race / ThingDef.graphicData 对象分支递归，并同时识别这些分支由 Field 引用的嵌套类型；递归深度与数量上限沿用 Field 目录的保守边界。
- 嵌套 Property 的路径带父路径前缀，DeclaringType 保留实际声明类型；IsInherited 按当前扫描分支的 CLR 类型根计算（例如 race 分支相对 RaceProperties，而非 ThingDef），同名成员按声明类型保留。
- 对任意 List、Dictionary、comps 或未知对象类型不进行递归展开，避免将 DLL 元数据误作 XML schema。
- 合成测试覆盖 race/NestedValue 及嵌套基类属性 race/InheritedNestedValue。该测试只证明 PE 元数据扫描，不证明官方 RimWorld DLL、XML Loader 可写或游戏加载成功。
- 本轮新增已确认可写入 XML 字段：0；官方 Core + DLC 实测覆盖率仍未知。


## 2026-12-25 增量：自定义 StatModifier XML 映射字段保护

- 对照 RimWorld Wiki 的 Def 类与 XML 序列化说明，确认 `StatModifier` 的 `statOffsets` 样本采用自定义加载：子节点名（例如 `Beauty`）作为 `StatDef` 交叉引用键，节点文本作为数值。该路径不是普通 CLR 属性/字段名映射。
- `NativeFieldCatalog` 仍可把 `statOffsets/Beauty` 保留为“仅在样本出现”的观察路径，但现在禁止通过普通标量插入入口创建/修改该路径；避免把自定义映射键误当作可任意新增的 XML 成员。
- 新增合成测试：观察 `statOffsets/Beauty`、确认 `CanInsert=false)，并将候选人为构造成 `CanInsert=true) 后验证 Apply 的第二道路径保护仍拒绝修改且文档不变。测试 DefName 使用 `MP_` 前缀。
- 这项保护只覆盖已查证的 `statOffsets` 特殊映射。其他潜在 `LoadDataFromXmlCustom` 类型必须逐项从 DLL/官方样本确认，不据此推断所有字典或自定义集合。
- 证据等级：该路径为公开原版 XML 结构说明中的样本/序列化行为证据；本轮没有官方安装 XML、Assembly-CSharp.dll 或游戏加载运行环境。没有新增“已确认可写入 XML”字段。
- 下一步：为已确认的自定义映射类型建立专门元数据记录（容器类型、键类型、值类型、解析入口、交叉引用目标），再逐项审计 `statFactors`、`statBases` 及其他类似路径；未确认前保持普通标量插入关闭。

## 2026-12-26 增量：泛型集合元数据缺口与外部证据边界

- 复核当前 GameAssemblyFieldCatalog：泛型实例签名已格式化为 CLR 类型字符串，但尚无独立的 List<T>/Dictionary<TKey,TValue> 集合成员目录，也未记录元素/键/值类型、所属 Field/Property 和声明来源。不得把字符串签名格式化误报为集合 schema 支持。
- NativeListEditor 已具备直接列表项增删、复制、移动、替换、选中成员叶字段编辑、Class 编辑及可撤销变更；后续应扩展现有编辑器，不恢复多步骤向导。
- 本轮公开资料补充：RimWorld Wiki 的 XML/CLR 指南说明 LoadDataFromXmlCustom 是独立的自定义解析路径；XML Def 指南说明普通节点与对象成员/Def 引用关系。第三方 1.7.4981 rev136 参考及公开日志中的 Core/DLC 路径仅作外部样本线索，不并入本机官方扫描统计。
- Run #445（提交 9d09b9f）已完成 success：https://github.com/NineteenReincarnation/MechWright/actions/runs/51827559172。它验证 statOffsets 插入保护和合成测试，不是官方游戏加载测试。
- 下一步：增加独立 CollectionMember 目录，首批精确识别 List<T> 与 Dictionary<TKey,TValue>；记录 Field/Property 来源、DeclaringType、继承状态、泛型定义及类型参数。不得由集合元数据自动生成 XML 路径或标记为可写。
- 本轮新增 confirmed_xml_writable 字段：0；官方 Core + 全 DLC 安装扫描和游戏加载验证仍缺失；覆盖率未知。详见 FIELD-METADATA-AUDIT-2026-12-26.md。

## 2026-12-27 CLR collection-member inventory (DLL-only)

- `GameAssemblyFieldCatalog` now exposes a separate `CollectionMember` inventory for exact generic definitions `System.Collections.Generic.List<T>` and `System.Collections.Generic.Dictionary<TKey,TValue>`.
- Each record preserves Def root type, member path, Field/Property origin, generic definition, arity, element or key/value type signatures, CLR declaring type, and inherited status. Collection candidates are separate from scalar Field and Property inventories.
- Recognition is deliberately exact and bounded. Other generic definitions remain opaque; the inventory does not create XML paths, infer `li` structure, generate list templates, or change Inspector insertion permissions.
- Synthetic metadata tests cover `List<string>`, `List<FixturePayload>`, inherited `List<int>`, and `Dictionary<string,float>` on a Property. The fixture Def names remain `MP_`-prefixed where XML Defs are created.
- Evidence status: **仅在 DLL 中观察到** for the metadata candidates in a target assembly scan. Synthetic test assembly observations are implementation tests only, not official RimWorld evidence. No field is promoted to confirmed XML-writable.
- No official Core/DLC installation or in-game load test was available in this run. Total field coverage remains unknown.


## Custom XML Loader metadata (2026-12-29)

| Capability | Status | Evidence boundary |
| --- | --- | --- |
| Exact void LoadDataFromXmlCustom(XmlNode) signature discovery | Implemented | DLL-only method metadata |
| Declaring CLR type and visibility/static flags | Implemented | DLL-only method metadata |
| JSON DllCustomXmlLoaders export | Implemented | Separate from XML sample rows |
| Markdown custom-loader section | Implemented | Signature only |
| Method body / parser behavior | Unverified | Not executed or decompiled |
| Loader signature ↔ XML path / Class association | Unverified | Requires actual XML context and runtime evidence |
| XML writeability / roundtrip / game load | Unverified | No official install scan or game-loader test |

The exact signature inventory is not a custom XML schema. Do not infer that every class with the method is used by a unit-related Def, or that its method is invoked for a particular XML node. No confirmed-XML-writable field was added.

## 2026-12-30 增量：CustomXmlLoader 签名筛选修正

- 复核 Run #467 后发现 PE 签名格式化器遗漏 `PrimitiveTypeCode.Void → System.Void` 映射，导致有效的 `void LoadDataFromXmlCustom(XmlNode)` 方法被错误过滤。
- 已补充 Void 原始类型映射；此修正影响 DLL-only 方法发现，不改变 XML 字段插入权限。
- 验收状态：Run #467 的 Restore / Build 成功，但 Tests 为 177 passed、2 failed；修正后的提交需要新的 CI 结果。不得将 Run #467 记为通过。
- 本轮新增已确认可写入 XML 字段：0；官方 Core + 全 DLC 扫描数量及覆盖率仍未知。

## 2026-12-31 增量：显式 XML Class 与 Loader 声明类型的精确关联

- 字段证据报告新增 LoaderClassContextMatches，只将 NativeFieldCatalog.EvidenceRows 中显式记录的 Class 值与 DLL 中 LoadDataFromXmlCustom(XmlNode) 的 DeclaringType 做 Ordinal 完全相等匹配。
- 匹配结果保留 Def 类型、XML 路径、包、原始 Class 上下文、来源相对路径和源文件 SHA-256；未匹配项仍保留为空，不按短类名、继承关系或程序集搜索路径猜测。
- 报告同时保留两条独立证据：XML 上下文为“仅在样本出现”，匹配的 Loader 签名仍为“仅在 DLL 中观察到”。新增字段 GameLoadVerified=false 明确禁止把名称相等升级为游戏加载证据。
- 新增合成测试：显式 Class 与合成程序集中的 FixturePayload Loader 完全匹配，并断言两种证据等级不合并。该测试不是官方 RimWorld DLL 或真实游戏 Loader 验证。
- 本轮没有新增“已确认可写入 XML”字段；没有官方 Core/DLC 安装样本，覆盖率仍未知。

## 2027-01-01 增量：CLR 类型继承与接口目录

- 新增只读 `GameAssemblyTypeCatalog`，使用 `PEReader` / `System.Reflection.Metadata` 读取单个程序集的类型定义，不加载或执行游戏程序集。
- 每个类型记录完整名称、BaseType、接口实现、嵌套声明类型、泛型参数数量、可见性、抽象/密封/接口标志；另提供精确名称查询与直接派生类型查询。
- 该目录仅说明**所选 PE 文件中的 CLR 类型形状**。BaseType / interface 解析到外部程序集时保留其元数据名称；它不证明当前游戏加载环境中类型可解析、不证明 XML `Class` 对某个成员合法，也不证明 RimWorld 会实例化或反序列化该类型。
- 新增合成程序集测试，覆盖抽象基类、密封派生类、接口实现和直接派生查询。测试程序集不是官方 Assembly-CSharp.dll。
- 本轮没有本机官方 Core / DLC XML 与 Assembly-CSharp.dll 扫描结果；没有新增 `confirmed_xml_writable` 字段，覆盖率仍未知。

### 下一步

1. 将类型目录与 XML `Class` 关联时，增加目标成员声明类型的可赋值性检查；跨程序集父类/接口无法解析时必须标为 unknown。
2. 扩展为完整 BaseType 链与接口闭包，明确区分直接派生和间接派生。
3. 仅将类型关联结果作为编辑器候选筛选，不自动改写 `Class` 或创建字段。