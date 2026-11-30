import os
from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument
from launch.substitutions import LaunchConfiguration, Command
from launch_ros.actions import Node
from launch_ros.parameter_descriptions import ParameterValue

def generate_launch_description():
    pkg_share = get_package_share_directory('farmrobot_description')
    default_model_path = os.path.join(pkg_share, 'urdf', 'farmrobot.urdf.xacro')
    default_rviz_config_path = os.path.join(pkg_share, 'rviz', 'tank_model.rviz')

    use_sim_time = LaunchConfiguration('use_sim_time', default='false')

    # Explicitly wrap xacro command in ParameterValue to prevent YAML parse error in ROS 2 Humble
    robot_description = ParameterValue(Command(['xacro ', default_model_path]), value_type=str)

    node_robot_state_publisher = Node(
        package='robot_state_publisher',
        executable='robot_state_publisher',
        name='farmrobot_state_publisher',
        remappings=[('robot_description', '/farmrobot/robot_description')],
        output='screen',
        parameters=[{
            'robot_description': robot_description,
            'use_sim_time': use_sim_time
        }]
    )

    node_joint_state_publisher_gui = Node(
        package='joint_state_publisher_gui',
        executable='joint_state_publisher_gui',
        name='farmrobot_joint_state_publisher_gui',
        remappings=[('robot_description', '/farmrobot/robot_description')]
    )

    node_rviz = Node(
        package='rviz2',
        executable='rviz2',
        name='rviz2',
        arguments=['-d', default_rviz_config_path],
        output='screen'
    )

    return LaunchDescription([
        DeclareLaunchArgument(
            'use_sim_time',
            default_value='false',
            description='设为 true 时使用 Gazebo 仿真时钟'
        ),
        node_robot_state_publisher,
        node_joint_state_publisher_gui,
        node_rviz
    ])
