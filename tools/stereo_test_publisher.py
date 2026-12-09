"""Publishes synthetic stereo test images to BeaVR-ModExtended.

Usage:
    python stereo_test_publisher.py --width 640 --height 480 --fps 30 --quality 80
    python stereo_test_publisher.py --mono

Requires: pip install pyzmq numpy opencv-python
With USB: adb reverse tcp:10505 tcp:10505 && adb reverse tcp:10506 tcp:10506
"""
import argparse
import time

import cv2
import numpy as np
import zmq


def make_frame(width, height, eye, frame_number, disparity):
    img = np.zeros((height, width, 3), np.uint8)
    img[:] = (40, 40, 40)

    for x in range(0, width, 40):
        cv2.line(img, (x, 0), (x, height), (70, 70, 70), 1)
    for y in range(0, height, 40):
        cv2.line(img, (0, y), (width, y), (70, 70, 70), 1)

    shift = disparity // 2 if eye == "L" else -disparity // 2
    t = frame_number / 30.0
    cx = int(width / 2 + np.sin(t) * width / 4) + shift
    cv2.circle(img, (cx, height // 2), height // 6, (0, 180, 255), -1)

    color = (255, 120, 0) if eye == "L" else (0, 200, 0)
    cv2.putText(img, f"{eye}  #{frame_number}", (20, 40), cv2.FONT_HERSHEY_SIMPLEX, 1.0, color, 2)
    cv2.putText(img, f"{width}x{height}", (20, height - 20), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (200, 200, 200), 1)
    return img


def make_socket(context, port):
    socket = context.socket(zmq.PUB)
    socket.setsockopt(zmq.SNDHWM, 1)
    socket.setsockopt(zmq.LINGER, 0)
    socket.bind(f"tcp://*:{port}")
    return socket


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--width", type=int, default=640)
    parser.add_argument("--height", type=int, default=480)
    parser.add_argument("--fps", type=float, default=30)
    parser.add_argument("--quality", type=int, default=80)
    parser.add_argument("--disparity", type=int, default=40, help="pixels between left and right object")
    parser.add_argument("--left-port", type=int, default=10505)
    parser.add_argument("--right-port", type=int, default=10506)
    parser.add_argument("--mono", action="store_true", help="only send the left camera")
    args = parser.parse_args()

    context = zmq.Context()
    left = make_socket(context, args.left_port)
    right = None if args.mono else make_socket(context, args.right_port)

    encode_params = [cv2.IMWRITE_JPEG_QUALITY, args.quality]
    period = 1.0 / args.fps
    frame_number = 0
    stats_start = time.perf_counter()
    sent_bytes = 0

    print(f"Publishing {'mono' if args.mono else 'stereo'} {args.width}x{args.height} @ {args.fps} fps, quality {args.quality}")
    next_time = time.perf_counter()
    while True:
        for eye, socket in (("L", left), ("R", right)):
            if socket is None:
                continue
            img = make_frame(args.width, args.height, eye, frame_number, args.disparity)
            ok, jpeg = cv2.imencode(".jpg", img, encode_params)
            if ok:
                socket.send_multipart([b"image", jpeg.tobytes()])
                sent_bytes += len(jpeg)

        frame_number += 1
        now = time.perf_counter()
        if now - stats_start >= 5:
            print(f"{frame_number} frames, {sent_bytes / (now - stats_start) / 1e6:.2f} MB/s")
            stats_start, sent_bytes = now, 0

        next_time += period
        time.sleep(max(0.0, next_time - time.perf_counter()))


if __name__ == "__main__":
    main()
