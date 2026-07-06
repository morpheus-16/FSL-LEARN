# main.py
"""
Alternative application entry point
"""

import sys
from src.app import ASLApp

if __name__ == "__main__":
    try:
        app = ASLApp()
        app.run()
    except KeyboardInterrupt:
        print("\nApplication interrupted by user")
        sys.exit(0)
    except Exception as e:
        print(f"Application error: {e}")
        sys.exit(1)