"""Exercise the published Windows EXE with an isolated settings folder and silent audio."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import wave

exe = Path(sys.argv[1]).resolve(strict=True)
startup = subprocess.STARTUPINFO()
startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
startup.wShowWindow = 0

with tempfile.TemporaryDirectory() as scratch:
    music = Path(scratch) / "Můj hudební výběr"
    music.mkdir()
    names = ["První skladba.wav", "Druhá skladba.wav", "Třetí skladba.wav"]
    for name in names:
        with wave.open(str(music / name), "wb") as audio:
            audio.setparams((1, 2, 8000, 0, "NONE", ""))
            audio.writeframes(bytes(8000 * 2 * 30))

    settings = Path(scratch) / "settings"
    env = dict(os.environ, MUSIC_FOLDER_PLAYER_DATA=str(settings))
    children = []

    def launch(*files):
        child = subprocess.Popen([str(exe), *files], cwd=music, env=env, startupinfo=startup)
        children.append(child)
        return child

    def expect_queue(expected, require_progress=False):
        for _ in range(150):
            try:
                state = json.loads((settings / "settings.json").read_text(encoding="utf-8-sig"))
                if state.get("Playback") and [Path(p).name for p in state["Playback"]["Paths"]] == expected:
                    assert not state["Roots"], "Standalone opens added a library folder"
                    if not require_progress or state["Playback"]["PositionSeconds"] > 1:
                        return
            except (ValueError, OSError):
                pass
            time.sleep(0.1)
        raise AssertionError("Expected playback queue: " + repr(expected))

    try:
        player = launch(names[0])
        expect_queue(names[:1])
        print("PASS Cold launch with one relative audio path")
        player.terminate()
        player.wait(timeout=5)
        player = launch(str(music / names[2]))
        expect_queue(names[2:], require_progress=True)
        print("PASS Shell-style absolute path plays after restart with another track saved")
        assert launch(*names[1:]).wait(timeout=10) == 0
        assert player.poll() is None
        expect_queue(names[1:], require_progress=True)
        print("PASS Running player receives multiple paths in order")
        assert launch("missing.mp3").wait(timeout=10) == 0
        expect_queue(names[1:])
        print("PASS Missing file preserves the previous queue")
    finally:
        for child in children:
            if child.poll() is None:
                child.terminate()
            child.wait(timeout=5)

