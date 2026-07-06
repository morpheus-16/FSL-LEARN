"""
gesture_server.py
-----------------
TCP server that wraps SpeechController and streams annotated camera frames
+ gesture metadata to the C# FSLearnUI client.

Protocol (server -> client, per frame):
  [4 bytes big-endian]  metadata JSON length
  [4 bytes big-endian]  JPEG frame length
  [N bytes]             UTF-8 JSON  { fps, prediction, confidence, sentence, mode }
  [M bytes]             JPEG image data

Protocol (client -> server, newline-terminated JSON):
  {"action": "start"}
  {"action": "stop"}
  {"action": "flip"}
  {"action": "set_mode",  "value": "Letters" | "Words"}
  {"action": "undo"}
  {"action": "clear"}

Usage:
  python gesture_server.py [--port 5005] [--model random_forest] [--camera 0]
"""

import sys
import os
import socket
import threading
import json
import struct
import time
import argparse
import traceback
import logging

import cv2
import numpy as np

# ── make sure src/ is importable ──────────────────────────────────────────────
ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)

# ── Logging setup (file + stdout) ─────────────────────────────────────────────
LOG_FILE = os.path.join(ROOT, "gesture_server.log")
logging.basicConfig(
    level=logging.DEBUG,
    format="%(asctime)s [%(levelname)s] %(message)s",
    handlers=[
        logging.FileHandler(LOG_FILE, encoding="utf-8"),
        logging.StreamHandler(sys.stdout),
    ]
)
log = logging.getLogger("GestureServer")

from src.controllers.speech_controller import SpeechController

# ── constants ─────────────────────────────────────────────────────────────────
HOST         = "127.0.0.1"
DEFAULT_PORT = 5005
JPEG_QUALITY = 75


def _offline_frame(text: str = "Camera Offline") -> np.ndarray:
    """Black 640x480 placeholder frame."""
    frame = np.zeros((480, 640, 3), dtype=np.uint8)
    cv2.putText(frame, text, (60, 240),
                cv2.FONT_HERSHEY_SIMPLEX, 1.0, (200, 200, 200), 2)
    return frame


class GestureServer:
    def __init__(self, port: int, model_name: str, camera_id: int):
        self.port       = port
        self.camera_id  = camera_id

        # Resolve model directory (app/models or parent/models)
        models_dir = os.path.join(ROOT, "models")
        parent_models = os.path.join(os.path.dirname(ROOT), "ml", "models")
        if not os.path.exists(os.path.join(models_dir, f"{model_name}_model.pkl")) \
                and os.path.exists(os.path.join(parent_models, f"{model_name}_model.pkl")):
            models_dir = parent_models
        log.info(f"Using models from: {models_dir}")

        self.controller = SpeechController(
            model_name=model_name,
            model_dir=models_dir,
            confidence_threshold=0.4,
            smoothing=3,
        )

        self._streaming   = False    # camera is open and streaming
        self._stop_event  = threading.Event()
        self._conn        = None
        self._conn_lock   = threading.Lock()

    # ──────────────────────────────────────────────────────────────────────────
    def run(self):
        srv = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        srv.bind((HOST, self.port))
        srv.listen(1)
        log.info(f"Listening on {HOST}:{self.port}")

        while True:
            try:
                conn, addr = srv.accept()
                log.info(f"Client connected: {addr}")
                self._handle_client(conn)
            except KeyboardInterrupt:
                log.info("Shutting down.")
                break
            except Exception as e:
                log.error(f"Accept error: {e}")
                time.sleep(1)

        srv.close()

    # ──────────────────────────────────────────────────────────────────────────
    def _handle_client(self, conn: socket.socket):
        # Tune socket for low-latency streaming
        try:
            conn.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
            conn.settimeout(None)  # blocking
        except Exception:
            pass

        self._conn = conn
        self._stop_event.clear()
        self._streaming = False

        # Thread A: receive commands from client
        cmd_thread = threading.Thread(
            target=self._command_loop, args=(conn,), daemon=True, name="cmd-loop")
        # Thread B: push frames to client
        stream_thread = threading.Thread(
            target=self._stream_loop, args=(conn,), daemon=True, name="stream-loop")

        cmd_thread.start()
        stream_thread.start()

        cmd_thread.join()
        stream_thread.join()

        self._stop_camera()
        try:
            conn.close()
        except Exception:
            pass
        self._conn = None
        log.info("Client disconnected.")

    # ──────────────────────────────────────────────────────────────────────────
    # Command reader
    # ──────────────────────────────────────────────────────────────────────────
    def _command_loop(self, conn: socket.socket):
        buf = b""
        try:
            while not self._stop_event.is_set():
                try:
                    chunk = conn.recv(4096)
                except OSError:
                    break
                if not chunk:
                    break
                buf += chunk
                while b"\n" in buf:
                    line, buf = buf.split(b"\n", 1)
                    line = line.strip()
                    if line:
                        self._dispatch(line)
        except Exception:
            log.error(f"Command loop error:\n{traceback.format_exc()}")
        finally:
            self._stop_event.set()

    def _dispatch(self, raw: bytes):
        try:
            cmd    = json.loads(raw.decode("utf-8"))
            action = cmd.get("action", "")
            value  = cmd.get("value", "")
            log.info(f"Command: {action}  value={value!r}")

            if action == "start":
                # Run camera startup in its own thread so command loop
                # doesn't block and stream loop keeps sending offline frames
                threading.Thread(target=self._start_camera,
                                 daemon=True, name="cam-start").start()
            elif action == "stop":
                self._stop_camera()
            elif action == "flip":
                self.controller.toggle_flip()
            elif action == "set_mode":
                self.controller.set_mode(value)
            elif action == "undo":
                self.controller.undo_word()
            elif action == "clear":
                self.controller.clear_sentence()
            else:
                log.warning(f"Unknown action: {action!r}")
        except json.JSONDecodeError as e:
            log.warning(f"Bad JSON from client: {e}")

    # ──────────────────────────────────────────────────────────────────────────
    # Camera management
    # ──────────────────────────────────────────────────────────────────────────
    def _start_camera(self):
        if self._streaming:
            return
        log.info(f"Opening camera {self.camera_id}...")
        for attempt in range(3):
            ok = self.controller.start_camera(self.camera_id)
            if ok:
                self._streaming = True
                log.info("Camera started successfully.")
                return
            log.warning(f"Camera open attempt {attempt+1}/3 failed, retrying in 1s...")
            time.sleep(1.0)

        # All retries failed — send error packet
        log.error("Could not open camera after 3 attempts.")
        self._send_error_packet("Could not open camera")

    def _stop_camera(self):
        if self._streaming:
            self.controller.stop_camera()
            self._streaming = False
            log.info("Camera stopped.")

    # ──────────────────────────────────────────────────────────────────────────
    # Frame pusher
    # ──────────────────────────────────────────────────────────────────────────
    def _stream_loop(self, conn: socket.socket):
        encode_params = [int(cv2.IMWRITE_JPEG_QUALITY), JPEG_QUALITY]
        log.info("Stream loop started.")

        while not self._stop_event.is_set():
            try:
                # ── grab frame ────────────────────────────────────────────
                frame = None
                if self._streaming and self.controller.is_running:
                    frame = self.controller.get_annotated_frame()
                    if frame is None:
                        # Camera is active but queue is temporarily empty.
                        # Wait a tiny bit and try again. Do not send placeholder.
                        time.sleep(0.005)
                        continue

                if frame is None:
                    frame = _offline_frame()
                    time.sleep(0.1)   # ~10 fps when camera is off

                # ── encode ────────────────────────────────────────────────
                ret, buf = cv2.imencode(".jpg", frame, encode_params)
                if not ret:
                    time.sleep(0.05)
                    continue

                jpeg_bytes = bytes(buf)   # convert memoryview -> bytes

                # ── metadata ──────────────────────────────────────────────
                try:
                    pred       = str(self.controller.current_prediction)
                    confidence = float(self.controller.current_confidence)
                    sentence   = str(self.controller.get_sentence())
                    mode       = str(self.controller.mode)
                    fps        = int(round(float(self.controller.fps)))
                except Exception:
                    pred, confidence, sentence, mode, fps = "", 0.0, "", "Letters", 0

                meta = {
                    "fps":        fps,
                    "prediction": pred,
                    "confidence": round(confidence, 3),
                    "sentence":   sentence,
                    "mode":       mode,
                }
                meta_bytes = json.dumps(meta).encode("utf-8")

                # ── send header + payload ─────────────────────────────────
                header = struct.pack(">II", len(meta_bytes), len(jpeg_bytes))
                conn.sendall(header + meta_bytes + jpeg_bytes)

            except (ConnectionResetError, BrokenPipeError, OSError) as e:
                log.info(f"Stream loop: connection closed ({e})")
                break
            except Exception:
                log.error(f"Stream loop unexpected error:\n{traceback.format_exc()}")
                time.sleep(0.1)

        log.info("Stream loop ended.")
        self._stop_event.set()

    # ──────────────────────────────────────────────────────────────────────────
    # Error packet helper
    # ──────────────────────────────────────────────────────────────────────────
    def _send_error_packet(self, message: str):
        conn = self._conn
        if conn is None:
            return
        try:
            frame = _offline_frame(f"ERROR: {message}")
            encode_params = [int(cv2.IMWRITE_JPEG_QUALITY), JPEG_QUALITY]
            ret, buf = cv2.imencode(".jpg", frame, encode_params)
            if not ret:
                return
            jpeg_bytes  = bytes(buf)
            meta_bytes  = json.dumps({
                "fps": 0, "prediction": "", "confidence": 0.0,
                "sentence": "", "mode": self.controller.mode,
                "error": message,
            }).encode("utf-8")
            header = struct.pack(">II", len(meta_bytes), len(jpeg_bytes))
            conn.sendall(header + meta_bytes + jpeg_bytes)
        except Exception:
            pass


# ─────────────────────────────────────────────────────────────────────────────
if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="FSLearn Gesture TCP Server")
    parser.add_argument("--port",   type=int, default=DEFAULT_PORT)
    parser.add_argument("--model",  type=str, default="random_forest")
    parser.add_argument("--camera", type=int, default=0)
    args = parser.parse_args()

    log.info(f"Starting FSLearn Gesture Server  model={args.model}  camera={args.camera}")
    server = GestureServer(port=args.port, model_name=args.model, camera_id=args.camera)
    server.run()
