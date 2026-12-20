"""Check the final portrait movie and print only its contact sheet as PROOF lines."""
import base64
import io
import re
import subprocess
from pathlib import Path

import imageio_ffmpeg
from PIL import Image

movie = Path("XiaoShaLong-4.0-Windows-Demo.mp4")
ff = imageio_ffmpeg.get_ffmpeg_exe()
if not movie.is_file():
    raise FileNotFoundError(movie.name)
probe = subprocess.run(
    [ff, "-nostdin", "-hide_banner", "-i", str(movie)],
    capture_output=True, check=False
).stderr.decode("utf-8", errors="replace")
timing = re.search(r"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)", probe)
if timing is None:
    raise ValueError("No duration found in MP4")
hours, minutes, secs = map(float, timing.groups())
seconds = hours * 3600 + minutes * 60 + secs
if abs(seconds - 18.0) > 0.05:
    raise ValueError("Expected 18 seconds, got %.3f" % seconds)
if not re.search(r"Stream #\S+[^\n]*?Video:\s*h264\b[^\n]*?\b1080x1920\b", probe):
    raise ValueError("Expected 1080x1920 H.264")
if not re.search(r"Stream #\S+[^\n]*?Audio:\s*aac\b", probe):
    raise ValueError("Expected AAC")
subprocess.run([ff, "-nostdin", "-v", "error", "-xerror", "-i", str(movie),
                "-map", "0:v:0", "-map", "0:a:0", "-f", "null", "-"], check=True)
print("Validated %.3fs 1080x1920 H.264 + AAC" % seconds)

width, height = 224, round(224 * 1920 / 1080)
sheet = Image.new("RGB", (width * 4, height * 2))
for index, at in enumerate([1.15, 3.8, 5.9, 7.2, 9, 11.7, 14.6, 16.7]):
    rgb = subprocess.check_output([
        ff, "-nostdin", "-v", "error", "-ss", str(at), "-i", str(movie),
        "-map", "0:v:0", "-frames:v", "1", "-an",
        "-vf", f"scale={width}:{height}:flags=lanczos",
        "-pix_fmt", "rgb24", "-f", "rawvideo", "pipe:1"
    ])
    if len(rgb) != width * height * 3:
        raise ValueError("Empty or incomplete frame at %.2fs" % at)
    sheet.paste(Image.frombytes("RGB", (width, height), rgb),
                ((index % 4) * width, (index // 4) * height))
buf = io.BytesIO()
sheet.save(buf, format="JPEG", quality=85)
encoded = base64.b64encode(buf.getvalue()).decode("ascii")
for pos in range(0, len(encoded), 1200):
    print("PROOF:" + encoded[pos:pos + 1200])
