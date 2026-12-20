"""Validate Desktop.mp4 and log a small, in-memory sheet of the captured frames."""
import base64
import io
import re
import subprocess
from pathlib import Path

import imageio_ffmpeg
from PIL import Image, ImageStat

movie = Path("Desktop.mp4")
if not movie.is_file():
    raise FileNotFoundError(movie.name)
ff = imageio_ffmpeg.get_ffmpeg_exe()
def run(*args):
    return subprocess.run([ff, "-nostdin", "-hide_banner", *args],
                          capture_output=True, check=True)

check = run("-v", "info", "-xerror", "-i", str(movie), "-map", "0:v:0",
            "-map", "0:a?", "-f", "null", "-")
log = check.stderr.decode("utf-8", errors="replace").split("Stream mapping:")[0]
duration = re.search(r"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)", log)
video = re.search(r"Stream #[^\n]*?Video:\s*h264\b[^\n]*?\b(\d{2,5})x(\d{2,5})\b([^\n]*)", log)
if not duration or not video:
    raise ValueError("Expected an H.264 video with a known duration")
hh, mm, ss = map(float, duration.groups())
seconds = hh * 3600 + mm * 60 + ss
if seconds < 10:
    raise ValueError(f"Recording too short: {seconds:.3f}s")
w, h = map(int, video.group(1, 2))
fps = re.search(r"([\d.]+) fps", video.group(3))
print("Validated H.264", f"{seconds:.3f}s", f"{w}x{h}", fps.group() if fps else "variable fps",
      "with audio" if "Audio:" in log else "silent")

cols = 2 if w >= h else 4
width = 416 if cols == 2 else 224
height = max(1, round(width * h / w))
sheet = Image.new("RGB", (width * cols, height * (8 // cols)))
visible = 0
for index in range(8):
    at = seconds * (index + 0.5) / 8
    rgb = run("-v", "error", "-ss", f"{at:.6f}", "-i", str(movie),
              "-map", "0:v:0", "-frames:v", "1", "-an",
              "-vf", f"scale={width}:{height}:flags=lanczos",
              "-pix_fmt", "rgb24", "-f", "rawvideo", "pipe:1").stdout
    if len(rgb) != width * height * 3:
        raise ValueError(f"Missing frame at {at:.3f}s")
    frame = Image.frombytes("RGB", (width, height), rgb)
    gray = frame.convert("L")
    if gray.getextrema()[1] > 35 and ImageStat.Stat(gray).stddev[0] > 2:
        visible += 1
    sheet.paste(frame, (index % cols * width, index // cols * height))
buf = io.BytesIO()
sheet.save(buf, format="JPEG", quality=85)
encoded = base64.b64encode(buf.getvalue()).decode("ascii")
for pos in range(0, len(encoded), 1200):
    print("PROOF:" + encoded[pos:pos + 1200])
print(f"Nonblank sampled frames: {visible}/8")
if not visible:
    raise ValueError("All sampled frames are black or blank")
