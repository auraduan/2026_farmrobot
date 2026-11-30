import os
from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import IncludeLaunchDescription, DeclareLaunchArgument
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch.substitutions import LaunchConfiguration
from launch_ros.actions import Node

def generate_launch_description():
    pkg_farmrobot_bringup = get_package_share_directory('farmrobot_bringup')
    pkg_farmrobot_navigation = get_package_share_directory('farmrobot_navigation')
    pkg_nav2_bringup = get_package_share_directory('nav2_bringup')

    use_sim_time = LaunchConfiguration('use_sim_time', default='true')
    map_yaml_file = LaunchConfiguration('map')
    params_file = LaunchConfiguration('params_file', default=os.path.join(pkg_farmrobot_navigation, 'config', 'nav2_params.yaml'))
    autostart = LaunchConfiguration('autostart', default='true')

    # Simulation + EKF Base
    sim_launch = IncludeLaunchDescription(
        PythonLaunchDescriptionSource(
            os.path.join(pkg_farmrobot_bringup, 'launch', 'tank_sim.launch.py')
        ),
        launch_arguments={'use_sim_time': use_sim_time}.items()
    )

    # Nav2 Bringup Launch
    nav2_launch = IncludeLaunchDescription(
        PythonLaunchDescriptionSource(
            os.path.join(pkg_nav2_bringup, 'launch', 'bringup_launch.py')
        ),
        launch_arguments={
            'map': map_yaml_file,
            'use_sim_time': use_sim_time,
            'params_file': params_file,
            'autostart': autostart
        }.items()
    )

    # RViz2
    rviz_config_file = os.path.join(pkg_farmrobot_navigation, 'rviz', 'tank_default.rviz')
    node_rviz = Node(
        package='rviz2',
        executable='rviz2',
        name='rviz2',
        arguments=['-d', rviz_config_file],
        parameters=[{'use_sim_time': use_sim_time}],
        output='screen'
    )

    return LaunchDescription([
        DeclareLaunchArgument(
            'use_sim_time',
            default_value='true',
            description='使用仿真时钟'
        ),
        DeclareLaunchArgument(
            'map',
            default_value=os.path.join(pkg_farmrobot_navigation, 'maps', 'sample_map.yaml'),
            description='要加载的地图文件的完整路径'
        ),
        DeclareLaunchArgument(
            'params_file',
            default_value=os.path.join(pkg_farmrobot_navigation, 'config', 'nav2_params.yaml'),
            description='本次启动的所有节点共用的 ROS 2 参数文件的完整路径'
        ),
        DeclareLaunchArgument(
            'autostart',
            default_value='true',
            description='自动启动 Nav2 导航系统'
        ),
        sim_launch,
        nav2_launch,
        node_rviz
    ])
