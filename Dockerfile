ARG ROS_BASE_IMAGE=ros:humble-ros-base-jammy
FROM ${ROS_BASE_IMAGE}

RUN --mount=type=cache,target=/var/cache/apt,sharing=locked \
    --mount=type=cache,target=/var/lib/apt/lists,sharing=locked \
    rm -f /etc/apt/apt.conf.d/docker-clean \
    && apt-get -o Acquire::Retries=5 update \
    && apt-get -o Acquire::Retries=5 install -y --no-install-recommends \
    ros-humble-gazebo-ros ros-humble-gazebo-plugins \
    ros-humble-pointcloud-to-laserscan ros-humble-rviz2 \
    ros-humble-robot-localization \
    ros-humble-robot-state-publisher \
    ros-humble-xacro \
    ros-humble-teleop-twist-keyboard

WORKDIR /ws
COPY pif_tank/tank_bringup src/tank_bringup
COPY pif_tank/tank_description src/tank_description
COPY pif_tank/tank_gazebo src/tank_gazebo
COPY pif_tank/tank_navigation src/tank_navigation
RUN bash -c 'source /opt/ros/humble/setup.bash && colcon build'
CMD ["bash", "-c", "source /ws/install/setup.bash && exec ros2 launch tank_bringup tank_sim.launch.py"]
