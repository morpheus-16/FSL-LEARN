# src/controllers/speech_controller.py
"""
Speech Controller - Complete Working Version
"""

import threading
import queue
import cv2
import time
import numpy as np
import mediapipe as mp
from typing import Optional, Tuple, List
from datetime import datetime
import os
import joblib
from collections import deque


class SpeechController:
    """Speech controller with landmark stabilization"""
    
    def __init__(self, model_name='random_forest', model_dir='models', 
                 confidence_threshold=0.4, smoothing=3):
        """Initialize the speech controller"""
        self.confidence_threshold = confidence_threshold
        self.smoothing = smoothing
        self.is_running = False
        self.cap = None
        self.flip = True
        self.mode = "Letters"
        
        # MediaPipe setup
        self.mp_hands = mp.solutions.hands
        self.hands = self.mp_hands.Hands(
            static_image_mode=False,
            max_num_hands=1,
            min_detection_confidence=0.7,
            min_tracking_confidence=0.7,
            model_complexity=1
        )
        self.mp_drawing = mp.solutions.drawing_utils
        self.mp_drawing_styles = mp.solutions.drawing_styles
        
        # ─── LANDMARK STABILIZATION ───
        self.landmark_buffer = deque(maxlen=10)
        self.stabilized_landmarks = None
        self.stabilization_strength = 0.7
        
        # Mode filtering (must be defined before load_model)
        self.letter_labels = set([chr(i) for i in range(ord('A'), ord('Z') + 1)])
        self.word_labels = set(["hello", "thank_you", "please", "yes", "no", 
                                "help", "good", "love", "friend", "family"])
        
        # Model
        self.model = None
        self.label_encoder = None
        self.model_name = model_name
        self.load_model(model_name, model_dir)
        
        # State
        self.current_prediction = ""
        self.current_confidence = 0.0
        self.sentence_words = []
        self.frame_queue = queue.Queue(maxsize=2)
        
        # Static detection
        self.static_prediction = ""
        self.static_confidence = 0.0
        self.last_static_sign = ""
        self.static_hold_count = 0
        self.static_hold_threshold = 10
        self.prediction_history = deque(maxlen=smoothing)
        
        # Motion detection
        self.motion_detected = False
        self.motion_sequence = []
        self.motion_history = deque(maxlen=15)
        self.movement_threshold = 0.03
        self.motion_sequence_threshold = 8
        
        # History
        self._history = []
        
        # FPS
        self.fps = 0
        self.frame_count = 0
        self.start_time = time.time()
        
        print(f"[SpeechController] Initialized")
        print(f"   Model: {model_name}")
        print(f"   Mode: {self.mode}")
        print(f"   Landmark stabilization: ON")
    
    # ─── CRITICAL: THIS METHOD WAS MISSING ───
    def _extract_landmarks(self, frame):
        """
        Extract landmarks from frame
        THIS METHOD MUST EXIST!
        """
        frame_rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        results = self.hands.process(frame_rgb)
        
        if not results.multi_hand_landmarks:
            return None, None
        
        landmarks = results.multi_hand_landmarks[0]
        landmark_points = []
        
        for lm in landmarks.landmark:
            landmark_points.extend([lm.x, lm.y, lm.z])
        
        return np.array(landmark_points, dtype=np.float32), landmarks
    
    def load_model(self, model_name: str, model_dir: str = "models") -> bool:
        """Load the trained model"""
        model_path = os.path.join(model_dir, f'{model_name}_model.pkl')
        encoder_path = os.path.join(model_dir, f'{model_name}_encoder.pkl')
        
        try:
            if os.path.exists(model_path) and os.path.exists(encoder_path):
                self.model = joblib.load(model_path)
                self.label_encoder = joblib.load(encoder_path)
                self.model_name = model_name
                
                for label in self.label_encoder.classes_:
                    if label not in self.letter_labels:
                        self.word_labels.add(label)
                
                print(f"  Model loaded: {len(self.label_encoder.classes_)} signs")
                return True
            else:
                print(f"  Model not found")
                return False
        except Exception as e:
            print(f"  Error loading model: {e}")
            return False
    
    def start_camera(self, camera_id=0) -> bool:
        """Start the camera"""
        if self.is_running:
            return True
        
        if not self.model:
            print("No model loaded.")
            return False
        
        try:
            self.cap = cv2.VideoCapture(camera_id)
            if not self.cap.isOpened():
                return False
            
            self.cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
            self.cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
            self.cap.set(cv2.CAP_PROP_FPS, 30)
            
            self.is_running = True
            self.camera_thread = threading.Thread(target=self._camera_loop, daemon=True)
            self.camera_thread.start()
            return True
        except Exception as e:
            print(f"Error starting camera: {e}")
            return False
    
    def stop_camera(self) -> bool:
        """Stop the camera"""
        self.is_running = False
        
        if self.cap:
            try:
                self.cap.release()
            except:
                pass
            self.cap = None
        
        self.current_prediction = ""
        self.current_confidence = 0.0
        self.static_prediction = ""
        self.static_confidence = 0.0
        self.motion_detected = False
        self.motion_sequence = []
        self.landmark_buffer.clear()
        
        return True
    
    def _camera_loop(self):
        """Main camera processing loop"""
        while self.is_running and self.cap is not None:
            try:
                ret, frame = self.cap.read()
                if not ret:
                    break
                
                if self.flip:
                    frame = cv2.flip(frame, 1)
                
                processed_frame = self._process_frame(frame)
                try:
                    self.frame_queue.put_nowait(processed_frame)
                except queue.Full:
                    pass
                
                self._update_fps()
                time.sleep(0.01)
                
            except Exception as e:
                print(f"Camera loop error: {e}")
                time.sleep(0.1)
    
    def _process_frame(self, frame):
        """Process a single frame with landmark stabilization"""
        display_frame = frame.copy()
        
        # ─── EXTRACT LANDMARKS ───
        landmarks, landmark_obj = self._extract_landmarks(frame)
        
        if landmarks is not None:
            # Stabilize landmarks
            stabilized = self._stabilize_landmarks(landmarks)
            
            if stabilized is not None:
                # Draw stabilized landmarks
                self._draw_stabilized_landmarks(display_frame, stabilized)
                
                # Static detection
                self._detect_static(stabilized)
                self._detect_motion(stabilized, display_frame)
                self._update_current_prediction()
                
        else:
            cv2.putText(display_frame, "No hand detected", (10, 120),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 0, 255), 2)
            self.static_hold_count = 0
            self.last_static_sign = ""
            self.motion_detected = False
            self.landmark_buffer.clear()
        
        # Draw UI
        self._draw_ui(display_frame)
        
        return display_frame
    
    def _stabilize_landmarks(self, landmarks):
        """
        Stabilize landmarks using exponential smoothing
        """
        if landmarks is None or landmarks.shape[0] != 63:
            return None
        
        self.landmark_buffer.append(landmarks)
        
        if len(self.landmark_buffer) < 3:
            return landmarks
        
        if self.stabilized_landmarks is None:
            self.stabilized_landmarks = landmarks.copy()
        else:
            alpha = self.stabilization_strength
            self.stabilized_landmarks = alpha * self.stabilized_landmarks + (1 - alpha) * landmarks
        
        return self.stabilized_landmarks.copy()
    
    def _draw_stabilized_landmarks(self, frame, landmarks):
        """
        Draw stabilized landmarks on frame
        """
        if landmarks is None:
            return
        
        h, w = frame.shape[:2]
        
        connections = [
            (0, 1), (1, 2), (2, 3), (3, 4),
            (0, 5), (5, 6), (6, 7), (7, 8),
            (0, 9), (9, 10), (10, 11), (11, 12),
            (0, 13), (13, 14), (14, 15), (15, 16),
            (0, 17), (17, 18), (18, 19), (19, 20),
            (5, 9), (9, 13), (13, 17)
        ]
        
        points = []
        for i in range(21):
            x = int(landmarks[i*3] * w)
            y = int(landmarks[i*3 + 1] * h)
            points.append((x, y))
        
        # Draw connections
        for connection in connections:
            if connection[0] < len(points) and connection[1] < len(points):
                cv2.line(frame, points[connection[0]], points[connection[1]], (0, 255, 0), 2)
        
        # Draw points
        for i, (x, y) in enumerate(points):
            cv2.circle(frame, (x, y), 4, (0, 0, 255), -1)
            cv2.circle(frame, (x, y), 2, (255, 255, 255), -1)
    
    def _detect_static(self, landmarks):
        """Static detection"""
        if landmarks.shape[0] != 63:
            return
        
        try:
            data = landmarks.reshape(1, -1)
            pred_proba = self.model.predict_proba(data)[0]
            indices = np.argsort(pred_proba)[::-1]
            
            best_label = None
            best_conf = 0.0
            
            for idx in indices[:15]:
                label = self.label_encoder.inverse_transform([idx])[0]
                conf = pred_proba[idx]
                
                if self.mode == "Letters":
                    if label in self.letter_labels:
                        best_label = label
                        best_conf = conf
                        break
                else:
                    if label not in self.letter_labels:
                        best_label = label
                        best_conf = conf
                        break
            
            if best_label is not None and best_conf >= self.confidence_threshold:
                self.prediction_history.append((best_label, best_conf))
                
                if len(self.prediction_history) >= self.smoothing:
                    labels = [p[0] for p in self.prediction_history]
                    most_common = max(set(labels), key=labels.count)
                    confs = [p[1] for p in self.prediction_history if p[0] == most_common]
                    avg_conf = sum(confs) / len(confs) if confs else 0
                    
                    self.static_prediction = most_common
                    self.static_confidence = avg_conf
                    self._handle_static_hold(most_common)
            else:
                self.static_prediction = ""
                self.static_confidence = 0.0
                self.static_hold_count = 0
                self.last_static_sign = ""
                
        except Exception as e:
            pass
    
    def _handle_static_hold(self, sign):
        """Handle static hold"""
        if sign == self.last_static_sign:
            self.static_hold_count += 1
        else:
            self.static_hold_count = 1
            self.last_static_sign = sign
        
        if self.static_hold_count >= self.static_hold_threshold:
            if not self.sentence_words or self.sentence_words[-1] != sign:
                self.sentence_words.append(sign)
                print(f"[SpeechController] Added: {sign}")
                self._add_history(f"Added: {sign}")
            self.static_hold_count = 0
    
    def _detect_motion(self, landmarks, display_frame):
        """Motion detection"""
        if landmarks is None:
            return
        
        self.motion_history.append(landmarks)
        
        if len(self.motion_history) < 3:
            return
        
        recent = list(self.motion_history)[-3:]
        avg = np.mean(recent, axis=0)
        diff = landmarks - avg
        movement = np.mean(np.abs(diff))
        
        is_moving = movement > self.movement_threshold
        
        if is_moving:
            self.motion_detected = True
            self.motion_sequence.append(landmarks.copy())
        else:
            if self.motion_detected and len(self.motion_sequence) >= self.motion_sequence_threshold:
                self._process_motion_sequence()
                self.motion_sequence = []
                self.motion_detected = False
            elif self.motion_detected:
                self.motion_sequence = []
                self.motion_detected = False
    
    def _process_motion_sequence(self):
        """Process motion sequence"""
        if len(self.motion_sequence) < self.motion_sequence_threshold:
            return
        
        try:
            predictions = []
            step = max(1, len(self.motion_sequence) // 8)
            sampled_frames = self.motion_sequence[::step]
            
            for landmarks in sampled_frames:
                if landmarks.shape[0] == 63:
                    try:
                        data = landmarks.reshape(1, -1)
                        pred_proba = self.model.predict_proba(data)[0]
                        indices = np.argsort(pred_proba)[::-1]
                        
                        for idx in indices[:10]:
                            label = self.label_encoder.inverse_transform([idx])[0]
                            conf = pred_proba[idx]
                            
                            if conf > 0.3:
                                if self.mode == "Letters":
                                    if label in self.letter_labels:
                                        predictions.append(label)
                                        break
                                else:
                                    if label not in self.letter_labels:
                                        predictions.append(label)
                                        break
                    except:
                        continue
            
            if predictions:
                from collections import Counter
                most_common = Counter(predictions).most_common(1)[0][0]
                
                if most_common and (not self.sentence_words or self.sentence_words[-1] != most_common):
                    self.sentence_words.append(most_common)
                    print(f"[SpeechController] Added (motion): {most_common}")
                    self._add_history(f"Added (motion): {most_common}")
                    
        except Exception as e:
            print(f"Motion processing error: {e}")
    
    def _update_current_prediction(self):
        """Update current prediction"""
        if self.static_prediction:
            self.current_prediction = self.static_prediction
            self.current_confidence = self.static_confidence
        elif self.motion_detected:
            self.current_prediction = "🔄 Moving..."
            self.current_confidence = 0.0
        else:
            self.current_prediction = ""
            self.current_confidence = 0.0
    
    def _draw_ui(self, frame):
        """Draw UI elements on frame"""
        height, width = frame.shape[:2]
        
        # Mode display
        if self.mode == "Letters":
            mode_text = "LETTERS MODE"
            mode_color = (0, 255, 150)
        else:
            mode_text = "WORDS MODE"
            mode_color = (0, 200, 255)
        
        cv2.putText(frame, mode_text, (10, 30),
                   cv2.FONT_HERSHEY_SIMPLEX, 0.7, mode_color, 2)
        
        status_text = "📷 STATIC + 🔄 MOTION"
        cv2.putText(frame, status_text, (10, 58),
                   cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 0), 1)
        
        # Static hold progress
        if self.static_hold_count > 0 and self.static_hold_count < self.static_hold_threshold:
            progress = self.static_hold_count / self.static_hold_threshold
            bar_width = 150
            bar_x = 10
            bar_y = 75
            
            cv2.rectangle(frame, (bar_x, bar_y), (bar_x + bar_width, bar_y + 10), 
                         (50, 50, 50), -1)
            cv2.rectangle(frame, (bar_x, bar_y), 
                         (bar_x + int(bar_width * progress), bar_y + 10), 
                         (0, 255, 0), -1)
            cv2.putText(frame, "HOLDING...", (bar_x + 5, bar_y + 9),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.4, (255, 255, 255), 1)
        
        # Stability indicator
        stability_text = f"Stabilization: {int(self.stabilization_strength * 100)}%"
        cv2.putText(frame, stability_text, (width - 200, 30),
                   cv2.FONT_HERSHEY_SIMPLEX, 0.5, (100, 200, 255), 1)
        
        # Current sign
        if self.current_prediction and self.current_prediction != "🔄 Moving...":
            if self.mode == "Letters":
                is_valid = self.current_prediction in self.letter_labels
            else:
                is_valid = self.current_prediction not in self.letter_labels
            
            color = (0, 255, 0) if is_valid else (0, 0, 255)
            
            cv2.rectangle(frame, (10, 95), (350, 155), (0, 0, 0), -1)
            cv2.rectangle(frame, (10, 95), (350, 155), color, 2)
            
            text = f"Sign: {self.current_prediction}"
            conf_text = f"Conf: {self.current_confidence*100:.1f}%"
            
            cv2.putText(frame, text, (20, 120),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.7, color, 2)
            cv2.putText(frame, conf_text, (20, 145),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 1)
            
            if not is_valid:
                cv2.putText(frame, "🚫 BLOCKED", (250, 145),
                           cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0, 0, 255), 1)
        
        # Sentence at bottom
        sentence = self.get_sentence()
        if sentence:
            cv2.rectangle(frame, (10, height - 40), (width - 10, height - 10), (0, 0, 0), -1)
            cv2.putText(frame, f"📝 {sentence}", (20, height - 15),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.6, (255, 255, 0), 2)
        else:
            cv2.rectangle(frame, (10, height - 40), (width - 10, height - 10), (0, 0, 0), -1)
            cv2.putText(frame, "👆 Make signs, then click Speak!", (20, height - 15),
                       cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 1)
        
        word_count = len(self.sentence_words)
        cv2.putText(frame, f"Words: {word_count}", (width - 150, 30),
                   cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 1)
    
    def _update_fps(self):
        """Update FPS"""
        self.frame_count += 1
        if self.frame_count % 30 == 0:
            self.fps = 30 / (time.time() - self.start_time)
            self.start_time = time.time()
    
    def get_annotated_frame(self):
        """Get latest frame"""
        try:
            return self.frame_queue.get_nowait()
        except queue.Empty:
            return None
    
    def get_current_prediction(self) -> Tuple[str, float]:
        """Get current prediction"""
        return self.current_prediction, self.current_confidence
    
    def get_sentence(self) -> str:
        """Get sentence"""
        return " ".join(self.sentence_words)
    
    def speak_sentence(self) -> str:
        """Speak the sentence"""
        sentence = self.get_sentence()
        if not sentence:
            print("Nothing to speak")
            return ""
        
        print(f"Speaking: {sentence}")
        
        try:
            import pyttsx3
            engine = pyttsx3.init()
            engine.setProperty('rate', 150)
            engine.setProperty('volume', 1.0)
            engine.say(sentence)
            engine.runAndWait()
            engine.stop()
            print("✅ Speaking finished")
            return sentence
        except Exception as e:
            print(f"❌ TTS error: {e}")
            
        try:
            import win32com.client
            speaker = win32com.client.Dispatch("SAPI.SpVoice")
            speaker.Speak(sentence)
            print("✅ Speaking finished (win32com)")
            return sentence
        except:
            pass
        
        return sentence
    
    def _add_history(self, text: str):
        """Add to history"""
        ts = datetime.now().strftime("%H:%M")
        self._history.append(f"[{ts}] {text}")
        if len(self._history) > 50:
            self._history.pop(0)
    
    def get_history(self) -> List[str]:
        """Get history"""
        return self._history.copy()
    
    def undo_word(self) -> bool:
        """Undo last word"""
        if self.sentence_words:
            removed = self.sentence_words.pop()
            print(f"Undo: {removed}")
            return True
        return False
    
    def clear_sentence(self) -> bool:
        """Clear sentence"""
        if self.sentence_words:
            self._add_history(f"Cleared: {self.get_sentence()}")
        self.sentence_words = []
        self.static_hold_count = 0
        self.last_static_sign = ""
        self.motion_sequence = []
        self.motion_detected = False
        print("Sentence cleared")
        return True
    
    def set_mode(self, mode: str):
        """Set mode"""
        if mode in ["Letters", "Words"]:
            self.mode = mode
            self.current_prediction = ""
            self.current_confidence = 0.0
            self.static_prediction = ""
            self.static_confidence = 0.0
            self.prediction_history.clear()
            self.static_hold_count = 0
            self.last_static_sign = ""
            self.motion_sequence = []
            self.motion_detected = False
            print(f"Mode changed to: {mode}")
    
    def toggle_flip(self):
        """Toggle flip"""
        self.flip = not self.flip
    
    def get_camera_status(self) -> bool:
        """Get camera status"""
        return self.is_running