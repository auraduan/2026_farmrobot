import os
from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument
from launch.substitutions import LaunchConfiguration
from launch_ros.actions import Node

def generate_launch_description():
    pkg_share = get_package_share_directory('farmrobot_navigation')
    ekf_config_path = os.path.join(pkg_share, 'config', 'ekf.yaml')

    use_sim_time = LaunchConfiguration('use_sim_time', default='true')

    node_ekf = Node(
        package='robot_localization',
        executable='ekf_node',
        name='farmrobot_ekf',
        remappings=[('odometry/filtered', '/farmrobot/odometry/filtered')],
        output='screen',
        parameters=[ekf_config_path, {'use_sim_time': use_sim_time}]
    )

    return LaunchDescription([
        DeclareLaunchArgument(
            'use_sim_time',
            default_value='true',
            description='使用仿真时钟'
        ),
        node_ekf
    ])
