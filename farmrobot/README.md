# 🤖farmrobot 履带式机器人仿真（ROS 2 Humble + Gazebo Classic）

本仓库提供 ** PIF TANK ** 履带式机器人的独立仿真包，在 **Ubuntu 22.04 LTS** 上使用 **ROS 2 Humble** 和 **Gazebo Classic（Gazebo 11）** 运行。

---

## 📌 1. 系统架构

项目由 4 个 ROS 2 功能包组成。

- **`farmrobot_description`** 包含按底盘尺寸（$300 \times 240 \times 122\text{ mm}$）建模的 URDF/Xacro 文件、传感器配置（RPLIDAR A2M12、六自由度 IMU）和 Gazebo 插件（`gazebo_ros_diff_drive`）。
- **`farmrobot_gazebo`** 提供室内厂房场景（`indoor_obstacle.world`）、温室场景（`greenhouse.world`）和将机器人加载到场景中的启动文件。
- **`farmrobot_navigation`** 提供 EKF 定位（`robot_localization`）、SLAM 建图（`slam_toolbox`）、Nav2 自主导航（`DWB Controller` + `Navfn Planner`）和 RViz2 界面配置。
- **`farmrobot_bringup`** 提供一键启动整个系统的启动文件。

```
map ──(slam_toolbox / amcl)──► odom ──(robot_localization EKF)──► base_footprint ──► base_link
                                                                                       ├──► laser_frame (RPLIDAR A2M12)
                                                                                       ├──► imu_link (BNO055/MPU)
                                                                                       ├──► left_wheel
                                                                                       └──► right_wheel
```

---

## 🛠️ 2. 安装要求（Ubuntu 22.04 LTS 副机）

### 2.1. 安装 ROS 2 和 Gazebo Classic 依赖

在 Ubuntu 22.04 上打开终端，运行以下命令。

```bash
sudo apt update && sudo apt install -y \
  ros-humble-gazebo-ros-pkgs \
  ros-humble-gazebo-ros \
  ros-humble-robot-localization \
  ros-humble-slam-toolbox \
  ros-humble-navigation2 \
  ros-humble-nav2-bringup \
  ros-humble-xacro \
  ros-humble-joint-state-publisher-gui \
  ros-humble-teleop-twist-keyboard
```

---

## 🚀 3. 克隆与构建

### 3.1. 创建 ROS 2 工作空间并克隆仓库

```bash
mkdir -p ~/ros2_ws/src
cd ~/ros2_ws/src
git clone https://github.com/khuy747/yp100_tank_sim.git
```

### 3.2. 使用 Colcon 构建

```bash
cd ~/ros2_ws
source /opt/ros/humble/setup.bash
colcon build --symlink-install
source install/setup.bash
```

*提示：将 `source ~/ros2_ws/install/setup.bash` 添加到 `~/.bashrc`，每次打开终端时就会自动加载工作空间环境。*

---

## 🕹️ 4. 运行模式

### 模式 1：启动 Gazebo 仿真并测试机器人

启动 Gazebo 默认场景 `indoor_obstacle.world`、加载模型并运行 EKF 滤波器。

```bash
ros2 launch farmrobot_bringup tank_sim.launch.py
```

要改用温室场景，请显式指定 `world:=`。

```bash
ros2 launch farmrobot_bringup tank_sim.launch.py \
  world:="$(ros2 pkg prefix --share farmrobot_gazebo)/worlds/greenhouse.world"
```

打开一个新终端，运行以下命令，即可用 **W-A-S-D** 或方向键操控机器人。

```bash
ros2 run farmrobot_bringup teleop_wasd
```

- **W / S**：前进 / 后退
- **A / D**：左转 / 右转
- **Q / E**：向左前方 / 向右前方转弯
- **Z / C**：后退时左转 / 右转
- **Space 或 X**：制动 / 紧急停止
- **R / F**：加速 / 减速

#### 在 RViz2 展示雷达点云

启动仿真后，在已加载工作空间环境的另一个终端运行：

```bash
ros2 launch farmrobot_bringup tank_pointcloud.launch.py
```

展示窗口会用 `PointCloud2` 显示 `/farmrobot/scan_cloud`。点云来自 `/farmrobot/scan` 的单层水平扫描，机器人移动时会实时更新。原始 `/farmrobot/scan` 仍可用于 SLAM 和导航。原生安装需要 `ros-humble-rviz2` 和 `ros-humble-pointcloud-to-laserscan`，下方 Docker 方案已安装这两个包。

在 Windows 的 WSLg 中，从外层 `robot/` 目录执行以下命令。该目录下应同时有 `Dockerfile` 和 `farmrobot/` 源码目录。若只有前面克隆的 ROS 2 源码，请使用上面的原生启动方式。

```bash
docker build -t pif-tank:pointcloud .
docker run --rm -d --name pif-tank-pointcloud \
  -e DISPLAY -e QT_X11_NO_MITSHM=1 -e LIBGL_ALWAYS_SOFTWARE=1 \
  -e ROS_DOMAIN_ID=25 -e GAZEBO_MODEL_DATABASE_URI= \
  -v /mnt/wslg/.X11-unix:/tmp/.X11-unix:ro pif-tank:pointcloud \
  bash -c 'source /ws/install/setup.bash && exec ros2 launch farmrobot_bringup tank_sim.launch.py world:=/ws/install/farmrobot_gazebo/share/farmrobot_gazebo/worlds/greenhouse.world'
docker exec -it pif-tank-pointcloud bash -c \
  'source /opt/ros/humble/setup.bash && source /ws/install/setup.bash && exec ros2 launch farmrobot_bringup tank_pointcloud.launch.py'
```

如果展示只需要 RViz2，可在 `tank_sim.launch.py` 后加 `gui:=false`。Gazebo 后台仍会运行物理仿真和雷达，RViz2 仍会显示实时点云。

---

### 模式 2：扫描与建图（SLAM）

运行以下命令启动 Gazebo、EKF、SLAM Toolbox 和 RViz2。

```bash
ros2 launch farmrobot_bringup tank_slam.launch.py
```

1. 在另一个终端启动 WASD 键盘控制程序，操控机器人遍历房间和走廊。

```bash
ros2 run farmrobot_bringup teleop_wasd
```

2. 在 RViz2 中观察二维地图逐步生成。
3. 建图完成后，将调试地图保存到工作空间的 `maps/` 目录。

```bash
mkdir -p "$HOME/ros2_ws/maps"
ros2 run nav2_map_server map_saver_cli -f "$HOME/ros2_ws/maps/my_map"
```

*该命令会生成两个文件 `my_map.yaml` 和 `my_map.pgm`。*

---

### 模式 3：使用 Nav2 自主导航

先按模式 2 保存地图，再通过 `map:=` 传入地图 YAML 的绝对路径。启动文件默认引用的 `sample_map.yaml` 未随源码提供。

```bash
ros2 launch farmrobot_bringup tank_nav.launch.py map:="$HOME/ros2_ws/maps/my_map.yaml"
```

**在 RViz2 中操作**

1. 点击工具栏的 **2D Pose Estimate**，在地图上点击并拖动箭头，设置与 Gazebo 中机器人一致的初始位置和朝向。
2. 选择 **Nav2 Goal**（或 **2D Goal Pose**），在地图上点击目标位置。
3.会自动规划全局路径，避开动态和静态障碍物，并平稳行驶至目标位置。

---

## ⚙️ 5.底盘参数

| 参数 | 数值 | 代码与说明 |
| :--- | :--- | :--- |
| **底盘尺寸** | $300 \times 240 \times 122\text{ mm}$ | `farmrobot_description/urdf/farmrobot_core.xacro` |
| **履带轮半径** | $32.5\text{ mm}$（直径 $65\text{ mm}$） | `wheel_radius = 0.0325` |
| **两条履带间距** | $0.22\text{ m}$（$220\text{ mm}$） | `wheel_separation = 0.22` |
| **整车质量** | $2.5\text{ kg}$ | 包含底盘、4S 电池、Jetson 和 LiDAR |
| **Nav2 机器人轮廓** | $320 \times 260\text{ mm}$ 的矩形 | `[[0.16, 0.13], [0.16, -0.13], [-0.16, -0.13], [-0.16, 0.13]]` |
| **激光雷达** | RPLIDAR A2M12 | 量程 12 m，扫描角度 360°，频率 10 Hz |
| **EKF 数据融合** | `robot_localization` | 融合轮式里程计（$x, y, v_x$）与 IMU（偏航角、$\omega_z$）数据，减小履带打滑对定位的影响 |
