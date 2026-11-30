cmake_minimum_required(VERSION 3.8)
project(farmrobot_bringup)

if(CMAKE_COMPILER_IS_GNUCXX OR CMAKE_CXX_COMPILER_ID MATCHES "Clang")
  add_compile_options(-Wall -Wextra -Wpedantic)
endif()

find_package(ament_cmake REQUIRED)

install(
  DIRECTORY launch rviz
  DESTINATION share/${PROJECT_NAME}
)

install(
  PROGRAMS scripts/teleop_wasd.py
  DESTINATION lib/${PROJECT_NAME}
)

install(
  PROGRAMS scripts/teleop_wasd.py
  DESTINATION lib/${PROJECT_NAME}
  RENAME teleop_wasd
)

ament_package()
