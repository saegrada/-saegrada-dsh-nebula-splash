"""Pack the grayscale 1080p film for the WPF launcher, without an external player."""
import argparse
from pathlib import Path
import struct
import zlib

import cv2


WIDTH, HEIGHT, FPS, COUNT = 1920, 1080, 30, 150


def pack(source: Path, destination: Path) -> None:
    destination.parent.mkdir(parents=True, exist_ok=True)
    temp = destination.with_suffix(".dsh.tmp")
    video = cv2.VideoCapture(str(source.resolve()))
    try:
        if not video.isOpened():
            raise ValueError(f"Cannot open {source}")
        if abs(video.get(cv2.CAP_PROP_FPS) - FPS) > 0.01:
            raise ValueError("Expected 30 frames per second")
        with temp.open("wb") as output:
            output.write(struct.pack("<4i", WIDTH, HEIGHT, FPS, COUNT))
            for i in range(COUNT):
                ok, frame = video.read()
                if not ok or frame.shape != (HEIGHT, WIDTH, 3):
                    raise ValueError(f"Missing or invalid 1080p frame {i}")
                gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
                # .NET Framework DeflateStream reads raw DEFLATE blocks.
                codec = zlib.compressobj(level=4, wbits=-15)
                data = codec.compress(gray.tobytes()) + codec.flush()
                output.write(struct.pack("<i", len(data)))
                output.write(data)
            if video.read()[0]:
                raise ValueError("More than 150 frames")
        temp.replace(destination)
    finally:
        video.release()
        temp.unlink(missing_ok=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    pack(args.source, args.destination)
