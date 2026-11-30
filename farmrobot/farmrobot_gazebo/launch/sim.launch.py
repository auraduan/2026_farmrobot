import os
from ament_index_python.packages import get_package_share_directory
from launch import LaunchDescription
from launch.actions import IncludeLaunchDescription, DeclareLaunchArgument
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch.substitutions import LaunchConfiguration, Command
from launch_ros.actions import Node
from launch_ros.parameter_descriptions import ParameterValue

def generate_launch_description():
    pkg_farmrobot_description = get_package_share_directory('farmrobot_description')
    pkg_farmrobot_gazebo = get_package_share_directory('farmrobot_gazebo')
    pkg_gazebo_ros = get_package_share_directory('gazebo_ros')

    use_sim_time = LaunchConfiguration('use_sim_time', default='true')
    world_file = LaunchConfiguration('world', default=os.path.join(pkg_farmrobot_gazebo, 'worlds', 'indoor_obstacle.world'))

    # Robot Description from Xacro wrapped in ParameterValue for ROS 2 Humble compatibility
    xacro_file = os.path.join(pkg_farmrobot_description, 'urdf', 'farmrobot.urdf.xacro')
    robot_description = ParameterValue(Command(['xacro ', xacro_file]), value_type=str)

    # Robot State Publisher Node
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

    # Gazebo Server & Client
    gazebo = IncludeLaunchDescription(
        PythonLaunchDescriptionSource(
            os.path.join(pkg_gazebo_ros, 'launch', 'gazebo.launch.py')
        ),
        launch_arguments={'world': world_file}.items()
    )

    # Spawn Entity Node
    node_spawn_entity = Node(
        package='gazebo_ros',
        executable='spawn_entity.py',
        name='spawn_farmrobot',
        arguments=[
            '-topic', '/farmrobot/robot_description',
            '-entity', 'farmrobot',
            '-x', '0.0',
            '-y', '0.0',
            '-z', '0.05'
        ],
        output='screen'
    )

    return LaunchDescription([
        DeclareLaunchArgument(
            'use_sim_time',
            default_value='true',
            description='设为 true 时使用 Gazebo 仿真时钟'
        ),
        DeclareLaunchArgument(
            'world',
            default_value=os.path.join(pkg_farmrobot_gazebo, 'worlds', 'indoor_obstacle.world'),
            description='Gazebo 场景文件的路径'
        ),
        node_robot_state_publisher,
        gazebo,
        node_spawn_entity
    ])
