from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument
from launch.substitutions import LaunchConfiguration, PathJoinSubstitution
from launch_ros.actions import Node
from launch_ros.substitutions import FindPackageShare


def generate_launch_description():
    clock_parameters = [{'use_sim_time': LaunchConfiguration('use_sim_time')}]
    rviz_config = PathJoinSubstitution([
        FindPackageShare('farmrobot_bringup'), 'rviz', 'tank_pointcloud.rviz'
    ])
    scan_converter = Node(
        package='pointcloud_to_laserscan',
        executable='laserscan_to_pointcloud_node',
        name='farmrobot_scan_converter',
        remappings=[('scan_in', '/farmrobot/scan'), ('cloud', '/farmrobot/scan_cloud')],
        parameters=clock_parameters,
        output='screen',
    )
    pointcloud_view = Node(
        package='rviz2',
        executable='rviz2',
        arguments=['-d', rviz_config],
        parameters=clock_parameters,
        output='screen',
    )
    return LaunchDescription([
        DeclareLaunchArgument('use_sim_time', default_value='true'),
        scan_converter,
        pointcloud_view,
    ])
