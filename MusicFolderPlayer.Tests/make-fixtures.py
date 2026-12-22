"""Generate tiny original test tones; no downloaded music required."""
from pathlib import Path
import subprocess, sys
import imageio_ffmpeg
from PIL import Image

folder=Path(sys.argv[1]).resolve();folder.mkdir(parents=True,exist_ok=True)
ffmpeg=imageio_ffmpeg.get_ffmpeg_exe()
for ext,codec in [('wav','pcm_s16le'),('mp3','libmp3lame'),('flac','flac'),('m4a','aac'),('aac','aac'),('ogg','libvorbis')]:
    subprocess.run([ffmpeg,'-loglevel','error','-y','-f','lavfi','-i','sine=frequency=440:duration=2','-c:a',codec,'-metadata','title=Test tone','-metadata','artist=Music Folder Player tests','-metadata','album=Synthesized fixtures','-metadata','track=2','-metadata','date=2026',str(folder/f'tone.{ext}')],check=True)
(folder/'Nested').mkdir(exist_ok=True)
(folder/'Nested'/'second.wav').write_bytes((folder/'tone.wav').read_bytes())
(folder/'broken.mp3').write_bytes(b'This is intentionally not an audio file.')
Image.new('RGB',(256,256),(80,130,115)).save(folder/'cover.jpg')
print(folder)
