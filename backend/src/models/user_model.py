# src/models/user_model.py
"""
User Model - Handles user data operations with persistent storage
"""

from typing import Optional, Dict, List
import json
import os
from datetime import datetime


class UserModel:
    """User data model with persistent JSON storage"""
    
    def __init__(self):
        """Initialize with persistent user data"""
        self._users_file = os.path.join(
            os.path.dirname(os.path.dirname(os.path.dirname(__file__))),
            "data",
            "users.json"
        )
        self._users = self._load_users()
        self._current_user = None
    
    def _load_users(self) -> List[Dict]:
        """Load users from JSON file"""
        try:
            # Create data directory if it doesn't exist
            os.makedirs(os.path.dirname(self._users_file), exist_ok=True)
            
            if os.path.exists(self._users_file):
                with open(self._users_file, 'r') as f:
                    users = json.load(f)
                    return users
            else:
                # Initialize with default teacher user
                default_users = [
                    {
                        "id": 1,
                        "username": "yuki",
                        "password": "1234",
                        "email": "yuki@school.edu",
                        "role": "teacher",
                        "created_at": "2026-01-01T10:00:00",
                        "last_login": None,
                        "preferences": {
                            "language": "Filipino",
                            "theme": "light",
                            "notification": True
                        }
                    }
                ]
                self._save_users(default_users)
                return default_users
        except Exception as e:
            print(f"Error loading users: {e}")
            # Return default teacher user if loading fails
            return [
                {
                    "id": 1,
                    "username": "yuki",
                    "password": "1234",
                    "email": "yuki@school.edu",
                    "role": "teacher",
                    "created_at": "2026-01-01T10:00:00",
                    "last_login": None,
                    "preferences": {
                        "language": "Filipino",
                        "theme": "light",
                        "notification": True
                    }
                }
            ]
    
    def _save_users(self, users: List[Dict]):
        """Save users to JSON file"""
        try:
            os.makedirs(os.path.dirname(self._users_file), exist_ok=True)
            with open(self._users_file, 'w') as f:
                json.dump(users, f, indent=2)
        except Exception as e:
            print(f"Error saving users: {e}")
    
    def _get_next_id(self) -> int:
        """Get the next available user ID"""
        if not self._users:
            return 1
        return max(user["id"] for user in self._users) + 1
    
    def find_by_username(self, username: str) -> Optional[Dict]:
        """Find a user by username"""
        for user in self._users:
            if user["username"].lower() == username.lower():
                return user.copy()
        return None
    
    def find_by_id(self, user_id: int) -> Optional[Dict]:
        """Find a user by ID"""
        for user in self._users:
            if user["id"] == user_id:
                return user.copy()
        return None
    
    def create_user(self, username: str, password: str, email: str, role: str = "teacher") -> Optional[Dict]:
        """Create a new user"""
        if self.find_by_username(username):
            return None
        
        new_user = {
            "id": self._get_next_id(),
            "username": username,
            "password": password,
            "email": email,
            "role": role,
            "created_at": datetime.now().isoformat(),
            "last_login": None,
            "preferences": {
                "language": "Filipino",
                "theme": "light",
                "notification": True
            }
        }
        self._users.append(new_user)
        self._save_users(self._users)
        return new_user.copy()
    
    def update_last_login(self, username: str):
        """Update user's last login time"""
        for user in self._users:
            if user["username"].lower() == username.lower():
                user["last_login"] = datetime.now().isoformat()
                self._save_users(self._users)
                break
    
    def validate_credentials(self, username: str, password: str) -> Optional[Dict]:
        """Validate user credentials"""
        user = self.find_by_username(username)
        if user and user["password"] == password:
            self.update_last_login(username)
            return user
        return None
    
    def get_all_users(self) -> List[Dict]:
        """Get all users"""
        return [user.copy() for user in self._users]
    
    def delete_user(self, user_id: int) -> bool:
        """Delete a user"""
        for i, user in enumerate(self._users):
            if user["id"] == user_id:
                self._users.pop(i)
                self._save_users(self._users)
                return True
        return False
    
    def update_user(self, user_id: int, data: Dict) -> Optional[Dict]:
        """Update user information"""
        for user in self._users:
            if user["id"] == user_id:
                user.update(data)
                self._save_users(self._users)
                return user.copy()
        return None