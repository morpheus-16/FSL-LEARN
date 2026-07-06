# src/models/progress_model.py
"""
Progress Model - Handles user progress tracking with persistent storage
"""

from typing import Dict, List, Optional
from datetime import datetime
import json
import os


class ProgressModel:
    """Progress data model with persistent JSON storage"""
    
    def __init__(self):
        """Initialize with persistent progress data"""
        self._progress_file = os.path.join(
            os.path.dirname(os.path.dirname(os.path.dirname(__file__))),
            "data",
            "progress.json"
        )
        self._achievements_file = os.path.join(
            os.path.dirname(os.path.dirname(os.path.dirname(__file__))),
            "data",
            "achievements.json"
        )
        self._progress = self._load_progress()
        self._achievements = self._load_achievements()
    
    def _load_progress(self) -> Dict:
        """Load progress from JSON file"""
        try:
            os.makedirs(os.path.dirname(self._progress_file), exist_ok=True)
            if os.path.exists(self._progress_file):
                with open(self._progress_file, 'r') as f:
                    return json.load(f)
            return {}
        except Exception as e:
            print(f"Error loading progress: {e}")
            return {}
    
    def _save_progress(self):
        """Save progress to JSON file"""
        try:
            os.makedirs(os.path.dirname(self._progress_file), exist_ok=True)
            with open(self._progress_file, 'w') as f:
                json.dump(self._progress, f, indent=2)
        except Exception as e:
            print(f"Error saving progress: {e}")
    
    def _load_achievements(self) -> Dict:
        """Load achievements from JSON file"""
        try:
            os.makedirs(os.path.dirname(self._achievements_file), exist_ok=True)
            if os.path.exists(self._achievements_file):
                with open(self._achievements_file, 'r') as f:
                    return json.load(f)
            return {}
        except Exception as e:
            print(f"Error loading achievements: {e}")
            return {}
    
    def _save_achievements(self):
        """Save achievements to JSON file"""
        try:
            os.makedirs(os.path.dirname(self._achievements_file), exist_ok=True)
            with open(self._achievements_file, 'w') as f:
                json.dump(self._achievements, f, indent=2)
        except Exception as e:
            print(f"Error saving achievements: {e}")
    
    def get_user_progress(self, user_id: int) -> Dict:
        """Get progress for a specific user"""
        return self._progress.get(str(user_id), {})
    
    def get_module_progress(self, user_id: int, module: str) -> Optional[Dict]:
        """Get progress for a specific module"""
        user_progress = self.get_user_progress(user_id)
        return user_progress.get(module)
    
    def update_lesson_progress(self, user_id: int, lesson_id: int, score: float) -> bool:
        """Update progress for a specific lesson"""
        try:
            user_progress = self._progress.get(str(user_id), {})
            
            # Find which module this lesson belongs to
            from src.models.lesson_model import LessonModel
            lesson_model = LessonModel()
            lesson = lesson_model.get_lesson(lesson_id)
            if not lesson:
                return False
            
            module = lesson["module"]
            
            if module not in user_progress:
                user_progress[module] = {
                    "completed_lessons": 0,
                    "total_lessons": 26 if module == "alphabet" else 20 if module == "basic" else 15,
                    "last_lesson": "",
                    "started_at": datetime.now().isoformat(),
                    "last_activity": datetime.now().isoformat(),
                    "score": 0,
                    "attempts": 0
                }
            
            # Update progress
            user_progress[module]["completed_lessons"] += 1
            user_progress[module]["last_activity"] = datetime.now().isoformat()
            user_progress[module]["score"] = (user_progress[module]["score"] + score) / 2
            user_progress[module]["attempts"] += 1
            
            self._progress[str(user_id)] = user_progress
            self._save_progress()
            return True
        except Exception as e:
            print(f"Error updating progress: {e}")
            return False
    
    def get_progress_percentage(self, user_id: int, module: str) -> float:
        """Calculate progress percentage for a module"""
        progress = self.get_module_progress(user_id, module)
        if not progress:
            return 0.0
        
        total = progress.get("total_lessons", 1)
        completed = progress.get("completed_lessons", 0)
        
        return min(100.0, (completed / total) * 100)
    
    def get_user_achievements(self, user_id: int) -> List[Dict]:
        """Get achievements for a user"""
        return self._achievements.get(str(user_id), [])
    
    def unlock_achievement(self, user_id: int, achievement_id: str) -> bool:
        """Unlock an achievement for a user"""
        if str(user_id) not in self._achievements:
            self._achievements[str(user_id)] = []
        
        for achievement in self._achievements[str(user_id)]:
            if achievement["id"] == achievement_id:
                if not achievement.get("unlocked", False):
                    achievement["unlocked"] = True
                    achievement["unlocked_at"] = datetime.now().isoformat()
                    self._save_achievements()
                    return True
                return False
        
        # If achievement doesn't exist, create it
        achievement_names = {
            "alphabet_master": "Alphabet Master",
            "basic_master": "Basic Master", 
            "intermediate_master": "Intermediate Master",
            "practitioner": "Practitioner"
        }
        achievement = {
            "id": achievement_id,
            "name": achievement_names.get(achievement_id, achievement_id.replace("_", " ").title()),
            "description": f"Unlocked {achievement_names.get(achievement_id, achievement_id)}",
            "unlocked": True,
            "unlocked_at": datetime.now().isoformat()
        }
        self._achievements[str(user_id)].append(achievement)
        self._save_achievements()
        return True
    
    def get_learning_stats(self, user_id: int) -> Dict:
        """Get overall learning statistics"""
        user_progress = self.get_user_progress(user_id)
        
        total_lessons = 0
        completed_lessons = 0
        total_score = 0
        module_count = 0
        
        for module, data in user_progress.items():
            total_lessons += data.get("total_lessons", 0)
            completed_lessons += data.get("completed_lessons", 0)
            total_score += data.get("score", 0)
            module_count += 1
        
        return {
            "total_lessons": total_lessons,
            "completed_lessons": completed_lessons,
            "completion_rate": (completed_lessons / total_lessons * 100) if total_lessons > 0 else 0,
            "average_score": total_score / module_count if module_count > 0 else 0,
            "modules_attempted": module_count,
            "streak_days": self._calculate_streak(user_id)
        }
    
    def _calculate_streak(self, user_id: int) -> int:
        """Calculate learning streak in days (mock implementation)"""
        import random
        return random.randint(1, 10)