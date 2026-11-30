# 地图目录

此目录用于存放随导航包分发的共享地图。共享地图应同时包含地图 YAML 文件及其引用的图像文件。

将 SLAM 生成的本地调试地图保存到源码树外的工作空间目录。

```bash
mkdir -p "$HOME/ros2_ws/maps"
ros2 run nav2_map_server map_saver_cli -f "$HOME/ros2_ws/maps/my_map"
```
