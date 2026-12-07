from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

out = r'D:\mianshi\六次方跑酷游戏策划案.docx'
doc = Document()
sec = doc.sections[0]
sec.top_margin = Inches(0.65); sec.bottom_margin = Inches(0.65)
sec.left_margin = Inches(0.8); sec.right_margin = Inches(0.8)
styles = doc.styles
styles['Normal'].font.name = 'Microsoft YaHei'; styles['Normal']._element.rPr.rFonts.set(qn('w:eastAsia'), 'Microsoft YaHei'); styles['Normal'].font.size = Pt(10.5)
for name in ['Heading 1','Heading 2']:
    styles[name].font.name='Microsoft YaHei'; styles[name]._element.rPr.rFonts.set(qn('w:eastAsia'),'Microsoft YaHei')
styles['Heading 1'].font.size=Pt(16); styles['Heading 1'].font.color.rgb=RGBColor(31,78,121)
styles['Heading 2'].font.size=Pt(12.5); styles['Heading 2'].font.color.rgb=RGBColor(47,84,150)

def shade(cell, fill):
    tcPr = cell._tc.get_or_add_tcPr(); shd = OxmlElement('w:shd'); shd.set(qn('w:fill'), fill); tcPr.append(shd)
def set_cell_text(cell, text, bold=False):
    cell.text=''; p=cell.paragraphs[0]; r=p.add_run(str(text)); r.bold=bold; r.font.name='Microsoft YaHei'; r._element.rPr.rFonts.set(qn('w:eastAsia'),'Microsoft YaHei'); r.font.size=Pt(9.5)

def table(headers, rows, widths=None):
    t=doc.add_table(rows=1, cols=len(headers)); t.alignment=WD_TABLE_ALIGNMENT.CENTER; t.style='Table Grid'
    for i,h in enumerate(headers): set_cell_text(t.rows[0].cells[i],h,True); shade(t.rows[0].cells[i],'D9EAF7')
    for row in rows:
        cells=t.add_row().cells
        for i,v in enumerate(row): set_cell_text(cells[i],v)
    for row in t.rows:
        for c in row.cells: c.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
    doc.add_paragraph()
    return t

p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('《六次方》3D跑酷游戏策划案'); r.bold=True; r.font.size=Pt(24); r.font.color.rgb=RGBColor(31,78,121); r.font.name='Microsoft YaHei'; r._element.rPr.rFonts.set(qn('w:eastAsia'),'Microsoft YaHei')
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('基于测试题要求与参考视频的功能及体验设计'); r.font.size=Pt(11); r.font.color.rgb=RGBColor(89,89,89)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER; p.add_run('版本：V1.0　　项目类型：Unity 3D 单机跑酷　　目标平台：PC').font.size=Pt(10)

doc.add_heading('一、项目概述',1)
doc.add_paragraph('《六次方》是一款以“奔跑、跳跃、变色、匹配”为核心的轻量级 3D 跑酷游戏。玩家操控角色沿由多个不连续长条组成的空中跑道自动前进，通过普通跳跃和长距离跳跃跨越缺口，并在落地前切换为与当前跑道一致的颜色。角色掉入缺口、颜色不匹配或触发死亡条件时本局失败；安全抵达终点后进入下一关。')
doc.add_paragraph('参考视频呈现了横向纵深的连续跑酷体验：角色持续向前移动，跑道分段排列，玩家需要根据前方平台间距和平台颜色进行即时决策。整体节奏短、反馈直接，适合以 1～2 分钟为一轮的练习型游戏。')

doc.add_heading('二、设计目标',1)
for x in ['用最少的操作完成“跑到终点”的目标，降低上手门槛。','通过缺口距离、平台颜色和速度变化制造连续决策。','用清晰的动画、音效、粒子和 UI 反馈让玩家立即理解成功与失败。','以两个可循环关卡完成测试题要求，同时为二段跳、连跳特效等加分功能预留接口。']:
    doc.add_paragraph(x, style='List Bullet')

doc.add_heading('三、核心玩法',1)
doc.add_heading('3.1 游戏循环',2)
for x in ['进入关卡：显示关卡编号、计时器和暂停按钮。','自动跑动：角色持续向跑道终点移动，玩家主要负责跳跃与变色。','跨越平台：观察前方长条的位置、间距和颜色，选择普通跳或长跳。','颜色匹配：角色在空中或落地前切换为目标颜色；颜色不一致时判定死亡。','结算与循环：抵达终点显示通关面板，第一关成功进入第二关，第二关成功返回第一关。']:
    doc.add_paragraph(x, style='List Number')
doc.add_heading('3.2 操作方案',2)
table(['操作','默认按键/输入','行为','反馈'],[
    ['移动/跑步','自动执行','角色持续向前跑，不设置常规后退','run 动画、脚步声'],
    ['普通跳跃','Space / 鼠标左键','短距离起跳，适合小缺口','jump_start → jump_holding → 落地'],
    ['长距离跳跃','按住 Space / 鼠标左键','蓄力或延长滞空时间，适合大缺口','蓄力提示、较长跳跃轨迹'],
    ['变色','数字键 1/2/3 或鼠标右键循环','切换角色颜色，与当前跑道匹配','change_color 动画、颜色闪烁'],
    ['暂停','Esc / UI 暂停按钮','暂停游戏时间和角色运动','暂停面板、继续/重开/返回']])

doc.add_heading('四、关卡设计',1)
doc.add_paragraph('每关至少放置 4 个不连续长条。建议以 6～8 个平台形成完整路线，平台间距、颜色和跳跃需求逐步增加。')
table(['关卡','定位','平台与颜色','难度节奏','通关条件'],[
 ['第一关：起跑线','教学关','6 个平台；颜色以单色为主，设置 1 次变色','缺口较小，教学普通跳与变色','抵达终点且未掉落/误色'],
 ['第二关：交替区','挑战关','8 个平台；至少 3 次颜色切换，含 1 个长缺口','间距更大，普通跳与长跳交替','抵达终点且完成颜色匹配'],
 ['循环模式','耐玩模式','通关后重新进入另一关，可记录最快时间','每轮可轻微提高速度或随机平台颜色','持续挑战个人最快时间']])
doc.add_heading('4.1 平台规则',2)
for x in ['平台为悬空的长条几何体，平台之间必须存在可见缝隙。','角色与平台颜色不一致时，接触平台即触发失败；颜色一致才允许安全落地。','平台颜色建议使用高对比色：蓝、黄、红、绿。背景、平台和角色颜色要保持可辨识。','终点平台设置明显的终点标识、光柱或门框，避免玩家无法判断何时完成关卡。']:
    doc.add_paragraph(x, style='List Bullet')

doc.add_heading('五、角色与动画',1)
doc.add_paragraph('角色使用素材包中的玩家模型及动画，状态机至少包含以下状态：')
table(['状态/动画','触发条件','表现与切换'],[
 ['Run','地面持续移动','默认状态；落地后返回 Run'],
 ['Jump_Start','跳跃输入触发','播放起跳动作，施加向上速度'],
 ['Jump_Holding','角色处于空中','保持空中姿态；接近落地时切换落地/Run'],
 ['Change_Color','变色输入触发','短暂播放变色动作，更新角色材质颜色'],
 ['Death','掉落或颜色错误','停止移动，播放死亡表现并进入失败面板']])

doc.add_heading('六、UI/UX 设计',1)
doc.add_paragraph('使用 UGUI 或 FairyGUI 实现。界面保持简洁，重点突出“当前状态、剩余时间和下一步操作”。')
table(['界面','内容','交互'],[
 ['游戏 HUD','关卡编号、游戏时间、当前颜色、暂停按钮','暂停按钮打开暂停面板'],
 ['暂停面板','继续游戏、重新开始、返回主菜单','暂停时停止 Time.timeScale 相关逻辑'],
 ['失败面板','失败原因、用时、重新开始、返回主菜单','显示“掉入缺口”或“颜色不匹配”'],
 ['通关面板','通关用时、最佳用时、下一关按钮','第一关进入第二关，第二关返回第一关'],
 ['主菜单','开始游戏、操作说明、退出/返回','点击开始进入第一关']])

doc.add_heading('七、视听与场景表现',1)
for x in ['背景音乐：选择节奏明快、循环自然的音乐；暂停时暂停或降低音量。','音效：起跳、落地、变色、正确落地、掉落失败、通关分别设置短促音效。','天空盒：使用素材包 Skybox，形成开阔空间和明确的远景层次。','底部镜面效果：使用 Shader 实现跑道下方的镜面/反射区域，可不加入景深；反射强度应适中，不能影响平台轮廓。','特效：变色时可加入环形光效，通关时加入终点光柱和粒子；这些属于表现加分项，不应影响基本玩法判定。']:
    doc.add_paragraph(x, style='List Bullet')

doc.add_heading('八、技术实现建议',1)
table(['模块','实现建议','关键点'],[
 ['角色控制','CharacterController 或 Rigidbody + 自定义移动器','自动前进、重力、跳跃、长跳、落地检测'],
 ['颜色系统','PlayerColor 与 PlatformColor 枚举/材质数据','碰撞或落地时比较颜色，统一由 GameManager 判定'],
 ['关卡系统','LevelManager + 场景或预制体加载','通关后加载另一关，支持循环与重开'],
 ['游戏状态','GameManager 状态机','Playing、Paused、Success、Failed 四种主状态'],
 ['计时系统','Time.deltaTime 累加或 Stopwatch 逻辑','暂停不计时，结算时锁定最终成绩'],
 ['UI系统','Canvas + Button + Text/TMP','UI 只接收事件，不直接控制角色逻辑'],
 ['音频','AudioManager 单例','BGM、SFX 分组，场景切换不中断或平滑切换']])

doc.add_heading('九、失败、成功与边界规则',1)
for x in ['角色 Y 坐标低于安全高度时，判定为掉落失败。','角色落在平台上且角色颜色 != 平台颜色时，立即判定颜色失败。','成功触发后锁定角色输入，播放通关表现，再显示通关面板。','失败触发后锁定重复判定，停止角色控制，延迟显示失败面板。','暂停状态下禁止触发通关、失败和计时递增。','若长跳按键持续时间达到上限，应限制最大跳跃力，避免越过关卡边界。']:
    doc.add_paragraph(x, style='List Bullet')

doc.add_heading('十、开发排期与验收标准',1)
table(['阶段','工作内容','验收结果'],[
 ['第 1 天','导入素材、搭建场景、角色自动跑动','角色可稳定前进，镜头跟随正常'],
 ['第 2 天','实现普通跳、长跳、落地和掉落判定','至少能完成一组断裂平台路线'],
 ['第 3 天','实现颜色切换和颜色匹配失败','不同颜色平台的判定准确'],
 ['第 4 天','完成两关、终点和关卡循环','第一关→第二关→第一关可循环'],
 ['第 5 天','UGUI、音乐、天空盒、镜面 Shader','暂停、计时、结算和视听效果完整'],
 ['第 6 天','测试、调参、打包','连续运行无阻断性 bug，操作说明与实际一致']])

doc.add_heading('十一、最终验收清单',1)
for x in ['[ ] Unity 工程可正常打开并运行。','[ ] 每关至少 4 个不连续长条，存在可见缺口。','[ ] 角色可普通跳跃、长距离跳跃、变色。','[ ] 掉落、颜色不匹配均能失败并显示原因。','[ ] 跑到终点后结束当前关卡。','[ ] 第一关成功进入第二关，第二关成功进入第一关。','[ ] UGUI/FairyGUI 完成暂停和游戏时间显示。','[ ] run、jump_start、jump_holding、change_color 动画均被使用。','[ ] 背景音乐、天空盒和底部镜面效果已加入。','[ ] 暂停时角色、计时器和判定逻辑均正确暂停。']:
    doc.add_paragraph(x, style='List Bullet')

doc.add_heading('十二、加分扩展',1)
for x in ['二段跳：第一次跳跃后再次输入可进行一次补跳，但每次起跳消耗有限次数。','连跳奖励：连续正确落地可增加分数倍率或短暂提升速度。','动态难度：循环关卡后逐步提高跑速，增加平台间距或颜色切换频率。','最佳成绩：保存每关最快时间，并在通关面板展示。','引导与可访问性：增加颜色图案标识，避免仅依赖颜色区分；提供音量设置。']:
    doc.add_paragraph(x, style='List Bullet')

doc.add_paragraph('说明：本策划案以《六次方U3D游戏开发测试题》中的功能约束为硬性验收标准，并结合参考视频所体现的短流程、连续前进和即时反馈体验进行落地设计。具体数值（速度、跳跃力、平台间距）应在 Unity 内通过试玩逐步调参。')
doc.save(out)
print(out)
