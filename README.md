# MovingCars

一款 2D 益智停车解谜游戏。玩家需要将车辆拖入停车位，让排队的行人颜色与车辆匹配后上车，清空所有车辆和行人即可过关。

## 游戏玩法

1. 从下方车辆区域将车辆拖入上方停车位
2. 排队行人到达队首后自动匹配颜色相同的车辆上车
3. 车辆满载后自动离场
4. 清空所有车辆和行人即为胜利
5. 车位全满且无法匹配队首行人时判定失败

## 车辆类型

| 类型 | 载客量 |
|------|--------|
| Sedan | 6 人 |
| Minivan | 4 人 |
| Bus | 10 人 |

## 项目结构

```
Assets/Scripts/
├── Core/
│   ├── GameConfig.cs      # 游戏配置（车辆容量等）
│   ├── GameEnums.cs        # 枚举定义（颜色、车辆类型、状态）
│   └── ExitZone.cs         # 出口区域（车辆离开自动停车）
├── Car/
│   └── Car.cs              # 车辆逻辑（颜色、容量、上车、离场）
├── Role/
│   ├── Role.cs             # 行人逻辑（颜色、移动、上车动画）
│   └── RoleQueue.cs        # 排队系统（折线路径、槽位计算、出队）
├── Parking/
│   └── ParkingSpot.cs      # 停车位（停入、释放、锁定状态）
├── Manager/
│   └── GameManager.cs      # 全局管理（关卡、输入、拖拽、碰撞检测、胜负判定）
└── UI/
    └── UIManager.cs        # 界面管理（成功/失败面板、关卡切换）
```

## 核心模块

### RoleQueue - 折线排队系统
- 基于 Waypoints 折线路径计算每个行人的槽位坐标
- 行人独立 MoveTowards 移动到目标槽位
- 支持显示上限控制，隐藏队尾角色
- PopRole 原子出队，索引自动级联

### GameManager - 全局仲裁者
- 车辆拖拽与碰撞检测
- ExitZone 区域检测自动停车
- 死锁检测（车位全满 + 无匹配 → 失败）
- 胜利判定（车辆 + 行人清零）

### ExitZone - 出口区域
- 车辆离开区域自动传送至可用停车位
- Bounds 检测，每帧扫描所有活跃车辆

## 关卡配置

在 GameManager Inspector 中配置 `levelScenes` 数组：

```
levelScenes[0] = "Level1"
levelScenes[1] = "Level2"
levelScenes[2] = "Level3"
```

所有场景需添加到 **File → Build Settings**。

## 技术栈

- Unity 2D
- 纯代码驱动（无第三方插件）
- Transform.position 位移（无物理引擎）
