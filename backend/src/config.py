# src/config.py
"""
Application Configuration
"""

from dataclasses import dataclass
from typing import Dict, Any


@dataclass
class AppConfig:
    """Application configuration settings"""
    
    APP_NAME: str = "ASL - Filipino Sign Language Learning"
    APP_VERSION: str = "1.0.0"
    WINDOW_WIDTH: int = 1280
    WINDOW_HEIGHT: int = 720
    
    # Module settings
    ENABLE_SIGN_TO_SPEECH: bool = True
    ENABLE_PROGRESS_TRACKING: bool = True
    
    # Learning modules
    MODULES: Dict[str, Dict[str, Any]] = None
    
    def __post_init__(self):
        self.MODULES = {
            "alphabet": {
                "name": "Alphabet Module",
                "description": "Learn the Filipino Sign Language alphabet",
                "lessons": 26,
                "icon": "🔤"
            },
            "basic": {
                "name": "Basic Module",
                "description": "Essential everyday signs and phrases",
                "lessons": 20,
                "icon": "👋"
            },
            "intermediate": {
                "name": "Intermediate Module",
                "description": "More complex signs and sentence structures",
                "lessons": 15,
                "icon": "📚"
            }
        }