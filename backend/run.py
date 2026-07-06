# run.py
"""
Application Entry Point - Gesture Server Launcher
"""

import sys
import os

# Add the current directory to path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from gesture_server import GestureServer

if __name__ == "__main__":
    try:
        # Default options matching the server specification
        server = GestureServer(port=5005, model_name="random_forest", camera_id=0)
        server.run()
    except KeyboardInterrupt:
        print("\nGesture Server stopped by user.")
        sys.exit(0)
    except Exception as e:
        print(f"Gesture Server error: {e}")
        sys.exit(1)