# src/models/classroom_model.py
"""
Classroom Model - Handles classroom and student data operations with persistent storage
"""

from typing import Dict, List, Optional, Any
import json
import os
from datetime import datetime


class ClassroomModel:
    """Classroom data model with persistent JSON storage"""
    
    def __init__(self):
        """Initialize with persistent classroom data"""
        # Get the project root directory
        self._data_dir = os.path.join(
            os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
            "data"
        )
        self._classrooms_file = os.path.join(self._data_dir, "classrooms.json")
        self._students_file = os.path.join(self._data_dir, "students.json")
        self._student_progress_file = os.path.join(self._data_dir, "student_progress.json")
        
        # Ensure data directory exists
        os.makedirs(self._data_dir, exist_ok=True)
        
        # Load data
        self._classrooms = self._load_data(self._classrooms_file, {})
        self._students = self._load_data(self._students_file, {})
        self._student_progress = self._load_data(self._student_progress_file, {})
        
        # If no classrooms exist, create a default one
        if not self._classrooms:
            print("No classrooms found. Creating default classroom...")
            self._create_default_classroom()
    
    def _create_default_classroom(self):
        """Create a default classroom for testing"""
        classroom = self.create_classroom(
            name="Grade 7 - Section A",
            grade_level="7",
            section="A",
            teacher_id=1
        )
        print(f"Created default classroom: {classroom['name']} with ID: {classroom['id']}")
        
        # Add some default students
        default_students = ["Marian Marchan", "John Doe", "Jane Smith", "Michael Cruz", "Sarah Santos"]
        for student_name in default_students:
            student = self.add_student(classroom["id"], student_name)
            if student:
                print(f"Added student: {student_name}")
        
        # Add some sample progress for students
        for student in self.get_students_by_classroom(classroom["id"]):
            # Initialize progress with module_progress structure
            if student["id"] not in self._student_progress:
                self._student_progress[student["id"]] = {
                    "module_progress": {
                        "alphabet": {"completed": 0},
                        "basic": {"completed": 0},
                        "intermediate": {"completed": 0}
                    },
                    "lessons_completed": [],
                    "total_score": 0,
                    "total_lessons": 0,
                    "last_activity": datetime.now().isoformat()
                }
            else:
                # Ensure module_progress exists
                if "module_progress" not in self._student_progress[student["id"]]:
                    self._student_progress[student["id"]]["module_progress"] = {
                        "alphabet": {"completed": 0},
                        "basic": {"completed": 0},
                        "intermediate": {"completed": 0}
                    }
                elif "alphabet" not in self._student_progress[student["id"]]["module_progress"]:
                    self._student_progress[student["id"]]["module_progress"]["alphabet"] = {"completed": 0}
                if "basic" not in self._student_progress[student["id"]]["module_progress"]:
                    self._student_progress[student["id"]]["module_progress"]["basic"] = {"completed": 0}
                if "intermediate" not in self._student_progress[student["id"]]["module_progress"]:
                    self._student_progress[student["id"]]["module_progress"]["intermediate"] = {"completed": 0}
        
        self._save_data(self._student_progress_file, self._student_progress)
        print(f"Default classroom setup complete with {len(default_students)} students")
    
    def _load_data(self, file_path: str, default: Any) -> Any:
        """Load data from JSON file"""
        try:
            if os.path.exists(file_path):
                with open(file_path, 'r', encoding='utf-8') as f:
                    return json.load(f)
            return default
        except Exception as e:
            print(f"Error loading data from {file_path}: {e}")
            return default
    
    def _save_data(self, file_path: str, data: Any):
        """Save data to JSON file"""
        try:
            # Ensure directory exists
            os.makedirs(os.path.dirname(file_path), exist_ok=True)
            with open(file_path, 'w', encoding='utf-8') as f:
                json.dump(data, f, indent=2, ensure_ascii=False)
        except Exception as e:
            print(f"Error saving data to {file_path}: {e}")
    
    def _get_next_id(self, data: Dict) -> int:
        """Get the next available ID"""
        if not data:
            return 1
        # Get all numeric keys
        ids = []
        for key in data.keys():
            try:
                ids.append(int(key))
            except (ValueError, TypeError):
                pass
        return max(ids) + 1 if ids else 1
    
    # ─── CLASSROOM OPERATIONS ───
    
    def create_classroom(self, name: str, grade_level: str, section: str, teacher_id: int) -> Dict:
        """Create a new classroom"""
        classroom_id = str(self._get_next_id(self._classrooms))
        
        classroom = {
            "id": classroom_id,
            "name": name,
            "grade_level": grade_level,
            "section": section,
            "teacher_id": teacher_id,
            "created_at": datetime.now().isoformat(),
            "students": []
        }
        
        self._classrooms[classroom_id] = classroom
        self._save_data(self._classrooms_file, self._classrooms)
        print(f"Created classroom with ID: {classroom_id}")
        return classroom
    
    def get_classrooms_by_teacher(self, teacher_id: int) -> List[Dict]:
        """Get all classrooms for a teacher"""
        result = []
        for cls in self._classrooms.values():
            if cls.get("teacher_id") == teacher_id:
                # Add student count
                cls_copy = cls.copy()
                cls_copy["student_count"] = len(cls.get("students", []))
                result.append(cls_copy)
        print(f"Found {len(result)} classrooms for teacher {teacher_id}")
        return result
    
    def get_classroom(self, classroom_id: str) -> Optional[Dict]:
        """Get a specific classroom by ID"""
        classroom_id = str(classroom_id)
        classroom = self._classrooms.get(classroom_id)
        if classroom:
            classroom = classroom.copy()
            classroom["student_count"] = len(classroom.get("students", []))
        return classroom
    
    def update_classroom(self, classroom_id: str, data: Dict) -> Optional[Dict]:
        """Update a classroom"""
        classroom_id = str(classroom_id)
        if classroom_id in self._classrooms:
            self._classrooms[classroom_id].update(data)
            self._save_data(self._classrooms_file, self._classrooms)
            return self._classrooms[classroom_id]
        return None
    
    def delete_classroom(self, classroom_id: str) -> bool:
        """Delete a classroom"""
        classroom_id = str(classroom_id)
        if classroom_id in self._classrooms:
            # Remove all students from this classroom
            for student_id in self._classrooms[classroom_id].get("students", []):
                if student_id in self._students:
                    del self._students[student_id]
            
            del self._classrooms[classroom_id]
            self._save_data(self._classrooms_file, self._classrooms)
            self._save_data(self._students_file, self._students)
            return True
        return False
    
    # ─── STUDENT OPERATIONS ───
    
    def add_student(self, classroom_id: str, name: str, student_id: str = None) -> Optional[Dict]:
        """Add a student to a classroom"""
        classroom_id = str(classroom_id)
        if classroom_id not in self._classrooms:
            print(f"Classroom {classroom_id} not found")
            return None
        
        # Generate student ID if not provided
        if not student_id:
            student_id = str(self._get_next_id(self._students))
        
        student = {
            "id": student_id,
            "name": name,
            "classroom_id": classroom_id,
            "enrolled_at": datetime.now().isoformat(),
            "is_active": True,
            "performance": {
                "total_lessons_completed": 0,
                "average_score": 0,
                "modules_completed": [],
                "last_activity": None
            }
        }
        
        self._students[student_id] = student
        
        # Add student to classroom
        if classroom_id in self._classrooms:
            if student_id not in self._classrooms[classroom_id].get("students", []):
                if "students" not in self._classrooms[classroom_id]:
                    self._classrooms[classroom_id]["students"] = []
                self._classrooms[classroom_id]["students"].append(student_id)
        
        # Initialize progress for student
        self._student_progress[student_id] = {
            "module_progress": {
                "alphabet": {"completed": 0},
                "basic": {"completed": 0},
                "intermediate": {"completed": 0}
            },
            "lessons_completed": [],
            "total_score": 0,
            "total_lessons": 0,
            "last_activity": datetime.now().isoformat()
        }
        
        self._save_data(self._students_file, self._students)
        self._save_data(self._classrooms_file, self._classrooms)
        self._save_data(self._student_progress_file, self._student_progress)
        print(f"Added student {name} to classroom {classroom_id}")
        return student
    
    def get_students_by_classroom(self, classroom_id: str) -> List[Dict]:
        """Get all students in a classroom"""
        classroom_id = str(classroom_id)
        classroom = self.get_classroom(classroom_id)
        if not classroom:
            print(f"Classroom {classroom_id} not found")
            return []
        
        students = []
        for student_id in classroom.get("students", []):
            if student_id in self._students:
                student = self._students[student_id].copy()
                # Add progress data
                student["progress"] = self.get_student_progress(student_id)
                students.append(student)
        
        print(f"Found {len(students)} students in classroom {classroom_id}")
        return students
    
    def get_student(self, student_id: str) -> Optional[Dict]:
        """Get a specific student by ID"""
        student_id = str(student_id)
        student = self._students.get(student_id)
        if student:
            student = student.copy()
            student["progress"] = self.get_student_progress(student_id)
        return student
    
    def update_student(self, student_id: str, data: Dict) -> Optional[Dict]:
        """Update a student's data (specifically for progress tracking)"""
        student_id = str(student_id)
        if student_id not in self._students:
            print(f"Student {student_id} not found")
            return None
        
        # Update progress in _student_progress
        if student_id not in self._student_progress:
            self._student_progress[student_id] = {
                "module_progress": {
                    "alphabet": {"completed": 0},
                    "basic": {"completed": 0},
                    "intermediate": {"completed": 0}
                },
                "lessons_completed": [],
                "total_score": 0,
                "total_lessons": 0,
                "last_activity": datetime.now().isoformat()
            }
        
        # Update specific progress fields
        for key, value in data.items():
            if key == "alphabet_completed":
                if "module_progress" not in self._student_progress[student_id]:
                    self._student_progress[student_id]["module_progress"] = {}
                if "alphabet" not in self._student_progress[student_id]["module_progress"]:
                    self._student_progress[student_id]["module_progress"]["alphabet"] = {}
                self._student_progress[student_id]["module_progress"]["alphabet"]["completed"] = value
            elif key == "basic_completed":
                if "module_progress" not in self._student_progress[student_id]:
                    self._student_progress[student_id]["module_progress"] = {}
                if "basic" not in self._student_progress[student_id]["module_progress"]:
                    self._student_progress[student_id]["module_progress"]["basic"] = {}
                self._student_progress[student_id]["module_progress"]["basic"]["completed"] = value
            elif key == "intermediate_completed":
                if "module_progress" not in self._student_progress[student_id]:
                    self._student_progress[student_id]["module_progress"] = {}
                if "intermediate" not in self._student_progress[student_id]["module_progress"]:
                    self._student_progress[student_id]["module_progress"]["intermediate"] = {}
                self._student_progress[student_id]["module_progress"]["intermediate"]["completed"] = value
        
        # Update last activity
        self._student_progress[student_id]["last_activity"] = datetime.now().isoformat()
        
        # Update student performance summary
        student = self._students[student_id]
        progress = self._student_progress[student_id]
        
        # Calculate total lessons completed
        total_lessons = 0
        for module in progress.get("module_progress", {}).values():
            total_lessons += module.get("completed", 0)
        
        student["performance"]["total_lessons_completed"] = total_lessons
        student["performance"]["last_activity"] = progress["last_activity"]
        
        self._save_data(self._student_progress_file, self._student_progress)
        self._save_data(self._students_file, self._students)
        
        print(f"Updated student {student_id} with data: {data}")
        return self._students[student_id]
    
    def remove_student(self, student_id: str) -> bool:
        """Remove a student"""
        student_id = str(student_id)
        if student_id in self._students:
            classroom_id = self._students[student_id].get("classroom_id")
            if classroom_id in self._classrooms:
                # Remove from classroom
                if student_id in self._classrooms[classroom_id].get("students", []):
                    self._classrooms[classroom_id]["students"].remove(student_id)
                    self._save_data(self._classrooms_file, self._classrooms)
            
            # Remove student data
            del self._students[student_id]
            if student_id in self._student_progress:
                del self._student_progress[student_id]
            
            self._save_data(self._students_file, self._students)
            self._save_data(self._student_progress_file, self._student_progress)
            return True
        return False
    
    # ─── STUDENT PROGRESS OPERATIONS ───
    
    def update_student_progress(self, student_id: str, lesson_id: str, score: float, module: str) -> bool:
        """Update a student's progress for a lesson"""
        student_id = str(student_id)
        if student_id not in self._students:
            print(f"Student {student_id} not found")
            return False
        
        if student_id not in self._student_progress:
            self._student_progress[student_id] = {
                "module_progress": {
                    "alphabet": {"completed": 0},
                    "basic": {"completed": 0},
                    "intermediate": {"completed": 0}
                },
                "lessons_completed": [],
                "total_score": 0,
                "total_lessons": 0,
                "last_activity": datetime.now().isoformat()
            }
        
        progress = self._student_progress[student_id]
        
        # Ensure module_progress exists
        if "module_progress" not in progress:
            progress["module_progress"] = {
                "alphabet": {"completed": 0},
                "basic": {"completed": 0},
                "intermediate": {"completed": 0}
            }
        
        # Add lesson to completed if not already
        if "lessons_completed" not in progress:
            progress["lessons_completed"] = []
        
        if lesson_id not in progress["lessons_completed"]:
            progress["lessons_completed"].append(lesson_id)
            progress["total_lessons"] += 1
        
        # Update module progress
        if module not in progress["module_progress"]:
            progress["module_progress"][module] = {
                "completed": 0,
                "total": 0,
                "score": 0
            }
        
        # Check if we're incrementing the completed count
        # This is handled by the update_student method now
        
        progress["last_activity"] = datetime.now().isoformat()
        
        # Update student performance summary
        student = self._students[student_id]
        student["performance"]["total_lessons_completed"] = progress["total_lessons"]
        student["performance"]["last_activity"] = progress["last_activity"]
        
        self._save_data(self._student_progress_file, self._student_progress)
        self._save_data(self._students_file, self._students)
        return True
    
    def get_student_progress(self, student_id: str) -> Dict:
        """Get progress for a specific student"""
        student_id = str(student_id)
        if student_id in self._student_progress:
            # Ensure module_progress structure exists
            progress = self._student_progress[student_id].copy()
            if "module_progress" not in progress:
                progress["module_progress"] = {
                    "alphabet": {"completed": 0},
                    "basic": {"completed": 0},
                    "intermediate": {"completed": 0}
                }
            else:
                # Ensure all modules exist
                for module in ["alphabet", "basic", "intermediate"]:
                    if module not in progress["module_progress"]:
                        progress["module_progress"][module] = {"completed": 0}
            return progress
        return {
            "module_progress": {
                "alphabet": {"completed": 0},
                "basic": {"completed": 0},
                "intermediate": {"completed": 0}
            },
            "lessons_completed": [],
            "total_score": 0,
            "total_lessons": 0,
            "last_activity": None
        }
    
    def get_classroom_progress_summary(self, classroom_id: str) -> Dict:
        """Get progress summary for an entire classroom"""
        classroom_id = str(classroom_id)
        students = self.get_students_by_classroom(classroom_id)
        
        total_students = len(students)
        total_lessons_completed = 0
        total_score = 0
        active_students = 0
        
        for student in students:
            progress = student.get("progress", {})
            if progress.get("total_lessons", 0) > 0:
                active_students += 1
                total_lessons_completed += progress.get("total_lessons", 0)
                total_score += progress.get("total_score", 0)
        
        return {
            "total_students": total_students,
            "active_students": active_students,
            "total_lessons_completed": total_lessons_completed,
            "average_score": total_score / active_students if active_students > 0 else 0,
            "completion_rate": (active_students / total_students * 100) if total_students > 0 else 0
        }
    
    def get_student_ranking(self, classroom_id: str) -> List[Dict]:
        """Get ranking of students in a classroom by performance"""
        students = self.get_students_by_classroom(classroom_id)
        
        ranked = []
        for student in students:
            progress = student.get("progress", {})
            ranked.append({
                "id": student["id"],
                "name": student["name"],
                "total_lessons": progress.get("total_lessons", 0),
                "average_score": progress.get("total_score", 0),
                "last_activity": progress.get("last_activity")
            })
        
        # Sort by total lessons and average score
        ranked.sort(key=lambda x: (x["total_lessons"], x["average_score"]), reverse=True)
        return ranked