#!/usr/bin/env python3

import select
import sys
import termios
import tty

import rclpy
from geometry_msgs.msg import Twist

BANNER = """
======================================================
  🎮 farmrobot 履带式机器人 WASD 键盘控制
======================================================
  移动：
          [W] 前进
    [A]   [S]   [D] 分别对应左转、后退、右转

  边移动边转向：
    [Q] 前进左转          [E] 前进右转
    [Z] 后退左转          [C] 后退右转

  停车：
    [空格] 或 [X] 紧急停止 (v = 0, w = 0)

  调节速度：
    [R] 加速 (+10%)
    [F] 减速 (-10%)

  退出程序：Ctrl + C
======================================================
"""

MOVEMENTS = {
    'w': (1.0, 0.0, '前进'),
    's': (-1.0, 0.0, '后退'),
    'a': (0.0, 1.0, '左转'),
    'd': (0.0, -1.0, '右转'),
    'q': (1.0, 1.0, '移动'),
    'e': (1.0, -1.0, '移动'),
    'z': (-1.0, -1.0, '移动'),
    'c': (-1.0, 1.0, '移动'),
}
ARROW_KEYS = {'[A': 'w', '[B': 's', '[C': 'd', '[D': 'a'}
SPEED_FACTORS = {'r': 1.1, 'f': 0.9}


def read_key(stream, settings):
    tty.setraw(stream.fileno())
    try:
        ready, _, _ = select.select([stream], [], [], 0.1)
        if not ready:
            return ''
        key = stream.read(1)
        if key == '\x1b':
            return ARROW_KEYS.get(stream.read(2), key)
        return key.lower()
    finally:
        termios.tcsetattr(stream, termios.TCSADRAIN, settings)


class DriveControls:
    def __init__(self):
        self.speed = 0.25
        self.turn = 0.8
        self.command = Twist()

    def apply(self, key):
        movement = MOVEMENTS.get(key)
        if movement is not None:
            forward, rotation, label = movement
            self.command.linear.x = forward * self.speed
            self.command.angular.z = rotation * self.turn
            return (
                f'[{label}] 线速度：{self.command.linear.x:+.2f} m/s | '
                f'角速度：{self.command.angular.z:+.2f} rad/s    '
            )
        if key in (' ', 'x'):
            self.command = Twist()
            return '[已停止] 线速度：0.00 m/s | 角速度：0.00 rad/s                     '
        factor = SPEED_FACTORS.get(key)
        if factor is not None:
            self.speed = max(0.05, min(1.0, self.speed * factor))
            self.turn = max(0.1, min(3.0, self.turn * factor))
            return (
                f'[速度已更新] 最大线速度：{self.speed:.2f} m/s | '
                f'最大角速度：{self.turn:.2f} rad/s    '
            )
        return ''


def main():
    settings = termios.tcgetattr(sys.stdin)
    rclpy.init()
    node = rclpy.create_node('farmrobot_teleop_wasd')
    publisher = node.create_publisher(Twist, '/cmd_vel', 10)
    controls = DriveControls()

    print(BANNER)
    print(f"👉 初始速度：线速度 = {controls.speed:.2f} m/s | 角速度 = {controls.turn:.2f} rad/s\n")

    try:
        while rclpy.ok():
            key = read_key(sys.stdin, settings)
            if key == '\x03':
                break
            status = controls.apply(key)
            if status:
                print(f'\r{status}', end='', flush=True)
            publisher.publish(controls.command)
    except Exception as error:
        print(f'\n错误：{error}')
    finally:
        try:
            if rclpy.ok():
                publisher.publish(Twist())
        finally:
            node.destroy_node()
            rclpy.try_shutdown()
        print('\n\n机器人已停止，WASD 键盘控制程序已安全退出。')


if __name__ == '__main__':
    main()
