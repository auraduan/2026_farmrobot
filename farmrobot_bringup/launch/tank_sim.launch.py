from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument, IncludeLaunchDescription
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch.substitutions import LaunchConfiguration, PathJoinSubstitution
from launch_ros.substitutions import FindPackageShare


def include_launch(package, filename, **arguments):
    source = PythonLaunchDescriptionSource(
        PathJoinSubstitution([FindPackageShare(package), 'launch', filename])
    )
    return IncludeLaunchDescription(source, launch_arguments=arguments.items())


def generate_launch_description():
    default_world = PathJoinSubstitution([
        FindPackageShare('farmrobot_gazebo'), 'worlds', 'indoor_obstacle.world'
    ])
    use_sim_time = LaunchConfiguration('use_sim_time')

    return LaunchDescription([
        DeclareLaunchArgument(
            'use_sim_time', default_value='true', description='使用仿真时钟'
        ),
        DeclareLaunchArgument(
            'world', default_value=default_world, description='Gazebo 场景文件'
        ),
        include_launch(
            'farmrobot_gazebo',
            'sim.launch.py',
            world=LaunchConfiguration('world'),
            use_sim_time=use_sim_time,
        ),
        include_launch('farmrobot_navigation', 'ekf.launch.py', use_sim_time=use_sim_time),
    ])
