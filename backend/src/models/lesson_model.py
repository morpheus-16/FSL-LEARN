"""
Lesson Model - Handles lesson data operations
"""

from typing import Dict, List, Optional
from datetime import datetime


class LessonModel:
    """Lesson data model with mock data"""
    
    def __init__(self):
        """Initialize with mock lesson data"""
        self._lessons = self._initialize_mock_lessons()
        self._modules = {
            "alphabet": "Alphabet Module",
            "basic": "Basic Module", 
            "intermediate": "Intermediate Module"
        }
    
    def _initialize_mock_lessons(self) -> List[Dict]:
        """Initialize mock lesson data"""
        lessons = []
        
        # Alphabet module lessons (A-Z)
        alphabet_letters = [
            "A", "B", "C", "D", "E", "F", "G", "H", "I", "J",
            "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T",
            "U", "V", "W", "X", "Y", "Z"
        ]
        
        for i, letter in enumerate(alphabet_letters, 1):
            lessons.append({
                "id": i,
                "module": "alphabet",
                "title": f"Letter {letter}",
                "description": f"Learn the FSL sign for letter {letter}",
                "icon": letter,
                "difficulty": 1,
                "order": i,
                "created_at": "2024-01-01T00:00:00",
                "exercises": [
                    {
                        "id": f"ex_{i}_1",
                        "type": "video",
                        "title": f"Watch the sign for {letter}",
                        "content": f"Demonstration video for letter {letter}"
                    },
                    {
                        "id": f"ex_{i}_2",
                        "type": "practice",
                        "title": f"Practice signing {letter}",
                        "content": f"Practice making the sign for {letter}"
                    }
                ]
            })
        
        # Basic module lessons
        basic_lessons = [
            ("Hello", "Learn the sign for greeting", 1),
            ("Thank You", "Learn the sign for expressing gratitude", 1),
            ("Please", "Learn the sign for making requests", 1),
            ("Yes", "Learn the sign for agreement", 1),
            ("No", "Learn the sign for disagreement", 1),
            ("Help", "Learn the sign for assistance", 2),
            ("Good", "Learn the sign for positive", 2),
            ("Bad", "Learn the sign for negative", 2),
            ("Love", "Learn the sign for love", 2),
            ("Friend", "Learn the sign for friend", 2)
        ]
        
        for i, (title, desc, diff) in enumerate(basic_lessons, len(lessons) + 1):
            lessons.append({
                "id": i,
                "module": "basic",
                "title": title,
                "description": desc,
                "icon": "👋",
                "difficulty": diff,
                "order": i - len(alphabet_letters),
                "created_at": "2024-02-01T00:00:00",
                "exercises": [
                    {
                        "id": f"ex_{i}_1",
                        "type": "video",
                        "title": f"Watch the sign for {title}",
                        "content": f"Demonstration video for {title}"
                    },
                    {
                        "id": f"ex_{i}_2",
                        "type": "practice",
                        "title": f"Practice signing {title}",
                        "content": f"Practice making the sign for {title}"
                    }
                ]
            })
        
        # Intermediate module lessons
        intermediate_lessons = [
            ("How are you?", "Learn to ask about well-being", 2),
            ("I am fine", "Learn to respond about well-being", 2),
            ("What is your name?", "Learn to ask for names", 2),
            ("My name is...", "Learn to introduce yourself", 2),
            ("Where is...", "Learn to ask for locations", 3),
            ("I need help", "Learn to ask for assistance", 3),
            ("Thank you very much", "Express deep gratitude", 3)
        ]
        
        for i, (title, desc, diff) in enumerate(intermediate_lessons, len(lessons) + 1):
            lessons.append({
                "id": i,
                "module": "intermediate",
                "title": title,
                "description": desc,
                "icon": "📚",
                "difficulty": diff,
                "order": i - len(basic_lessons) - len(alphabet_letters),
                "created_at": "2024-03-01T00:00:00",
                "exercises": [
                    {
                        "id": f"ex_{i}_1",
                        "type": "video",
                        "title": f"Watch the sign for {title}",
                        "content": f"Demonstration video for {title}"
                    },
                    {
                        "id": f"ex_{i}_2",
                        "type": "practice",
                        "title": f"Practice signing {title}",
                        "content": f"Practice making the sign for {title}"
                    }
                ]
            })
        
        return lessons
    
    def get_module_lessons(self, module: str) -> List[Dict]:
        """Get lessons for a specific module"""
        return [
            lesson.copy() for lesson in self._lessons
            if lesson["module"] == module
        ]
    
    def get_lesson(self, lesson_id: int) -> Optional[Dict]:
        """Get a specific lesson by ID"""
        for lesson in self._lessons:
            if lesson["id"] == lesson_id:
                return lesson.copy()
        return None
    
    def get_all_modules(self) -> Dict[str, str]:
        """Get all available modules"""
        return self._modules.copy()
    
    def get_lesson_count(self, module: Optional[str] = None) -> int:
        """Get total lesson count"""
        if module:
            return len(self.get_module_lessons(module))
        return len(self._lessons)
    
    def search_lessons(self, query: str) -> List[Dict]:
        """Search for lessons by title or description"""
        query = query.lower()
        results = []
        for lesson in self._lessons:
            if query in lesson["title"].lower() or query in lesson["description"].lower():
                results.append(lesson.copy())
        return results